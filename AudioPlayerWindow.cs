namespace Batarong_Codebreaker;
using System.Media;

public class AudioPlayerWindow : Form
{
    private SoundPlayer? soundPlayer;
    private Label? currentTimeLabel;
    private Label? durationLabel;
    private TrackBar? progressBar;
    private string? currentFile;
    private System.Windows.Forms.Timer? updateTimer;
    private TimeSpan totalDuration;
    private DateTime startTime;
    private bool isPlaying;

    public AudioPlayerWindow()
    {
        InitializeAudioPlayer();
    }

    private void InitializeAudioPlayer()
    {
        this.Text = "Audio Player";
        this.Size = new Size(500, 300);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(30, 30, 30);
        this.ForeColor = Color.FromArgb(220, 20, 60);

        soundPlayer = new System.Media.SoundPlayer();

        // Main panel
        Panel mainPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

        // File label
        Label fileLabel = new Label
        {
            Text = "No file loaded",
            Location = new Point(10, 10),
            Width = 450,
            Height = 30,
            AutoSize = false,
            ForeColor = Color.FromArgb(220, 20, 60),
            TextAlign = ContentAlignment.MiddleLeft
        };
        mainPanel.Controls.Add(fileLabel);

        // Open button
        Button openBtn = new Button
        {
            Text = "Open Audio File",
            Location = new Point(10, 50),
            Width = 120,
            Height = 30,
            BackColor = Color.FromArgb(220, 20, 60),
            ForeColor = Color.FromArgb(30, 30, 30),
            FlatStyle = FlatStyle.Flat
        };
        openBtn.Click += (s, e) => OpenAudioFile(fileLabel);
        mainPanel.Controls.Add(openBtn);

        // Progress bar
        TrackBar progress = new TrackBar
        {
            Location = new Point(10, 95),
            Width = 450,
            Height = 40,
            BackColor = Color.FromArgb(40, 40, 40),
            TickStyle = TickStyle.BottomRight
        };
        progress.MouseDown += (s, e) => progress.Focus();
        progressBar = progress;
        mainPanel.Controls.Add(progress);

        // Time labels panel
        Panel timePanel = new Panel
        {
            Location = new Point(10, 135),
            Width = 450,
            Height = 25,
            BackColor = Color.FromArgb(30, 30, 30)
        };

        Label currentTime = new Label
        {
            Text = "0:00",
            Location = new Point(0, 0),
            Width = 60,
            Height = 25,
            ForeColor = Color.FromArgb(220, 20, 60),
            TextAlign = ContentAlignment.MiddleLeft
        };
        currentTimeLabel = currentTime;
        timePanel.Controls.Add(currentTime);

        Label duration = new Label
        {
            Text = "0:00",
            Location = new Point(380, 0),
            Width = 70,
            Height = 25,
            ForeColor = Color.FromArgb(220, 20, 60),
            TextAlign = ContentAlignment.MiddleRight
        };
        durationLabel = duration;
        timePanel.Controls.Add(duration);

        mainPanel.Controls.Add(timePanel);

        // Control buttons panel
        Panel controlPanel = new Panel
        {
            Location = new Point(10, 170),
            Width = 450,
            Height = 50,
            BackColor = Color.FromArgb(30, 30, 30)
        };

        Button playBtn = new Button
        {
            Text = "Play",
            Location = new Point(0, 0),
            Width = 80,
            Height = 40,
            BackColor = Color.FromArgb(220, 20, 60),
            ForeColor = Color.FromArgb(30, 30, 30),
            FlatStyle = FlatStyle.Flat
        };
        playBtn.Click += (s, e) => PlayAudio();
        controlPanel.Controls.Add(playBtn);

        Button pauseBtn = new Button
        {
            Text = "Pause",
            Location = new Point(90, 0),
            Width = 80,
            Height = 40,
            BackColor = Color.FromArgb(220, 20, 60),
            ForeColor = Color.FromArgb(30, 30, 30),
            FlatStyle = FlatStyle.Flat
        };
        pauseBtn.Click += (s, e) => PauseAudio();
        controlPanel.Controls.Add(pauseBtn);

        Button stopBtn = new Button
        {
            Text = "Stop",
            Location = new Point(180, 0),
            Width = 80,
            Height = 40,
            BackColor = Color.FromArgb(220, 20, 60),
            ForeColor = Color.FromArgb(30, 30, 30),
            FlatStyle = FlatStyle.Flat
        };
        stopBtn.Click += (s, e) => StopAudio();
        controlPanel.Controls.Add(stopBtn);

        Button closeBtn = new Button
        {
            Text = "Close",
            Location = new Point(370, 0),
            Width = 80,
            Height = 40,
            BackColor = Color.FromArgb(220, 20, 60),
            ForeColor = Color.FromArgb(30, 30, 30),
            FlatStyle = FlatStyle.Flat
        };
        closeBtn.Click += (s, e) => this.Close();
        controlPanel.Controls.Add(closeBtn);

        mainPanel.Controls.Add(controlPanel);

        this.Controls.Add(mainPanel);

        // Setup update timer
        updateTimer = new System.Windows.Forms.Timer();
        updateTimer.Interval = 100;
        updateTimer.Tick += (s, e) => UpdateProgress();
        updateTimer.Start();
    }

    private void OpenAudioFile(Label fileLabel)
    {
        OpenFileDialog openDialog = new OpenFileDialog
        {
            Filter = "Audio Files (*.wav;*.mp3)|*.wav;*.mp3|WAV Files (*.wav)|*.wav|MP3 Files (*.mp3)|*.mp3|All Files (*.*)|*.*",
            Title = "Open Audio File"
        };

        if (openDialog.ShowDialog() == DialogResult.OK)
        {
            try
            {
                currentFile = openDialog.FileName;
                fileLabel.Text = $"Now loaded: {Path.GetFileName(currentFile)}";
                
                soundPlayer = new SoundPlayer(currentFile);
                soundPlayer.Load();
                
                // Parse duration from WAV file header
                try
                {
                    totalDuration = GetWavDuration(currentFile);
                    if (durationLabel != null)
                    {
                        durationLabel.Text = FormatTime(totalDuration);
                    }
                    if (progressBar != null)
                    {
                        progressBar.Value = 0;
                    }
                    if (currentTimeLabel != null)
                    {
                        currentTimeLabel.Text = "0:00";
                    }
                }
                catch 
                { 
                    // Fallback to 5 minutes if parsing fails
                    totalDuration = TimeSpan.FromSeconds(300);
                    if (durationLabel != null)
                        durationLabel.Text = "5:00";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading audio: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private TimeSpan GetWavDuration(string filePath)
    {
        try
        {
            using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                byte[] buffer = new byte[4];
                
                // Skip RIFF header (12 bytes)
                fileStream.Seek(12, SeekOrigin.Begin);
                
                // Find fmt chunk
                while (fileStream.Position < fileStream.Length)
                {
                    fileStream.Read(buffer, 0, 4);
                    if (System.Text.Encoding.ASCII.GetString(buffer) == "fmt ")
                    {
                        // Read chunk size
                        fileStream.Read(buffer, 0, 4);
                        int fmtSize = BitConverter.ToInt32(buffer, 0);
                        
                        // Skip fmt chunk
                        fileStream.Seek(fmtSize - 4, SeekOrigin.Current);
                        break;
                    }
                    
                    // Read chunk size and skip
                    fileStream.Read(buffer, 0, 4);
                    int chunkSize = BitConverter.ToInt32(buffer, 0);
                    fileStream.Seek(chunkSize, SeekOrigin.Current);
                }
                
                // Find data chunk
                while (fileStream.Position < fileStream.Length)
                {
                    fileStream.Read(buffer, 0, 4);
                    string chunkId = System.Text.Encoding.ASCII.GetString(buffer);
                    
                    if (chunkId == "data")
                    {
                        fileStream.Read(buffer, 0, 4);
                        int dataSize = BitConverter.ToInt32(buffer, 0);
                        
                        // Get audio format info (this is simplified - assumes PCM)
                        fileStream.Seek(12, SeekOrigin.Begin);
                        fileStream.Read(buffer, 0, 4);
                        fileStream.Read(buffer, 0, 4); // Skip fmt
                        fileStream.Read(buffer, 0, 4); // fmt size
                        
                        byte[] fmtBuffer = new byte[16];
                        fileStream.Read(fmtBuffer, 0, 16);
                        
                        int sampleRate = BitConverter.ToInt32(fmtBuffer, 4);
                        int byteRate = BitConverter.ToInt32(fmtBuffer, 8);
                        
                        if (byteRate > 0)
                        {
                            double seconds = (double)dataSize / byteRate;
                            return TimeSpan.FromSeconds(seconds);
                        }
                        break;
                    }
                    
                    fileStream.Read(buffer, 0, 4);
                    int chunkSize = BitConverter.ToInt32(buffer, 0);
                    fileStream.Seek(chunkSize, SeekOrigin.Current);
                }
            }
        }
        catch { }
        
        return TimeSpan.FromSeconds(300); // Default fallback (5 minutes)
    }

    private void PlayAudio()
    {
        if (soundPlayer != null && currentFile != null && !isPlaying)
        {
            try
            {
                isPlaying = true;
                startTime = DateTime.Now;
                
                // Use Play() instead of PlaySync() to avoid UI blocking
                soundPlayer.Play();
            }
            catch (Exception ex)
            {
                isPlaying = false;
                MessageBox.Show($"Error playing audio: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void PauseAudio()
    {
        if (soundPlayer != null)
        {
            try
            {
                soundPlayer.Stop();
                isPlaying = false;
            }
            catch { }
        }
    }

    private void StopAudio()
    {
        if (soundPlayer != null)
        {
            try
            {
                soundPlayer.Stop();
                isPlaying = false;
                if (currentTimeLabel != null)
                    currentTimeLabel.Text = "0:00";
                if (progressBar != null)
                    progressBar.Value = 0;
            }
            catch { }
        }
    }

    private void UpdateProgress()
    {
        if (isPlaying && progressBar != null && currentTimeLabel != null)
        {
            TimeSpan elapsed = DateTime.Now - startTime;
            if (elapsed < totalDuration)
            {
                progressBar.Maximum = 100;
                progressBar.Value = (int)((elapsed.TotalSeconds / totalDuration.TotalSeconds) * 100);
                currentTimeLabel.Text = FormatTime(elapsed);
            }
            else if (isPlaying)
            {
                // Playback finished
                isPlaying = false;
                progressBar.Value = 100;
                currentTimeLabel.Text = FormatTime(totalDuration);
            }
        }
    }

    private string FormatTime(TimeSpan time)
    {
        return $"{(int)time.TotalMinutes}:{time.Seconds:D2}";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            updateTimer?.Stop();
            updateTimer?.Dispose();
            soundPlayer?.Stop();
            soundPlayer?.Dispose();
        }
        base.Dispose(disposing);
    }
}

