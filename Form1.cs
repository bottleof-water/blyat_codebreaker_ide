using System.Text.Json;

namespace Batarong_Codebreaker;

public partial class Form1 : Form
{

 
    private string currentProjectPath = "";
    private string currentProjectName = "New Project";
    
    private RichTextBox? codeEditor;
    private string versionnumber = "v0.9.5 Release Candidate 1";

    private string versionreleasedate = "18th August 2026";

    public Form1()
    {
        InitializeComponent();
        InitializeUI();
        this.Icon = new System.Drawing.Icon("gopnik.ico");

        // Auto-load plugins from plugins/ at startup
        try
        {
            PluginLoader.LoadPlugins(this);
        }
        catch { }

    }

    // Methods exposed to plugins (used by the plugin host proxy)
    public string HostVersion => versionnumber;

    public string GetEditorText()
    {
        return codeEditor?.Text ?? string.Empty;
    }

    public void SetEditorText(string text)
    {
        if (codeEditor == null) return;
        codeEditor.Text = text;
    }

    public void InsertAtCaret(string text)
    {
        if (codeEditor == null) return;
        int pos = codeEditor.SelectionStart;
        codeEditor.Text = codeEditor.Text.Insert(pos, text);
    }

    public void Log(string message)
    {
        // Simple logging: show in a non-blocking message box for now
        Task.Run(() => MessageBox.Show(message, "Batarong Log", MessageBoxButtons.OK, MessageBoxIcon.Information));
    }

    public string GetPluginDataDirectory(string pluginFolderName)
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BatarongCodebreaker", "Plugins", pluginFolderName);
        try { Directory.CreateDirectory(dir); } catch { }
        return dir;
    }

    private void InitializeUI()
    {
        // Form properties
        this.Text = $"Batarong Codebreaker IDE - {currentProjectName} + version {versionnumber}";
        this.Size = new Size(1280, 720);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(30, 30, 30);
        this.ForeColor = Color.FromArgb(220, 20, 60);

        // Text editor
        RichTextBox editor = new RichTextBox
        {
            Name = "codeEditor",
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(40, 40, 40),
            ForeColor = Color.FromArgb(220, 20, 60),
            Font = new Font("Courier New", 11),
            Margin = new Padding(5),
            ReadOnly = false,
            AcceptsTab = true,
            Enabled = true,
            ScrollBars = RichTextBoxScrollBars.Both,
            TabStop = true,
            AllowDrop = true,
            DetectUrls = false
        };
        
        codeEditor = editor;
        this.Controls.Add(editor);

        // Menu strip
        MenuStrip menuStrip = new MenuStrip
        {
            BackColor = Color.FromArgb(20, 20, 20),
            ForeColor = Color.FromArgb(220, 20, 60)
        };

        ToolStripMenuItem fileMenu = new ToolStripMenuItem("File");
        ToolStripMenuItem newProject = new ToolStripMenuItem("New Project", null, NewProject_Click);
        ToolStripMenuItem openProject = new ToolStripMenuItem("Open Project", null, OpenProject_Click);
        ToolStripMenuItem openFile = new ToolStripMenuItem("Open File", null, OpenFile_Click);
        ToolStripMenuItem saveProject = new ToolStripMenuItem("Save Project", null, SaveProject_Click);
        
        // Save To submenu
        ToolStripMenuItem saveTo = new ToolStripMenuItem("Save To");
        ToolStripMenuItem saveLocation = new ToolStripMenuItem("Location", null, SaveToLocation_Click);
        saveTo.DropDownItems.Add(saveLocation);
        
        ToolStripMenuItem exportProject = new ToolStripMenuItem("Export Project", null, ExportProject_Click);
        ToolStripMenuItem exitApp = new ToolStripMenuItem("Exit", null, (s, e) => this.Close());

        fileMenu.DropDownItems.AddRange(new ToolStripItem[] { newProject, openProject, openFile, saveProject, saveTo, exportProject, new ToolStripSeparator(), exitApp });
        menuStrip.Items.Add(fileMenu);

        ToolStripMenuItem toolsMenu = new ToolStripMenuItem("Tools");
        ToolStripMenuItem openCompile = new ToolStripMenuItem("Compile", null, OpenCompileWindow_Click);
        ToolStripMenuItem openPluginManager = new ToolStripMenuItem("Plugin Manager", null, OpenPluginManager_Click);
        toolsMenu.DropDownItems.Add(openCompile);
        toolsMenu.DropDownItems.Add(openPluginManager);
        menuStrip.Items.Add(toolsMenu);

        ToolStripMenuItem helpMenu = new ToolStripMenuItem("Help");
        ToolStripMenuItem aboutItem = new ToolStripMenuItem("About", null, About_Click);

        helpMenu.DropDownItems.Add(aboutItem);
        menuStrip.Items.Add(helpMenu);
        
        // Add menu strip to form
        this.Controls.Add(menuStrip);
        this.MainMenuStrip = menuStrip;
        
        // Ensure editor gets focus
        this.Shown += (s, e) => { editor.Focus(); editor.Select(); };
    }

    private void NewProject_Click(object? sender, EventArgs e)
    {
        // 4. Use 'codeEditor' directly instead of finding it
        if (codeEditor != null)
        {
            codeEditor.Clear();
            currentProjectName = "New Project";
            currentProjectPath = "";
            this.Text = $"Batarong Codebreaker IDE - {currentProjectName} + version {versionnumber}";
            MessageBox.Show("New project created!", "Batarong", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void SaveProject_Click(object? sender, EventArgs e)
    {
        if (codeEditor == null) return;

        SaveFileDialog saveDialog = new SaveFileDialog
        {
            Filter = "Batarong Codebreaker Project Files (*.bcproj)|*.bcproj|All Files (*.*)|*.*",
            DefaultExt = ".bcproj",
            FileName = currentProjectName
        };

        if (saveDialog.ShowDialog() == DialogResult.OK)
        {
            try
            {
                currentProjectPath = saveDialog.FileName;
                currentProjectName = Path.GetFileNameWithoutExtension(saveDialog.FileName);

                // If saving as .bcproj, save as JSON project format
                if (currentProjectPath.EndsWith(".bcproj", StringComparison.OrdinalIgnoreCase))
                {
                    var projectData = new Dictionary<string, object>
                    {
                        { "name", currentProjectName },
                        { "code", codeEditor.Text },
                        { "timestamp", DateTime.Now.ToString() }
                    };

                    string json = JsonSerializer.Serialize(projectData, new JsonSerializerOptions { WriteIndented = true });
                    File.WriteAllText(currentProjectPath, json);
                    this.Text = $"Batarong Codebreaker IDE - {currentProjectName} + version {versionnumber}";
                    MessageBox.Show($"Project saved to: {currentProjectPath}", "Batarong", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    // Save as plain text file
                    File.WriteAllText(currentProjectPath, codeEditor.Text);
                    
                    this.Text = $"Batarong Codebreaker IDE - {currentProjectName} + version {versionnumber}";
                    MessageBox.Show($"File saved to: {currentProjectPath}", "Batarong", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving project: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void SaveToLocation_Click(object? sender, EventArgs e)
    {
        if (codeEditor == null) return;

        SaveFileDialog saveDialog = new SaveFileDialog
        {
            Filter = "All Files (*.*)|*.*|Text Files (*.txt)|*.txt|Batarong Files (*.bcproj)|*.bcproj",
            DefaultExt = ".txt",
            FileName = currentProjectName
        };

        if (saveDialog.ShowDialog() == DialogResult.OK)
        {
            try
            {
                File.WriteAllText(saveDialog.FileName, codeEditor.Text);
                currentProjectPath = saveDialog.FileName;
                currentProjectName = Path.GetFileNameWithoutExtension(saveDialog.FileName);
                this.Text = $"Batarong Codebreaker IDE - {currentProjectName} + version {versionnumber}";
                MessageBox.Show($"Saved to: {saveDialog.FileName}", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving to location: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private string GetFileExtension(string filetype)
    {
        return filetype switch
        {
            "C/C++" => ".cpp",
            "C#" => ".cs",
            "Python" => ".py",
            "JavaScript" => ".js",
            "TypeScript" => ".ts",
            "Java" => ".java",
            "Go" => ".go",
            "Rust" => ".rs",
            "PHP" => ".php",
            "Ruby" => ".rb",
            "Swift" => ".swift",
            "Kotlin" => ".kt",
            "HTML" => ".html",
            "CSS" => ".css",
            "XML" => ".xml",
            "JSON" => ".json",
            "YAML" => ".yaml",
            "SQL" => ".sql",
            "Bash" => ".sh",
            "PowerShell" => ".ps1",
            _ => ".txt"
        };
    }

    private void OpenProject_Click(object? sender, EventArgs e)
    {
        if (codeEditor == null) return;

        OpenFileDialog openDialog = new OpenFileDialog
        {
            Filter = "Batarong Codebreaker Project Files (*.bcproj)|*.bcproj|All Files (*.*)|*.*"
        };

        if (openDialog.ShowDialog() == DialogResult.OK)
        {
            try
            {
                currentProjectPath = openDialog.FileName;
                
                // Check if it's a .bcproj file
                if (currentProjectPath.EndsWith(".bcproj", StringComparison.OrdinalIgnoreCase))
                {
                    string json = File.ReadAllText(currentProjectPath);
                    
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        MessageBox.Show("File is empty!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    
                    json = json.Trim();
                    if (!json.StartsWith("{"))
                    {
                        MessageBox.Show("Invalid project file format! File must be a .bcproj Project.", "Error Opening Project", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    
                    using (JsonDocument doc = JsonDocument.Parse(json))
                    {
                        var root = doc.RootElement;
                        
                        if (root.TryGetProperty("name", out JsonElement nameElement))
                        {
                            currentProjectName = nameElement.GetString() ?? "New Project";
                        }
                        
                        if (root.TryGetProperty("code", out JsonElement codeElement))
                        {
                            codeEditor.Text = codeElement.GetString() ?? "";
                        }
                        
                        this.Text = $"Batarong Codebreaker IDE - {currentProjectName} + version {versionnumber}";
                        MessageBox.Show($"Project opened at {currentProjectPath}", "Batarong", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else
                {
                    // Open as plain text file
                    string content = File.ReadAllText(currentProjectPath);
                    codeEditor.Text = content;
                    currentProjectName = Path.GetFileNameWithoutExtension(currentProjectPath);
                    this.Text = $"Batarong Codebreaker IDE - {currentProjectName} + version {versionnumber}";
                    MessageBox.Show($"File opened: {currentProjectPath}", "Batarong", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening project: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void OpenFile_Click(object? sender, EventArgs e)
    {
        if (codeEditor == null) return;

        OpenFileDialog openDialog = new OpenFileDialog
        {
            Filter = "All Files (*.*)|*.*|Text Files (*.txt)|*.txt|C/C++ Files (*.c;*.cpp;*.h)|*.c;*.cpp;*.h|C# Files (*.cs)|*.cs|Python Files (*.py)|*.py|JavaScript Files (*.js)|*.js|Java Files (*.java)|*.java"
        };

        if (openDialog.ShowDialog() == DialogResult.OK)
        {
            try
            {
                currentProjectPath = openDialog.FileName;
                string content = File.ReadAllText(currentProjectPath);
                codeEditor.Text = content;
                currentProjectName = Path.GetFileNameWithoutExtension(currentProjectPath);
                this.Text = $"Batarong Codebreaker IDE - {currentProjectName} + version {versionnumber}";
                MessageBox.Show($"File opened: {currentProjectPath}", "Batarong", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening file: {ex.Message}. Is the file compatible? If not, rename it to an .bcproj file, and open it.", "Error Opening File", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void CompileProject_Click(object? sender, EventArgs e)
    {
        OpenCompileWindow();
    }

    private void OpenCompileWindow_Click(object? sender, EventArgs e)
    {
        OpenCompileWindow();
    }

    private void OpenCompileWindow()
    {
        CompileWindow compileWindow = new CompileWindow(currentProjectPath, currentProjectName, codeEditor?.Text ?? "");
        compileWindow.Show();
    }

    private void ExportProject_Click(object? sender, EventArgs e)
    {
        if (codeEditor == null) return;
        MessageBox.Show("Export feature coming soon!", "Batarong", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void About_Click(object? sender, EventArgs e)
    {
        MessageBox.Show($"Batarong Codebreaker IDE\n{versionnumber} @ {versionreleasedate}\n\nA simple code editor, built for simplicity and ease of use.", "About", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void OpenPluginManager_Click(object? sender, EventArgs e)
    {
        PluginManagerWindow pm = new PluginManagerWindow();
        pm.Show();
    }
}
