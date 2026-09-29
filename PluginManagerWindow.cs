using System.IO.Compression;
using System.Text.Json;
using System.Windows.Forms;

namespace Batarong_Codebreaker;

public class PluginManagerWindow : Form
{
    private ListBox pluginListBox;
    private Button installBtn;
    private Button uninstallBtn;
    private Button openFolderBtn;
    private Label nameLabel;
    private Label versionLabel;
    private Label authorLabel;
    private Label descLabel;
    private PictureBox iconBox;

    private string pluginsDir;

    public PluginManagerWindow()
    {
        pluginsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "plugins");
        Directory.CreateDirectory(pluginsDir);

        InitializeUI();
        LoadPlugins();
    }

    private void InitializeUI()
    {
        this.Text = "Plugin Manager";
        this.Size = new Size(700, 420);
        this.StartPosition = FormStartPosition.CenterParent;
        this.BackColor = Color.FromArgb(30, 30, 30);
        this.ForeColor = Color.FromArgb(220, 20, 60);

        // Left panel: list
        pluginListBox = new ListBox
        {
            Location = new Point(10, 10),
            Size = new Size(260, 320),
            BackColor = Color.FromArgb(40, 40, 40),
            ForeColor = Color.FromArgb(220, 20, 60)
        };
        pluginListBox.SelectedIndexChanged += (s, e) => ShowSelectedPlugin();
        this.Controls.Add(pluginListBox);

        installBtn = new Button
        {
            Text = "Install .bcplug",
            Location = new Point(10, 340),
            Size = new Size(120, 40),
            BackColor = Color.FromArgb(220, 20, 60),
            ForeColor = Color.FromArgb(30, 30, 30),
            FlatStyle = FlatStyle.Flat
        };
        installBtn.Click += (s, e) => InstallPlugin();
        this.Controls.Add(installBtn);

        uninstallBtn = new Button
        {
            Text = "Uninstall",
            Location = new Point(150, 340),
            Size = new Size(120, 40),
            BackColor = Color.FromArgb(220, 20, 60),
            ForeColor = Color.FromArgb(30, 30, 30),
            FlatStyle = FlatStyle.Flat
        };
        uninstallBtn.Click += (s, e) => UninstallPlugin();
        this.Controls.Add(uninstallBtn);

        // Right panel: details
        iconBox = new PictureBox
        {
            Location = new Point(290, 20),
            Size = new Size(96, 96),
            BackColor = Color.FromArgb(40, 40, 40),
            SizeMode = PictureBoxSizeMode.Zoom
        };
        this.Controls.Add(iconBox);

        nameLabel = new Label { Location = new Point(400, 20), Size = new Size(260, 22), ForeColor = ForeColor, BackColor = BackColor };
        versionLabel = new Label { Location = new Point(400, 44), Size = new Size(260, 22), ForeColor = ForeColor, BackColor = BackColor };
        authorLabel = new Label { Location = new Point(400, 68), Size = new Size(260, 22), ForeColor = ForeColor, BackColor = BackColor };
        descLabel = new Label { Location = new Point(290, 130), Size = new Size(370, 200), ForeColor = ForeColor, BackColor = BackColor, AutoEllipsis = true };

        this.Controls.Add(nameLabel);
        this.Controls.Add(versionLabel);
        this.Controls.Add(authorLabel);
        this.Controls.Add(descLabel);

        openFolderBtn = new Button
        {
            Text = "Open Plugins Folder",
            Location = new Point(520, 340),
            Size = new Size(140, 40),
            BackColor = Color.FromArgb(220, 20, 60),
            ForeColor = Color.FromArgb(30, 30, 30),
            FlatStyle = FlatStyle.Flat
        };
        openFolderBtn.Click += (s, e) => OpenPluginsFolder();
        this.Controls.Add(openFolderBtn);
    }

    private record PluginInfo(string Id, string Name, string Version, string Author, string Description, string IconPath, string FolderPath);

    private void LoadPlugins()
    {
        pluginListBox.Items.Clear();

        try
        {
            foreach (var dir in Directory.GetDirectories(pluginsDir))
            {
                string jsonPath = Path.Combine(dir, "plugin.json");
                if (File.Exists(jsonPath))
                {
                    try
                    {
                        string json = File.ReadAllText(jsonPath);
                        using var doc = JsonDocument.Parse(json);
                        var root = doc.RootElement;
                        string id = root.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? Path.GetFileName(dir) : Path.GetFileName(dir);
                        string name = root.TryGetProperty("name", out var n) ? n.GetString() ?? id : id;
                        string version = root.TryGetProperty("version", out var v) ? v.GetString() ?? "" : "";
                        string author = root.TryGetProperty("author", out var a) ? a.GetString() ?? "" : "";
                        string desc = root.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "";

                        string iconPath = "";
                        string assetsDir = Path.Combine(dir, "assets");
                        if (Directory.Exists(assetsDir))
                        {
                            // look for common icon files
                            foreach (var candidate in new[] { "icon.png", "icon.jpg", "logo.png", "logo.jpg" })
                            {
                                string p = Path.Combine(assetsDir, candidate);
                                if (File.Exists(p)) { iconPath = p; break; }
                            }
                        }

                        var info = new PluginInfo(id, name, version, author, desc, iconPath, dir);
                        pluginListBox.Items.Add(info);
                    }
                    catch { /* ignore malformed plugin.json */ }
                }
            }

            // Display friendly names
            pluginListBox.DisplayMember = "Name";

            // If items are PluginInfo records, need a small wrapper to show name — but DisplayMember uses property names; since record has Name property, it should work.
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading plugins: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowSelectedPlugin()
    {
        if (pluginListBox.SelectedItem is PluginInfo info)
        {
            nameLabel.Text = $"Name: {info.Name}";
            versionLabel.Text = $"Version: {info.Version}";
            authorLabel.Text = $"Author: {info.Author}";
            descLabel.Text = $"Description: {info.Description}";

            if (!string.IsNullOrEmpty(info.IconPath) && File.Exists(info.IconPath))
            {
                try
                {
                    using var bmp = Image.FromFile(info.IconPath);
                    iconBox.Image = new Bitmap(bmp);
                }
                catch { iconBox.Image = null; }
            }
            else
            {
                iconBox.Image = null;
            }
        }
        else
        {
            nameLabel.Text = "";
            versionLabel.Text = "";
            authorLabel.Text = "";
            descLabel.Text = "";
            iconBox.Image = null;
        }
    }

    private void InstallPlugin()
    {
        OpenFileDialog ofd = new OpenFileDialog
        {
            Filter = "Batarong Plugins (*.bcplug)|*.bcplug|Zip Files (*.zip)|*.zip|All Files (*.*)|*.*",
            Title = "Select a .bcplug plugin file to install"
        };

        if (ofd.ShowDialog() == DialogResult.OK)
        {
            string zipPath = ofd.FileName;
            string tempDir = Path.Combine(Path.GetTempPath(), "bcplug_tmp_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(tempDir);
                ZipFile.ExtractToDirectory(zipPath, tempDir);

                string pluginJson = Path.Combine(tempDir, "plugin.json");
                if (!File.Exists(pluginJson))
                {
                    MessageBox.Show("Selected package does not contain plugin.json.", "Invalid Plugin", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Directory.Delete(tempDir, true);
                    return;
                }

                string id = null;
                string name = null;
                using (var doc = JsonDocument.Parse(File.ReadAllText(pluginJson)))
                {
                    var root = doc.RootElement;
                    id = root.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
                    name = root.TryGetProperty("name", out var nEl) ? nEl.GetString() : null;
                }

                string destName = id ?? name ?? Path.GetFileNameWithoutExtension(zipPath);
                string destDir = Path.Combine(pluginsDir, destName);

                if (Directory.Exists(destDir))
                {
                    var res = MessageBox.Show($"Plugin '{destName}' already exists. Overwrite?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (res != DialogResult.Yes)
                    {
                        Directory.Delete(tempDir, true);
                        return;
                    }
                    Directory.Delete(destDir, true);
                }

                Directory.CreateDirectory(destDir);
                // Move extracted files to destDir
                foreach (var entry in Directory.GetFileSystemEntries(tempDir))
                {
                    var nameEntry = Path.GetFileName(entry);
                    var target = Path.Combine(destDir, nameEntry);
                    if (Directory.Exists(entry))
                        CopyDirectory(entry, target);
                    else if (File.Exists(entry))
                        File.Copy(entry, target, true);
                }

                MessageBox.Show($"Plugin '{destName}' installed.", "Installed", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadPlugins();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error installing plugin: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }
    }

    private static void CopyDirectory(string sourceDir, string destDir)
    {
        Directory.CreateDirectory(destDir);
        foreach (var file in Directory.GetFiles(sourceDir))
        {
            string destFile = Path.Combine(destDir, Path.GetFileName(file));
            File.Copy(file, destFile, true);
        }
        foreach (var dir in Directory.GetDirectories(sourceDir))
        {
            string destSub = Path.Combine(destDir, Path.GetFileName(dir));
            CopyDirectory(dir, destSub);
        }
    }

    private void UninstallPlugin()
    {
        if (pluginListBox.SelectedItem is PluginInfo info)
        {
            var res = MessageBox.Show($"Are you sure you want to uninstall plugin '{info.Name}'?", "Confirm Uninstall", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (res == DialogResult.Yes)
            {
                try
                {
                    if (Directory.Exists(info.FolderPath))
                        Directory.Delete(info.FolderPath, true);
                    MessageBox.Show($"Plugin '{info.Name}' uninstalled.", "Uninstalled", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadPlugins();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error uninstalling plugin: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }

    private void OpenPluginsFolder()
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = pluginsDir, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Cannot open plugins folder: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

