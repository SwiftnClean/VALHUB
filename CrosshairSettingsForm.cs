using System;
using System.Drawing;
using System.Windows.Forms;

namespace VALHUB
{
    public partial class CrosshairSettingsForm : Form
    {
        public float Opacity { get; private set; } = 1.0f;
        public float Scale { get; private set; } = 1.0f;
        public bool StretchToFit { get; private set; } = true;

        private TrackBar opacityTrackBar;
        private TrackBar scaleTrackBar;
        private CheckBox stretchCheckBox;
        private Label opacityLabel;
        private Label scaleLabel;
        private Button okButton;
        private Button cancelButton;
        private Button resetButton;

        public CrosshairSettingsForm(float currentOpacity = 1.0f, float currentScale = 1.0f, bool currentStretch = true)
        {
            this.Opacity = currentOpacity;
            this.Scale = currentScale;
            this.StretchToFit = currentStretch;
            
            InitializeComponent();
            SetupControls();
            LoadCurrentSettings();
        }

        private void SetupControls()
        {
            this.Text = "Crosshair Overlay Settings";
            this.Size = new Size(420, 340);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(32, 34, 37);
            this.ForeColor = Color.White;

            // Opacity settings
            Label opacityTitleLabel = new Label();
            opacityTitleLabel.Text = "Opacity";
            opacityTitleLabel.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            opacityTitleLabel.ForeColor = Color.FromArgb(88, 101, 242);
            opacityTitleLabel.Location = new Point(20, 20);
            opacityTitleLabel.Size = new Size(100, 25);

            opacityTrackBar = new TrackBar();
            opacityTrackBar.Minimum = 10;
            opacityTrackBar.Maximum = 100;
            opacityTrackBar.Value = (int)(Opacity * 100);
            opacityTrackBar.Location = new Point(20, 50);
            opacityTrackBar.Size = new Size(280, 45);
            opacityTrackBar.TickFrequency = 10;
            opacityTrackBar.TickStyle = TickStyle.Both;
            opacityTrackBar.BackColor = Color.FromArgb(32, 34, 37);
            opacityTrackBar.ValueChanged += OpacityTrackBar_ValueChanged;

            opacityLabel = new Label();
            opacityLabel.Text = $"{(int)(Opacity * 100)}%";
            opacityLabel.Location = new Point(310, 55);
            opacityLabel.Size = new Size(60, 20);
            opacityLabel.ForeColor = Color.White;
            opacityLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            opacityLabel.TextAlign = ContentAlignment.MiddleCenter;
            opacityLabel.BackColor = Color.FromArgb(60, 70, 80);
            opacityLabel.BorderStyle = BorderStyle.FixedSingle;

            // Scale settings
            Label scaleTitleLabel = new Label();
            scaleTitleLabel.Text = "Scale";
            scaleTitleLabel.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            scaleTitleLabel.ForeColor = Color.FromArgb(88, 101, 242);
            scaleTitleLabel.Location = new Point(20, 100);
            scaleTitleLabel.Size = new Size(100, 25);

            scaleTrackBar = new TrackBar();
            scaleTrackBar.Minimum = 25;
            scaleTrackBar.Maximum = 300;
            scaleTrackBar.Value = (int)(Scale * 100);
            scaleTrackBar.Location = new Point(20, 130);
            scaleTrackBar.Size = new Size(280, 45);
            scaleTrackBar.TickFrequency = 25;
            scaleTrackBar.TickStyle = TickStyle.Both;
            scaleTrackBar.BackColor = Color.FromArgb(32, 34, 37);
            scaleTrackBar.ValueChanged += ScaleTrackBar_ValueChanged;

            scaleLabel = new Label();
            scaleLabel.Text = $"{(int)(Scale * 100)}%";
            scaleLabel.Location = new Point(310, 135);
            scaleLabel.Size = new Size(60, 20);
            scaleLabel.ForeColor = Color.White;
            scaleLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            scaleLabel.TextAlign = ContentAlignment.MiddleCenter;
            scaleLabel.BackColor = Color.FromArgb(60, 70, 80);
            scaleLabel.BorderStyle = BorderStyle.FixedSingle;

            // Stretch to fit checkbox
            stretchCheckBox = new CheckBox();
            stretchCheckBox.Text = "Stretch to fit screen (overrides scale)";
            stretchCheckBox.Checked = StretchToFit;
            stretchCheckBox.Location = new Point(20, 185);
            stretchCheckBox.Size = new Size(350, 25);
            stretchCheckBox.ForeColor = Color.White;
            stretchCheckBox.Font = new Font("Segoe UI", 10F);
            stretchCheckBox.FlatStyle = FlatStyle.Flat;
            stretchCheckBox.CheckedChanged += StretchCheckBox_CheckedChanged;

            // Toggle keybind label
            Label keybindLabel = new Label();
            keybindLabel.Text = "⌨ Toggle Keybind: Insert (Global)";
            keybindLabel.Font = new Font("Segoe UI", 10F, FontStyle.Italic);
            keybindLabel.ForeColor = Color.FromArgb(88, 101, 242);
            keybindLabel.Location = new Point(20, 220);
            keybindLabel.Size = new Size(350, 20);
            keybindLabel.TextAlign = ContentAlignment.MiddleCenter;

            // Buttons
            okButton = new Button();
            okButton.Text = "OK";
            okButton.BackColor = Color.FromArgb(255, 70, 85);
            okButton.ForeColor = Color.White;
            okButton.FlatStyle = FlatStyle.Flat;
            okButton.FlatAppearance.BorderSize = 0;
            okButton.Location = new Point(220, 260);
            okButton.Size = new Size(85, 35);
            okButton.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            okButton.Click += OkButton_Click;

            cancelButton = new Button();
            cancelButton.Text = "Cancel";
            cancelButton.BackColor = Color.FromArgb(60, 70, 80);
            cancelButton.ForeColor = Color.White;
            cancelButton.FlatStyle = FlatStyle.Flat;
            cancelButton.FlatAppearance.BorderSize = 0;
            cancelButton.Location = new Point(315, 260);
            cancelButton.Size = new Size(85, 35);
            cancelButton.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            cancelButton.Click += CancelButton_Click;

            resetButton = new Button();
            resetButton.Text = "Reset";
            resetButton.BackColor = Color.FromArgb(100, 110, 120);
            resetButton.ForeColor = Color.White;
            resetButton.FlatStyle = FlatStyle.Flat;
            resetButton.FlatAppearance.BorderSize = 0;
            resetButton.Location = new Point(125, 260);
            resetButton.Size = new Size(85, 35);
            resetButton.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            resetButton.Click += ResetButton_Click;

            this.Controls.AddRange(new Control[] {
                opacityTitleLabel, opacityTrackBar, opacityLabel,
                scaleTitleLabel, scaleTrackBar, scaleLabel,
                stretchCheckBox, keybindLabel, okButton, cancelButton, resetButton
            });
        }

        private void LoadCurrentSettings()
        {
            opacityTrackBar.Value = (int)(Opacity * 100);
            scaleTrackBar.Value = (int)(Scale * 100);
            stretchCheckBox.Checked = StretchToFit;
            UpdateLabels();
            UpdateControlStates();
        }

        private void OpacityTrackBar_ValueChanged(object sender, EventArgs e)
        {
            Opacity = opacityTrackBar.Value / 100.0f;
            UpdateLabels();
        }

        private void ScaleTrackBar_ValueChanged(object sender, EventArgs e)
        {
            Scale = scaleTrackBar.Value / 100.0f;
            UpdateLabels();
        }

        private void StretchCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            StretchToFit = stretchCheckBox.Checked;
            UpdateControlStates();
        }

        private void UpdateLabels()
        {
            opacityLabel.Text = $"{(int)(Opacity * 100)}%";
            scaleLabel.Text = $"{(int)(Scale * 100)}%";
        }

        private void UpdateControlStates()
        {
            scaleTrackBar.Enabled = !StretchToFit;
            scaleLabel.Enabled = !StretchToFit;
        }

        private void OkButton_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void CancelButton_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void ResetButton_Click(object sender, EventArgs e)
        {
            Opacity = 1.0f;
            Scale = 1.0f;
            StretchToFit = true;
            LoadCurrentSettings();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.AutoScaleDimensions = new SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(420, 340);
            this.Name = "CrosshairSettingsForm";
            this.ResumeLayout(false);
        }
    }
}
