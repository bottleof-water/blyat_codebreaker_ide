using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Reflection.Emit;
using System.Runtime.InteropServices;

namespace Batarong_Codebreaker;

public static class PluginLoader
{
    private static readonly List<IPlugin> loadedPlugins = new List<IPlugin>();
    private static readonly List<Assembly> loadedAssemblies = new List<Assembly>();

    // Keep track of plugin instances loaded via reflection (not implementing host IPlugin)
    private static readonly List<(object instance, MethodInfo? onUnload)> reflectionLoaded = new List<(object, MethodInfo?)>();

    private static void WriteLog(string message)
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BatarongCodebreaker");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "plugin-loader.log"), $"[{DateTime.Now:O}] {message}{Environment.NewLine}");
        }
        catch { }
    }

    public static void LoadPlugins(System.Windows.Forms.Form host)
    {
        string pluginsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plugins");
        WriteLog($"Scanning plugins directory: {pluginsDir}");
        try
        {
            if (!Directory.Exists(pluginsDir))
            {
                Directory.CreateDirectory(pluginsDir);
                WriteLog("Created plugins directory");
            }

            foreach (var dir in Directory.GetDirectories(pluginsDir))
            {
                try
                {
                    WriteLog($"Checking plugin folder: {dir}");
                    string pluginJsonPath = Path.Combine(dir, "plugin.json");
                    if (!File.Exists(pluginJsonPath))
                    {
                        WriteLog($"No plugin.json in {dir}");
                        continue;
                    }

                    using var doc = JsonDocument.Parse(File.ReadAllText(pluginJsonPath));
                    var root = doc.RootElement;

                    string entryAssembly = root.TryGetProperty("entryAssembly", out var ea) ? ea.GetString() ?? "" : "";
                    string entryType = root.TryGetProperty("entryType", out var et) ? et.GetString() ?? "" : "";
                    WriteLog($"plugin.json entryAssembly={entryAssembly}, entryType={entryType}");

                    string assemblyPath = null;
                    if (!string.IsNullOrWhiteSpace(entryAssembly))
                    {
                        string p = Path.Combine(dir, entryAssembly);
                        if (File.Exists(p)) assemblyPath = p;
                    }

                    if (assemblyPath == null)
                    {
                        // fallback: try to find any dll in the folder
                        var dlls = Directory.GetFiles(dir, "*.dll", SearchOption.AllDirectories);
                        if (dlls.Length > 0) assemblyPath = dlls[0];
                    }

                    if (assemblyPath == null)
                    {
                        WriteLog($"No DLL found in {dir}");
                        continue; // nothing to load
                    }

                    WriteLog($"Loading assembly from {assemblyPath}");

                    Assembly asm;
                    try
                    {
                        asm = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(assemblyPath));
                        loadedAssemblies.Add(asm);
                    }
                    catch (Exception ex)
                    {
                        System.Windows.Forms.MessageBox.Show($"Failed to load assembly '{assemblyPath}': {ex.Message}", "Plugin Load Error", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
                        continue;
                    }

                    Type? typeToCreate = null;
                    if (!string.IsNullOrWhiteSpace(entryType))
                    {
                        typeToCreate = asm.GetType(entryType, false, true);
                    }

                    if (typeToCreate == null)
                    {
                        // try to find a type implementing IPlugin
                        typeToCreate = asm.GetTypes().FirstOrDefault(t => typeof(IPlugin).IsAssignableFrom(t) && !t.IsAbstract && t.IsClass);
                    }

                    if (typeToCreate == null)
                    {
                        WriteLog($"Could not resolve entry type '{entryType}' in {assemblyPath}");
                        // nothing to instantiate
                        continue;
                    }

                    WriteLog($"Instantiating type {typeToCreate.FullName}");
                    object? inst = Activator.CreateInstance(typeToCreate);

                    // Case 1: plugin implements host IPlugin (our interface)
                    if (inst is IPlugin plugin)
                    {
                        try
                        {
                            plugin.Initialize(host);
                            loadedPlugins.Add(plugin);
                            WriteLog($"Initialized host IPlugin {plugin.Name}");
                        }
                        catch (Exception ex)
                        {
                            WriteLog($"Host IPlugin init failed for {plugin.Name}: {ex}");
                            System.Windows.Forms.MessageBox.Show($"Plugin '{plugin.Name}' initialization failed: {ex.Message}", "Plugin Init Error", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
                        }

                        continue;
                    }

                    // Case 2: plugin uses the IBatarongPlugin / IIdeHost contract (plugin-defined interfaces)
                    // Look for a public method OnLoad(IIdeHost) and OnUnload()
                    var onLoad = typeToCreate.GetMethod("OnLoad", BindingFlags.Public | BindingFlags.Instance);
                    var onUnload = typeToCreate.GetMethod("OnUnload", BindingFlags.Public | BindingFlags.Instance);

                    if (onLoad != null)
                    {
                        var parameters = onLoad.GetParameters();
                        if (parameters.Length == 1 && parameters[0].ParameterType.IsInterface)
                        {
                            Type hostInterfaceType = parameters[0].ParameterType; // plugin's IIdeHost type

                            // Create a DispatchProxy that implements the plugin's IIdeHost and forwards calls to the host Form
                            object hostProxy = CreateHostProxy(host, hostInterfaceType);

                            try
                            {
                                onLoad.Invoke(inst, new[] { hostProxy });
                                reflectionLoaded.Add((inst!, onUnload));
                                WriteLog($"Initialized reflection plugin {typeToCreate.FullName}");
                            }
                            catch (Exception ex)
                            {
                                WriteLog($"Reflection plugin init failed for {typeToCreate.FullName}: {ex}");
                                System.Windows.Forms.MessageBox.Show($"Plugin init failed: {ex.Message}", "Plugin Init Error", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
                            }

                            continue;
                        }
                    }

                    // not matching either contract - skip
                }
                catch (Exception ex)
                {
                    WriteLog($"Exception while loading plugin directory {dir}: {ex}");
                }
            }

            // After attempting to load plugins, show a confirmation listing what loaded
            try
            {
                var names = new List<string>();
                names.AddRange(loadedPlugins.Select(p => $"{p.Name} v{p.Version}"));
                // For reflection-loaded plugins, try to get a Name property via reflection
                foreach (var (instance, _) in reflectionLoaded)
                {
                    try
                    {
                        var nameProp = instance.GetType().GetProperty("Name");
                        var verProp = instance.GetType().GetProperty("Version");
                        string n = nameProp?.GetValue(instance)?.ToString() ?? instance.GetType().Name;
                        string v = verProp?.GetValue(instance)?.ToString() ?? "";
                        names.Add($"{n} v{v}");
                    }
                    catch { }
                }

                if (names.Count > 0)
                {
                    string joined = string.Join("\n", names);
                    System.Windows.Forms.MessageBox.Show($"Loaded plugins:\n{joined}", "Plugins Loaded", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information);
                }
            }
            catch { }
        }
        catch (Exception ex)
        {
            WriteLog($"Error scanning plugins: {ex}");
            System.Windows.Forms.MessageBox.Show($"Error scanning plugins: {ex.Message}", "Plugin Loader Error", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
        }
    }

    public static void UnloadAll()
    {
        // Dispose plugin instances from IPlugin first
        foreach (var p in loadedPlugins)
        {
            try { p.Dispose(); } catch { }
        }
        loadedPlugins.Clear();

        // Call OnUnload on reflection-loaded plugins
        foreach (var (instance, onUnload) in reflectionLoaded)
        {
            try
            {
                onUnload?.Invoke(instance, Array.Empty<object>());
            }
            catch { }
        }
        reflectionLoaded.Clear();

        // Note: unloading assemblies from the Default context is not supported. To support full unload, use collectible AssemblyLoadContext per plugin.
        loadedAssemblies.Clear();
    }

    private static object CreateHostProxy(System.Windows.Forms.Form host, Type hostInterfaceType)
    {
        // Create a DispatchProxy that implements hostInterfaceType
        Type proxyType = typeof(HostDispatchProxy);
        var createMethod = typeof(System.Reflection.DispatchProxy)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m => m.Name == "Create" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0)
            .MakeGenericMethod(hostInterfaceType, proxyType);
        object proxy = createMethod.Invoke(null, null)!;

        // Set the Host form on the proxy instance
        var hostProxy = (HostDispatchProxy)proxy;
        hostProxy.HostForm = host as Form1 ?? throw new ArgumentException("Host must be Form1");

        return proxy;
    }

    // DispatchProxy implementation that forwards IIdeHost calls from the plugin to the running Form1 instance
    private class HostDispatchProxy : System.Reflection.DispatchProxy
    {
        public Form1? HostForm { get; set; }

        protected override object? Invoke(MethodInfo targetMethod, object?[]? args)
        {
            if (HostForm == null) return null;

            string name = targetMethod.Name;

            try
            {
                switch (name)
                {
                    case "get_HostVersion":
                    case "HostVersion":
                    case "GetHostVersion":
                        return HostForm.HostVersion;

                    case "GetEditorText":
                        return HostForm.GetEditorText();

                    case "SetEditorText":
                        HostForm.SetEditorText(args != null && args.Length > 0 ? args[0]?.ToString() ?? string.Empty : string.Empty);
                        return null;

                    case "InsertAtCaret":
                        HostForm.InsertAtCaret(args != null && args.Length > 0 ? args[0]?.ToString() ?? string.Empty : string.Empty);
                        return null;

                    case "Log":
                        HostForm.Log(args != null && args.Length > 0 ? args[0]?.ToString() ?? string.Empty : string.Empty);
                        return null;

                    case "GetPluginDataDirectory":
                        return HostForm.GetPluginDataDirectory(args != null && args.Length > 0 ? args[0]?.ToString() ?? string.Empty : string.Empty);

                    case "AddToolsMenuItem":
                        // args[0] = label (string), args[1] = Action delegate (from plugin)
                        if (args == null || args.Length < 2) return null;
                        string label = args[0]?.ToString() ?? string.Empty;
                        object? actionDelegate = args[1];

                        return AddToolsMenuItemImpl(label, actionDelegate);

                    default:
                        // Unknown method - try to find a method on Form1 with same name and compatible signature
                        var fm = typeof(Form1).GetMethod(name, BindingFlags.Public | BindingFlags.Instance);
                        if (fm != null)
                        {
                            var parameters = args ?? Array.Empty<object>();
                            return fm.Invoke(HostForm, parameters);
                        }
                        break;
                }
            }
            catch (TargetInvocationException tie)
            {
                throw tie.InnerException ?? tie;
            }
            catch { }

            return null;
        }

        private object? AddToolsMenuItemImpl(string label, object? actionDelegate)
        {
            // Parse label into plugin name and item label by splitting on ':' if present
            string pluginName = "Plugins";
            string itemLabel = label;
            int colon = label.IndexOf(':');
            if (colon >= 0)
            {
                pluginName = label.Substring(0, colon).Trim();
                itemLabel = label.Substring(colon + 1).Trim();
            }

            if (HostForm == null) return null;

            object? proxyResult = null;

            Func<object?> uiAction = () =>
            {
                var ms = HostForm.MainMenuStrip;
                if (ms == null) return null;

                ToolStripMenuItem? toolsMenu = null;
                foreach (ToolStripItem it in ms.Items)
                {
                    if (it is ToolStripMenuItem ti && ti.Text == "Tools")
                    {
                        toolsMenu = ti;
                        break;
                    }
                }

                if (toolsMenu == null)
                {
                    toolsMenu = new ToolStripMenuItem("Tools");
                    ms.Items.Add(toolsMenu);
                }

                // Find or create pluginName submenu
                ToolStripMenuItem? pluginSub = null;
                foreach (ToolStripItem it in toolsMenu.DropDownItems)
                {
                    if (it is ToolStripMenuItem sti && sti.Text == pluginName)
                    {
                        pluginSub = sti;
                        break;
                    }
                }
                if (pluginSub == null)
                {
                    pluginSub = new ToolStripMenuItem(pluginName);
                    toolsMenu.DropDownItems.Add(pluginSub);
                }

                // Create the menu item for the plugin
                var menuItem = new ToolStripMenuItem(itemLabel);
                pluginSub.DropDownItems.Add(menuItem);

                // wire up click to invoke the plugin's delegate
                if (actionDelegate is Delegate del)
                {
                    menuItem.Click += (s, e) =>
                    {
                        try { del.DynamicInvoke(null); } catch { }
                    };
                }

                // Return a menu item proxy object implementing the plugin's IPluginMenuItem interface
                var pluginAssembly = actionDelegate?.GetType().Assembly ?? HostForm.GetType().Assembly;
                var menuInterfaceType = pluginAssembly.GetType("Batarong_Codebreaker.Plugins.IPluginMenuItem");
                if (menuInterfaceType != null && menuInterfaceType.IsInterface)
                {
                    var createMenuProxy = typeof(System.Reflection.DispatchProxy)
                        .GetMethods(BindingFlags.Public | BindingFlags.Static)
                        .Single(m => m.Name == "Create" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0)
                        .MakeGenericMethod(menuInterfaceType, typeof(MenuItemDispatchProxy));
                    var proxyObj = createMenuProxy.Invoke(null, null)!;
                    var mip = (MenuItemDispatchProxy)proxyObj;
                    mip.Target = menuItem;
                    return proxyObj;
                }

                return null;
            };

            if (HostForm.InvokeRequired)
            {
                proxyResult = HostForm.Invoke(uiAction);
            }
            else
            {
                proxyResult = uiAction();
            }

            return proxyResult;
        }
    }

    private class MenuItemDispatchProxy : System.Reflection.DispatchProxy
    {
        public ToolStripMenuItem? Target { get; set; }

        protected override object? Invoke(MethodInfo targetMethod, object?[]? args)
        {
            if (Target == null) return null;
            string name = targetMethod.Name;
            if (name == "get_Text") return Target.Text;
            if (name == "set_Text") { Target.Text = args != null && args.Length > 0 ? args[0]?.ToString() ?? string.Empty : string.Empty; return null; }
            if (name == "get_Enabled") return Target.Enabled;
            if (name == "set_Enabled") { Target.Enabled = args != null && args.Length > 0 && args[0] is bool b && b; return null; }
            return null;
        }
    }
}

