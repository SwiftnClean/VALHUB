using System;
using System.Drawing;
using System.Windows.Forms;

namespace VALHUB
{
    public partial class CrosshairOverlayForm : Form
    {
        private PictureBox crosshairPictureBox = null!;
        private string imagePath;
        private float opacity = 1.0f;
        private float scale = 1.0f;
        private bool stretchToFit = true;

        public CrosshairOverlayForm(string imagePath, float opacity = 1.0f, float scale = 1.0f, bool stretchToFit = true)
        {
            this.imagePath = imagePath;
            this.opacity = opacity;
            this.scale = scale;
            this.stretchToFit = stretchToFit;
            InitializeComponent();
            SetupOverlay();
            LoadCrosshairImage();
        }

        private void SetupOverlay()
        {
            // Make form topmost and borderless
            this.TopMost = true;
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;
            this.BackColor = Color.Black;
            this.TransparencyKey = Color.Black;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.Bounds = Screen.PrimaryScreen.Bounds;
            this.Opacity = opacity;

            // Make form click-through for everything except the image
            this.SetStyle(ControlStyles.SupportsTransparentBackColor, true);

            // Remove ESC and click handlers - overlay should only be controlled by toggle
        }

        private void LoadCrosshairImage()
        {
            try
            {
                crosshairPictureBox = new PictureBox();
                crosshairPictureBox.Image = Image.FromFile(imagePath);
                crosshairPictureBox.BackColor = Color.Transparent;

                if (stretchToFit)
                {
                    // Stretch to fit entire screen
                    crosshairPictureBox.SizeMode = PictureBoxSizeMode.StretchImage;
                    crosshairPictureBox.Dock = DockStyle.Fill;
                }
                else
                {
                    // Use custom scaling
                    crosshairPictureBox.SizeMode = PictureBoxSizeMode.Zoom;
                    int scaledWidth = (int)(crosshairPictureBox.Image.Width * scale);
                    int scaledHeight = (int)(crosshairPictureBox.Image.Height * scale);
                    crosshairPictureBox.Size = new Size(scaledWidth, scaledHeight);
                    
                    // Center the crosshair on screen
                    int centerX = (Screen.PrimaryScreen.Bounds.Width - scaledWidth) / 2;
                    int centerY = (Screen.PrimaryScreen.Bounds.Height - scaledHeight) / 2;
                    crosshairPictureBox.Location = new Point(centerX, centerY);
                }

                // Remove click handler - overlay should only be controlled by toggle

                this.Controls.Add(crosshairPictureBox);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading crosshair image: {ex.Message}", 
                              "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.AutoScaleDimensions = new SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(800, 600);
            this.Name = "CrosshairOverlayForm";
            this.Text = "Crosshair Overlay";
            this.ResumeLayout(false);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // Remove auto-close timer - overlay should persist until toggled off
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                crosshairPictureBox?.Image?.Dispose();
                crosshairPictureBox?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
