using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace VALHUB
{
    public partial class StatsLoginForm : Form
    {
        private TextBox gameNameTextBox;
        private TextBox tagLineTextBox;
        private Button loginButton;
        private Button cancelButton;
        private Label titleLabel;
        private Label gameNameLabel;
        private Label tagLineLabel;
        private Label statusLabel;
        private Panel mainPanel;
        
        public string GameName { get; private set; } = "";
        public string TagLine { get; private set; } = "";
        public PlayerProfile? PlayerProfile { get; private set; }

        public StatsLoginForm()
        {
            InitializeComponent();
            SetupUI();
        }

        private void InitializeComponent()
        {
            this.Size = new Size(400, 300);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.FromArgb(25, 25, 35);
            this.ShowInTaskbar = false;
            this.TopMost = true;
            
            // Enable double buffering
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | 
                         ControlStyles.UserPaint | 
                         ControlStyles.DoubleBuffer | 
                         ControlStyles.ResizeRedraw, true);
        }

        private void SetupUI()
        {
            // Main panel with rounded corners
            mainPanel = new Panel
            {
                Size = new Size(380, 280),
                Location = new Point(10, 10),
                BackColor = Color.FromArgb(35, 35, 45)
            };
            mainPanel.Paint += MainPanel_Paint;

            // Title
            titleLabel = new Label
            {
                Text = "Connect to Tracker.gg",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 255, 150),
                Location = new Point(20, 20),
                Size = new Size(260, 30),
                TextAlign = ContentAlignment.MiddleCenter
            };

            // Game Name
            gameNameLabel = new Label
            {
                Text = "Tracker.gg URL or GameName#Tag:",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.White,
                Location = new Point(20, 70),
                Size = new Size(260, 20)
            };

            gameNameTextBox = new TextBox
            {
                Location = new Point(20, 95),
                Size = new Size(260, 25),
                Font = new Font("Segoe UI", 9),
                BackColor = Color.FromArgb(50, 50, 60),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                PlaceholderText = "https://tracker.gg/valorant/profile/riot/PlayerName/TAG or PlayerName#TAG"
            };

            tagLineLabel = new Label
            {
                Text = "Examples:",
                Font = new Font("Segoe UI", 8),
                ForeColor = Color.FromArgb(150, 150, 150),
                Location = new Point(20, 125),
                Size = new Size(260, 40)
            };

            tagLineTextBox = new TextBox
            {
                Location = new Point(160, 95),
                Size = new Size(120, 25),
                Font = new Font("Segoe UI", 9),
                BackColor = Color.FromArgb(50, 50, 60),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false
            };

            // Status label
            statusLabel = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.Red,
                Location = new Point(20, 170),
                Size = new Size(260, 40),
                TextAlign = ContentAlignment.MiddleCenter
            };

            // Buttons
            loginButton = new Button
            {
                Text = "Connect",
                Size = new Size(100, 35),
                Location = new Point(130, 220),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BackColor = Color.FromArgb(0, 255, 150),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            loginButton.FlatAppearance.BorderSize = 0;
            loginButton.Click += LoginButton_Click;

            cancelButton = new Button
            {
                Text = "Cancel",
                Size = new Size(100, 35),
                Location = new Point(70, 255),
                Font = new Font("Segoe UI", 10),
                BackColor = Color.FromArgb(60, 60, 70),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            cancelButton.FlatAppearance.BorderSize = 0;
            cancelButton.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            // Add controls
            mainPanel.Controls.AddRange(new Control[] {
                titleLabel, gameNameLabel, gameNameTextBox,
                tagLineLabel, statusLabel,
                loginButton, cancelButton
            });

            this.Controls.Add(mainPanel);

            // Handle Enter key
            this.KeyPreview = true;
            this.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Enter) LoginButton_Click(loginButton, EventArgs.Empty);
                if (e.KeyCode == Keys.Escape) { this.DialogResult = DialogResult.Cancel; this.Close(); }
            };
        }

        private void MainPanel_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Draw rounded background
            using (GraphicsPath path = CreateRoundedRect(mainPanel.ClientRectangle, 10))
            {
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(35, 35, 45)))
                {
                    g.FillPath(brush, path);
                }

                // Draw border
                using (Pen pen = new Pen(Color.FromArgb(0, 255, 150), 2))
                {
                    g.DrawPath(pen, path);
                }
            }
        }

        private GraphicsPath CreateRoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
            path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
            path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
            path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
            path.CloseFigure();
            return path;
        }

        private async void LoginButton_Click(object sender, EventArgs e)
        {
            string input = gameNameTextBox.Text.Trim();

            if (string.IsNullOrEmpty(input))
            {
                statusLabel.Text = "Please enter a Tracker.gg URL or GameName#Tag";
                statusLabel.ForeColor = Color.Red;
                return;
            }

            loginButton.Enabled = false;
            loginButton.Text = "Connecting...";
            statusLabel.Text = "Fetching player data...";
            statusLabel.ForeColor = Color.Yellow;

            try
            {
                string gameName, tagLine;
                if (!ParseInput(input, out gameName, out tagLine))
                {
                    statusLabel.Text = "Invalid format. Use URL or GameName#Tag";
                    statusLabel.ForeColor = Color.Red;
                    return;
                }

                PlayerProfile? profile = await TrackerGGService.GetPlayerProfileAsync(gameName, tagLine);
                if (profile != null)
                {
                    this.PlayerProfile = profile;
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    statusLabel.Text = "Player not found. Check your input.";
                    statusLabel.ForeColor = Color.Red;
                }
            }
            catch (Exception ex)
            {
                statusLabel.Text = $"Error: {ex.Message}";
                statusLabel.ForeColor = Color.Red;
            }
            finally
            {
                loginButton.Enabled = true;
                loginButton.Text = "Connect";
            }
        }

        private bool ParseInput(string input, out string gameName, out string tagLine)
        {
            gameName = "";
            tagLine = "";

            try
            {
                // Check if it's a Tracker.gg URL
                if (input.Contains("tracker.gg"))
                {
                    // Parse URL: https://tracker.gg/valorant/profile/riot/PlayerName/TAG
                    Uri uri = new Uri(input);
                    string[] segments = uri.Segments;
                    
                    // Find the segments after "riot/"
                    for (int i = 0; i < segments.Length - 1; i++)
                    {
                        if (segments[i].TrimEnd('/') == "riot")
                        {
                            gameName = Uri.UnescapeDataString(segments[i + 1].TrimEnd('/'));
                            if (i + 2 < segments.Length)
                            {
                                tagLine = Uri.UnescapeDataString(segments[i + 2].TrimEnd('/'));
                            }
                            break;
                        }
                    }
                    
                    return !string.IsNullOrEmpty(gameName) && !string.IsNullOrEmpty(tagLine);
                }
                else if (input.Contains("#"))
                {
                    // Parse GameName#Tag format
                    string[] parts = input.Split('#');
                    if (parts.Length == 2)
                    {
                        gameName = parts[0].Trim();
                        tagLine = parts[1].Trim();
                        return !string.IsNullOrEmpty(gameName) && !string.IsNullOrEmpty(tagLine);
                    }
                }
            }
            catch
            {
                // Parsing failed
            }

            return false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Draw form background with gradient
            using (LinearGradientBrush brush = new LinearGradientBrush(
                this.ClientRectangle,
                Color.FromArgb(25, 25, 35),
                Color.FromArgb(35, 35, 45),
                45f))
            {
                e.Graphics.FillRectangle(brush, this.ClientRectangle);
            }
        }
    }
}
