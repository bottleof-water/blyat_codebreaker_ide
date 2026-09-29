namespace Batarong_Codebreaker;

public class LogWindow : Form
{
    private RichTextBox? logBox;

    public LogWindow()
    {
        InitializeLogWindow();
    }

    private void InitializeLogWindow()
    {
        this.Text = "Compile Log";
        this.Size = new Size(600, 400);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(30, 30, 30);
        this.ForeColor = Color.FromArgb(220, 20, 60);

        // Log output box
        RichTextBox logOutput = new RichTextBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(40, 40, 40),
            ForeColor = Color.FromArgb(220, 20, 60),
            Font = new Font("Courier New", 10),
            ReadOnly = true,
            ScrollBars = RichTextBoxScrollBars.Both,
            Margin = new Padding(5)
        };
        logBox = logOutput;
        this.Controls.Add(logOutput);

        // Bottom panel for close button
        Panel bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 50,
            BackColor = Color.FromArgb(20, 20, 20),
            BorderStyle = BorderStyle.FixedSingle
        };

        Button closeBtn = new Button
        {
            Text = "Close",
            Location = new Point(10, 10),
            Width = 100,
            Height = 30,
            BackColor = Color.FromArgb(220, 20, 60),
            ForeColor = Color.FromArgb(30, 30, 30),
            FlatStyle = FlatStyle.Flat
        };
        closeBtn.Click += (s, e) => this.Close();
        bottomPanel.Controls.Add(closeBtn);

        this.Controls.Add(bottomPanel);

        // Initial log message
        if (logBox != null)
        {
            logBox.AppendText("=== Compile Log ===\n");
            logBox.AppendText("Starting compilation...\n\n");
        }
    }

    public void AddLog(string message)
    {
        if (logBox != null)
        {
            logBox.AppendText(message);
            logBox.ScrollToCaret();
        }
    }
}

