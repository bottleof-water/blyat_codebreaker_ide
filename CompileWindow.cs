namespace Batarong_Codebreaker;

public class CompileWindow : Form
{
    private string codeContent;
    private TextBox? filenameBox;
    private ComboBox? filetypeCombo;

    public CompileWindow(string path, string name, string code)
    {
        codeContent = code;

        InitializeCompileWindow();
    }

    private void InitializeCompileWindow()
    {
        this.Text = "Compile Project";
        this.Size = new Size(400, 170);
        this.StartPosition = FormStartPosition.CenterParent;
        this.BackColor = Color.FromArgb(30, 30, 30);
        this.ForeColor = Color.FromArgb(220, 20, 60);
        this.FormBorderStyle = FormBorderStyle.FixedToolWindow;

        // Main panel
        Panel mainPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

        // Filename label
        Label filenameLabel = new Label
        {
            Text = "Filename:",
            Location = new Point(10, 10),
            AutoSize = true,
            ForeColor = Color.FromArgb(220, 20, 60)
        };
        mainPanel.Controls.Add(filenameLabel);

        // Filename textbox
        TextBox filenameBoxTemp = new TextBox
        {
            Location = new Point(80, 8),
            Width = 250,
            Height = 25,
            BackColor = Color.FromArgb(40, 40, 40),
            ForeColor = Color.FromArgb(220, 20, 60)
        };
        filenameBox = filenameBoxTemp;
        mainPanel.Controls.Add(filenameBoxTemp);

        // Filetype label
        Label filetypeLabel = new Label
        {
            Text = "Filetype:",
            Location = new Point(10, 50),
            AutoSize = true,
            ForeColor = Color.FromArgb(220, 20, 60)
        };
        mainPanel.Controls.Add(filetypeLabel);

        // Filetype dropdown
        ComboBox filetypeComboTemp = new ComboBox
        {
            Location = new Point(80, 48),
            Width = 250,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(40, 40, 40),
            ForeColor = Color.FromArgb(220, 20, 60)
        };
        
        filetypeComboTemp.Items.AddRange(new string[] {
            "C/C++",
            "C#",
            "Python",
            "JavaScript",
            "TypeScript",
            "Java",
            "Go",
            "Rust",
            "PHP",
            "Ruby",
            "Swift",
            "Kotlin ",
            "HTML",
            "CSS",
            "XML",
            "JSON",
            "YAML",
            "SQL",
            "Bash",
            "PowerShell"
            
        });
        filetypeComboTemp.SelectedIndex = 0;
        filetypeCombo = filetypeComboTemp;
        mainPanel.Controls.Add(filetypeComboTemp);

        // Compile button
        Button compileBtn = new Button
        {
            Text = "Compile",
            Location = new Point(80, 90),
            Width = 100,
            Height = 30,
            BackColor = Color.FromArgb(220, 20, 60),
            ForeColor = Color.FromArgb(30, 30, 30),
            FlatStyle = FlatStyle.Flat
        };
        compileBtn.Click += CompileBtn_Click;
        mainPanel.Controls.Add(compileBtn);

        // Cancel button
        Button cancelBtn = new Button
        {
            Text = "Cancel",
            Location = new Point(190, 90),
            Width = 100,
            Height = 30,
            BackColor = Color.FromArgb(220, 20, 60),
            ForeColor = Color.FromArgb(30, 30, 30),
            FlatStyle = FlatStyle.Flat
        };
        cancelBtn.Click += (s, e) => this.Close();
        mainPanel.Controls.Add(cancelBtn);

        this.Controls.Add(mainPanel);
    }

    private void CompileBtn_Click(object? sender, EventArgs e)
    {
        if (filenameBox == null || filetypeCombo == null) return;

        string filename = filenameBox.Text.Trim();
        if (string.IsNullOrEmpty(filename))
        {
            MessageBox.Show("Please enter a valid filename!", "Compiling Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Map filetype to extension
        string extension = GetFileExtension(filetypeCombo.SelectedItem?.ToString() ?? "C/C++");
        string fullFilename = filename.EndsWith(extension) ? filename : filename + extension;

        SaveFileDialog saveDialog = new SaveFileDialog
        {
            Filter = "All Files (*.*)|*.*",
            DefaultExt = extension,
            FileName = fullFilename
        };

        if (saveDialog.ShowDialog() == DialogResult.OK)
        {
            LogWindow? logWindow = null;
            try
            {
                // Open log window
                logWindow = new LogWindow();
                logWindow.Show();

                // Simulate compile with timeout
                string logMessage = $"[LOG]: compile-build \"{filename}\".{extension}\n";
                logWindow.AddLog(logMessage);

                // Add timeout (2 seconds)
                System.Threading.Thread.Sleep(2000);

                logWindow.AddLog("[LOG]: Writing file...\n");
                File.WriteAllText(saveDialog.FileName, codeContent);

                System.Threading.Thread.Sleep(500);
                logWindow.AddLog($"[SUCCESS]: Compiled and saved to: {saveDialog.FileName}\n");
                
                MessageBox.Show($"Compiled and saved to: {saveDialog.FileName}", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                if (logWindow != null)
                    logWindow.AddLog($"[ERROR]: {ex.Message}\n");
                MessageBox.Show($"Error compiling: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void SaveToLocationBtn_Click(object? sender, EventArgs e)
    {
        if (filenameBox == null || filetypeCombo == null) return;

        string filename = filenameBox.Text.Trim();
        if (string.IsNullOrEmpty(filename))
        {
            MessageBox.Show("Please enter a filename!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        // Map filetype to extension
        string extension = GetFileExtension(filetypeCombo.SelectedItem?.ToString() ?? "C/C++");
        string fullFilename = filename.EndsWith(extension) ? filename : filename + extension;

        SaveFileDialog saveDialog = new SaveFileDialog
        {
            Filter = "All Files (*.*)|*.*",
            DefaultExt = extension,
            FileName = fullFilename
        };

        if (saveDialog.ShowDialog() == DialogResult.OK)
        {
            LogWindow? logWindow = null;
            try
            {
                // Open log window
                logWindow = new LogWindow();
                logWindow.Show();

                string logMessage = $"[LOG]: saving-to-location \"{filename}\".{extension}\n";
                logWindow.AddLog(logMessage);

                // Add timeout (2 seconds)
                System.Threading.Thread.Sleep(2000);

                logWindow.AddLog("[LOG]: Writing file...\n");
                File.WriteAllText(saveDialog.FileName, codeContent);

                System.Threading.Thread.Sleep(500);
                logWindow.AddLog($"[SUCCESS]: Saved to: {saveDialog.FileName}\n");

                MessageBox.Show($"Saved to: {saveDialog.FileName}", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                if (logWindow != null)
                    logWindow.AddLog($"[ERROR]: {ex.Message}\n");
                MessageBox.Show($"Error saving: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
}

