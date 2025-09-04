using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.IO;
using System.Media;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Numerics;
using ImGuiNET;
using DrawingPoint = System.Drawing.Point;

namespace VALHUB
{
    public partial class ImGuiForm : Form
    {
        private Color _backgroundColor = Color.FromArgb(16, 16, 24);
        private Color _accentColor = Color.FromArgb(0, 255, 127); // Neon green
        private Color _secondaryAccent = Color.FromArgb(64, 224, 255); // Cyan blue
        private Color _textColor = Color.FromArgb(240, 240, 240);
        private Color _headerColor = Color.FromArgb(22, 22, 32);
        private Color _tabHeaderColor = Color.FromArgb(22, 22, 32);
        private Color _tabActiveColor = Color.FromArgb(0, 255, 127, 20); // Semi-transparent accent
        private Color _tabHoverColor = Color.FromArgb(30, 30, 45);
        private Color _cardColor = Color.FromArgb(28, 28, 40);
        private Color _borderColor = Color.FromArgb(45, 45, 60);
        
        private Panel? _tabHeaderPanel;
        private Panel? _contentPanel;
        private Button[]? _tabButtons;
        private int _selectedTab = 0;
        
        private string[] _tabNames = { "Dashboard", "Designer", "Weapons", "Crosshair", "Settings" };
        private string[] _tabIcons = { "📊", "🎨", "🔫", "🎯", "⚙️" };
        
        // Sound effects
        private SoundPlayer? _hoverSound;
        private SoundPlayer? _clickSound;
        
        // ImGui rendering
        private Panel? _imguiPanel;
        private System.Windows.Forms.Timer? _renderTimer;
        
        // Crosshair Designer
        private bool _showCrosshairDesigner = false;
        private CrosshairSettings _crosshairSettings = new CrosshairSettings();
        
        // ImGui Designer
        private bool _imguiInitialized = false;
        private IntPtr _imguiContext = IntPtr.Zero;
        // Removed unused CrosshairDesignerState
        
        // FPS Counter
        private Label? _fpsLabel;
        private System.Windows.Forms.Timer? _fpsTimer;
        private int _frameCount = 0;
        private DateTime _lastFpsUpdate = DateTime.Now;
        
        // Player Stats
        private PlayerProfile? _currentPlayerProfile;
        private Panel? _statsPanel;
        
        // Discord Integration
        private DiscordServerInfo? _discordServerInfo;
        private System.Windows.Forms.Timer? _discordUpdateTimer;
        
        public ImGuiForm()
        {
            InitializeComponent();
            
            this.WindowState = FormWindowState.Normal;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.BackColor = _backgroundColor;
            this.DoubleBuffered = true;
            this.Size = new Size(1200, 800);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(800, 600);
            
            // Enable double buffering for smooth rendering
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer, true);
            
            InitializeSounds();
            CreateTabHeader();
            CreateImGuiContentArea();
            CreateFpsCounter();
            InitializeDiscordIntegration();
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            
            // Form properties
            this.AutoScaleDimensions = new SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(1600, 1000);
            this.Name = "ImGuiForm";
            this.Text = "VALHUB v1.2 - Dark Edition";
            
            this.ResumeLayout(false);
        }

        private void SetupForm()
        {
            this.Text = "VALHUB v1.2 - Clean Edition";
            this.Size = new Size(1200, 800);
            this.MinimumSize = new Size(900, 600);
            this.BackColor = _backgroundColor;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.StartPosition = FormStartPosition.CenterScreen;
            
            // Enable double buffering for smooth rendering
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer, true);
            this.DoubleBuffered = true;
            
            // Handle window events
            this.KeyDown += OnKeyDown;
            this.FormClosing += OnFormClosing;
        }

        private void CreateTabHeader()
        {
            _tabHeaderPanel = new Panel();
            _tabHeaderPanel.Height = 80;
            _tabHeaderPanel.Dock = DockStyle.Top;
            _tabHeaderPanel.BackColor = _headerColor;
            _tabHeaderPanel.Paint += TabHeader_Paint;
            
            // Create tab buttons dynamically from arrays
            _tabButtons = new Button[_tabNames.Length];
            int xPos = 30;
            
            for (int i = 0; i < _tabNames.Length; i++)
            {
                _tabButtons[i] = CreateTabButton(_tabNames[i], _tabIcons[i], i, xPos);
                _tabHeaderPanel.Controls.Add(_tabButtons[i]);
                xPos += 180; // Space between tabs
            }
            this.Controls.Add(_tabHeaderPanel);
            
            // Set initial active tab
            UpdateActiveTab();
        }

        private void CreateContentArea()
        {
            _contentPanel = new Panel();
            _contentPanel.Dock = DockStyle.Fill;
            _contentPanel.BackColor = Color.FromArgb(18, 18, 28);
            _contentPanel.AutoScroll = true; // Enable scrolling for content
            _contentPanel.Padding = new Padding(10); // Add padding for better layout
            
            this.Controls.Add(_contentPanel);
            
            // Load initial content
            ShowContent(_selectedTab);
        }

        private Button CreateTabButton(string text, string icon, int index, int x)
        {
            Button btn = new Button();
            btn.Text = ""; // Remove text to prevent double rendering
            btn.Tag = $"{icon}  {text}"; // Store text in Tag for custom drawing
            btn.Size = new Size(160, 50);
            btn.Location = new DrawingPoint(x, 16);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = Color.Transparent;
            btn.ForeColor = _textColor;
            btn.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            btn.TextAlign = ContentAlignment.MiddleCenter;
            btn.Cursor = Cursors.Hand;
            btn.Paint += (s, e) => TabButton_Paint(s, e, index);
            
            btn.Click += (s, e) => {
                PlayClickSound();
                _selectedTab = index;
                UpdateActiveTab();
                ShowContent(index);
            };
            
            // Enhanced hover effects with sound
            btn.MouseEnter += (s, e) => {
                if (index != _selectedTab)
                {
                    btn.BackColor = _tabHoverColor;
                    btn.ForeColor = _accentColor;
                    PlayHoverSound();
                }
                btn.Invalidate();
            };
            
            btn.MouseLeave += (s, e) => {
                if (index != _selectedTab)
                {
                    btn.BackColor = Color.Transparent;
                    btn.ForeColor = _textColor;
                }
                btn.Invalidate();
            };
            
            return btn;
        }

        private void UpdateActiveTab()
        {
            if (_tabButtons == null) return;
            
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                if (i == _selectedTab)
                {
                    _tabButtons[i].BackColor = _tabActiveColor;
                    _tabButtons[i].ForeColor = _accentColor;
                    _tabButtons[i].Font = new Font("Segoe UI", 11F, FontStyle.Bold);
                }
                else
                {
                    _tabButtons[i].BackColor = Color.Transparent;
                    _tabButtons[i].ForeColor = _textColor;
                    _tabButtons[i].Font = new Font("Segoe UI", 11F, FontStyle.Regular);
                }
                _tabButtons[i].Invalidate();
            }
        }

        private void ShowContent(int tabIndex)
        {
            if (_imguiPanel == null) return;
            
            // Clear existing content
            _imguiPanel.Controls.Clear();
            
            // Update selected tab and create content
            _selectedTab = tabIndex;
            UpdateImGuiContent();
        }

        private void CreateDashboardContent()
        {
            // Mathematical grid system - 24px base unit for perfect alignment
            const int GRID_UNIT = 24;
            const int MARGIN = GRID_UNIT;
            const int GAP = GRID_UNIT / 2; // 12px gaps
            
            int contentWidth = _contentPanel!.Width - (MARGIN * 2);
            int currentY = MARGIN;
            
            // Hero section - perfectly aligned
            Panel heroPanel = CreateResponsiveHeroPanel(contentWidth, currentY);
            currentY += heroPanel.Height + GAP;
            
            // Stats cards - mathematically spaced
            Panel statsContainer = CreatePerfectStatsGrid(contentWidth, currentY);
            currentY += statsContainer.Height + GRID_UNIT;
            
            // Quick actions - full width responsive
            Panel actionsPanel = CreateResponsiveActionsPanel(contentWidth, currentY);
            currentY += actionsPanel.Height + GAP;
            
            // Bottom row - perfectly split 50/50
            var bottomPanels = CreatePerfectBottomRow(contentWidth, currentY);
            
            _contentPanel.Controls.AddRange(new Control[] { 
                heroPanel, statsContainer, actionsPanel, bottomPanels.left, bottomPanels.right 
            });
        }

        private Panel CreateEnhancedStatCard(string number, string title, string subtitle, Color accentColor, int x)
        {
            Panel card = new Panel();
            card.Size = new Size(280, 180);
            card.Location = new DrawingPoint(x, 0);
            card.BackColor = _cardColor;
            card.Cursor = Cursors.Hand;
            card.Paint += (s, e) => StatCard_Paint(s, e, accentColor);
            
            // Enhanced hover effect
            card.MouseEnter += (s, e) => {
                card.BackColor = Color.FromArgb(40, 40, 55);
                card.Invalidate();
            };
            card.MouseLeave += (s, e) => {
                card.BackColor = _cardColor;
                card.Invalidate();
            };
            
            Label numberLabel = new Label();
            numberLabel.Text = number;
            numberLabel.Font = new Font("Segoe UI", 36F, FontStyle.Bold);
            numberLabel.ForeColor = accentColor;
            numberLabel.Location = new DrawingPoint(30, 30);
            numberLabel.AutoSize = true;
            numberLabel.BackColor = Color.Transparent;
            
            Label titleLabel = new Label();
            titleLabel.Text = title;
            titleLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            titleLabel.ForeColor = _textColor;
            titleLabel.Location = new DrawingPoint(30, 90);
            titleLabel.AutoSize = true;
            titleLabel.BackColor = Color.Transparent;
            
            Label subLabel = new Label();
            subLabel.Text = subtitle;
            subLabel.Font = new Font("Segoe UI", 11F);
            subLabel.ForeColor = Color.FromArgb(180, 180, 180);
            subLabel.Location = new DrawingPoint(30, 120);
            subLabel.AutoSize = true;
            subLabel.BackColor = Color.Transparent;
            
            // Enhanced progress indicator
            Panel progressBar = new Panel();
            progressBar.Size = new Size(220, 6);
            progressBar.Location = new DrawingPoint(30, 150);
            progressBar.BackColor = Color.FromArgb(50, 50, 65);
            
            Panel progressFill = new Panel();
            progressFill.Size = new Size(165, 6);
            progressFill.Location = new DrawingPoint(0, 0);
            progressFill.BackColor = accentColor;
            progressBar.Controls.Add(progressFill);
            
            card.Controls.AddRange(new Control[] { numberLabel, titleLabel, subLabel, progressBar });
            return card;
        }

        private void CreateWeaponsContent()
        {
            Label titleLabel = new Label();
            titleLabel.Text = "";
            titleLabel.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titleLabel.ForeColor = _accentColor;
            titleLabel.Location = new DrawingPoint(10, 10);
            titleLabel.AutoSize = true;
            
            // Weapon categories
            string[] categories = { "Sidearms", "SMGs", "Rifles", "Shotguns", "Snipers", "LMGs" };
            
            Panel weaponsPanel = new Panel();
            weaponsPanel.Location = new DrawingPoint(10, 50);
            weaponsPanel.Size = new Size(_contentPanel!.ClientSize.Width - 20, _contentPanel.ClientSize.Height - 60); // Use ClientSize
            weaponsPanel.BackColor = Color.Transparent;
            weaponsPanel.AutoScroll = true;
            weaponsPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            
            int yPos = 10;
            int totalHeight = 0;
            foreach (string category in categories)
            {
                Panel categoryPanel = CreateWeaponCategory(category, yPos);
                categoryPanel.Width = weaponsPanel.ClientSize.Width - 20; // Use ClientSize for proper width
                weaponsPanel.Controls.Add(categoryPanel);
                yPos += 60; // Reduced spacing for collapsed panels
                totalHeight = yPos;
            }
            
            // Ensure proper scroll area
            weaponsPanel.AutoScrollMinSize = new Size(0, totalHeight + 20);
            
            _contentPanel!.Controls.AddRange(new Control[] { titleLabel, weaponsPanel });
        }

        private Panel CreateWeaponCategory(string category, int y)
        {
            Panel categoryPanel = new Panel();
            categoryPanel.Size = new Size(800, 50); // Start collapsed
            categoryPanel.Location = new DrawingPoint(5, y);
            categoryPanel.BackColor = Color.FromArgb(25, 25, 40);
            categoryPanel.BorderStyle = BorderStyle.FixedSingle;
            categoryPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            categoryPanel.Tag = false; // Collapsed state
            
            // Header panel for click area
            Panel headerPanel = new Panel();
            headerPanel.Size = new Size(800, 50);
            headerPanel.Location = new DrawingPoint(0, 0);
            headerPanel.BackColor = Color.Transparent;
            headerPanel.Cursor = Cursors.Hand;
            
            // Collapse/Expand button
            Button toggleButton = new Button();
            toggleButton.Text = ""; // Right arrow for collapsed
            toggleButton.Size = new Size(25, 25);
            toggleButton.Location = new DrawingPoint(10, 12);
            toggleButton.BackColor = Color.Transparent;
            toggleButton.ForeColor = _accentColor;
            toggleButton.FlatStyle = FlatStyle.Flat;
            toggleButton.FlatAppearance.BorderColor = _accentColor;
            toggleButton.Font = new Font("Segoe UI", 10F);
            
            Label categoryLabel = new Label();
            categoryLabel.Text = category;
            categoryLabel.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            categoryLabel.ForeColor = _accentColor;
            categoryLabel.Location = new DrawingPoint(45, 15);
            categoryLabel.AutoSize = true;
            categoryLabel.BackColor = Color.Transparent;
            categoryLabel.Cursor = Cursors.Hand;
            
            Label weaponCount = new Label();
            weaponCount.Text = "3-5 weapons";
            weaponCount.Font = new Font("Segoe UI", 9F);
            weaponCount.ForeColor = Color.FromArgb(150, 150, 150);
            weaponCount.Location = new DrawingPoint(200, 18);
            weaponCount.AutoSize = true;
            weaponCount.BackColor = Color.Transparent;
            
            // Content panel (initially hidden)
            Panel contentPanel = new Panel();
            contentPanel.Size = new Size(780, 80);
            contentPanel.Location = new DrawingPoint(10, 55);
            contentPanel.BackColor = Color.FromArgb(20, 20, 35);
            contentPanel.Visible = false;
            
            // Add weapon icons/buttons to content panel
            Button weaponBtn1 = CreateWeaponButton("", new DrawingPoint(20, 20));
            Button weaponBtn2 = CreateWeaponButton("", new DrawingPoint(65, 20));
            Button weaponBtn3 = CreateWeaponButton("", new DrawingPoint(110, 20));
            Button weaponBtn4 = CreateWeaponButton("", new DrawingPoint(155, 20));
            Button weaponBtn5 = CreateWeaponButton("", new DrawingPoint(200, 20));
            
            contentPanel.Controls.AddRange(new Control[] { weaponBtn1, weaponBtn2, weaponBtn3, weaponBtn4, weaponBtn5 });
            
            // Toggle functionality
            EventHandler toggleHandler = (s, e) => {
                bool isExpanded = (bool)categoryPanel.Tag;
                if (isExpanded)
                {
                    // Collapse
                    categoryPanel.Height = 50;
                    contentPanel.Visible = false;
                    toggleButton.Text = "";
                    categoryPanel.Tag = false;
                }
                else
                {
                    // Expand
                    categoryPanel.Height = 135;
                    contentPanel.Visible = true;
                    toggleButton.Text = "";
                    categoryPanel.Tag = true;
                }
            };
            
            toggleButton.Click += toggleHandler;
            categoryLabel.Click += toggleHandler;
            headerPanel.Click += toggleHandler;
            
            headerPanel.Controls.AddRange(new Control[] { toggleButton, categoryLabel, weaponCount });
            categoryPanel.Controls.AddRange(new Control[] { headerPanel, contentPanel });
            
            return categoryPanel;
        }

        private Button CreateWeaponButton(string icon, Point location)
        {
            Button btn = new Button();
            btn.Text = icon;
            btn.Size = new Size(35, 35);
            btn.Location = location;
            btn.BackColor = Color.FromArgb(40, 40, 60);
            btn.ForeColor = _accentColor;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = _accentColor;
            btn.Font = new Font("Segoe UI", 8F);
            btn.Cursor = Cursors.Hand;
            
            // Hover effect
            btn.MouseEnter += (s, e) => {
                btn.BackColor = Color.FromArgb(60, 60, 80);
            };
            btn.MouseLeave += (s, e) => {
                btn.BackColor = Color.FromArgb(40, 40, 60);
            };
            
            return btn;
        }

        private void CreateSettingsContent()
        {
            Label titleLabel = new Label();
            titleLabel.Text = "";
            titleLabel.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titleLabel.ForeColor = _accentColor;
            titleLabel.Location = new DrawingPoint(20, 20);
            titleLabel.AutoSize = true;
            
            Panel settingsPanel = new Panel();
            settingsPanel.Location = new DrawingPoint(20, 70);
            settingsPanel.Size = new Size(_contentPanel!.Width - 60, 300); // Responsive width
            settingsPanel.BackColor = Color.FromArgb(25, 25, 40);
            settingsPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            CheckBox animationsCheck = new CheckBox();
            animationsCheck.Text = "Enable Animations";
            animationsCheck.ForeColor = _textColor;
            animationsCheck.Font = new Font("Segoe UI", 12F);
            animationsCheck.Location = new DrawingPoint(30, 30);
            animationsCheck.AutoSize = true;
            animationsCheck.Checked = true;
            
            CheckBox tooltipsCheck = new CheckBox();
            tooltipsCheck.Text = "Show Tooltips";
            tooltipsCheck.ForeColor = _textColor;
            tooltipsCheck.Font = new Font("Segoe UI", 12F);
            tooltipsCheck.Location = new DrawingPoint(30, 70);
            tooltipsCheck.AutoSize = true;
            tooltipsCheck.Checked = true;
            
            CheckBox autoUpdateCheck = new CheckBox();
            autoUpdateCheck.Text = "Auto-Update";
            autoUpdateCheck.ForeColor = _textColor;
            autoUpdateCheck.Font = new Font("Segoe UI", 12F);
            autoUpdateCheck.Location = new DrawingPoint(30, 110);
            autoUpdateCheck.AutoSize = true;
            
            settingsPanel.Controls.AddRange(new Control[] { animationsCheck, tooltipsCheck, autoUpdateCheck });
            _contentPanel!.Controls.AddRange(new Control[] { titleLabel, settingsPanel });
        }

        private void CreateHelpContent()
        {
            Label titleLabel = new Label();
            titleLabel.Text = "";
            titleLabel.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titleLabel.ForeColor = _accentColor;
            titleLabel.Location = new DrawingPoint(20, 20);
            titleLabel.AutoSize = true;
            
            Label appLabel = new Label();
            appLabel.Text = "VALHUB v1.2";
            appLabel.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            appLabel.ForeColor = _textColor;
            appLabel.Location = new DrawingPoint(20, 70);
            appLabel.AutoSize = true;
            
            Label authorLabel = new Label();
            authorLabel.Text = "Created by VT Sωıft";
            authorLabel.Font = new Font("Segoe UI", 12F);
            authorLabel.ForeColor = Color.FromArgb(150, 150, 150);
            authorLabel.Location = new DrawingPoint(20, 100);
            authorLabel.AutoSize = true;
            
            Label featuresLabel = new Label();
            featuresLabel.Text = "Features:\n• Modern dark interface\n• CSGO cheat-style design\n• Smooth animations\n• Neon accent colors\n• Complete weapon database";
            featuresLabel.Font = new Font("Segoe UI", 11F);
            featuresLabel.ForeColor = _textColor;
            featuresLabel.Location = new DrawingPoint(20, 140);
            featuresLabel.Size = new Size(_contentPanel!.Width - 60, 200); // Responsive width
            featuresLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            _contentPanel!.Controls.AddRange(new Control[] { titleLabel, appLabel, authorLabel, featuresLabel });
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
                this.Close();
        }
        
        private void TabHeader_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            
            // Draw subtle gradient background
            using (LinearGradientBrush brush = new LinearGradientBrush(
                new Rectangle(0, 0, _tabHeaderPanel!.Width, _tabHeaderPanel.Height),
                _tabHeaderColor,
                Color.FromArgb(18, 18, 28),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(brush, 0, 0, _tabHeaderPanel.Width, _tabHeaderPanel.Height);
            }
            
            // Draw bottom border
            using (Pen borderPen = new Pen(_borderColor, 1))
            {
                g.DrawLine(borderPen, 0, _tabHeaderPanel.Height - 1, _tabHeaderPanel.Width, _tabHeaderPanel.Height - 1);
            }
        }
        
        private void TabButton_Paint(object? sender, PaintEventArgs e, int index)
        {
            Button? btn = sender as Button;
            if (btn == null) return;
            
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            
            Rectangle rect = new Rectangle(0, 0, btn.Width, btn.Height);
            
            // Active tab styling
            if (index == _selectedTab)
            {
                // Rounded rectangle background for active tab
                using (GraphicsPath path = new GraphicsPath())
                {
                    int radius = 8;
                    path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                    path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                    path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                    path.CloseFigure();
                    
                    // Background gradient for active tab
                    using (LinearGradientBrush brush = new LinearGradientBrush(
                        rect, Color.FromArgb(60, _accentColor), Color.FromArgb(30, _accentColor), LinearGradientMode.Vertical))
                    {
                        g.FillPath(brush, path);
                    }
                    
                    // Border for active tab
                    using (Pen borderPen = new Pen(Color.FromArgb(120, _accentColor), 2))
                    {
                        g.DrawPath(borderPen, path);
                    }
                }
                
                // Bottom accent line
                using (Pen accentPen = new Pen(_accentColor, 4))
                {
                    g.DrawLine(accentPen, 15, btn.Height - 2, btn.Width - 15, btn.Height - 2);
                }
            }
            else if (btn.BackColor != Color.Transparent) // Hover state
            {
                // Subtle hover background
                using (GraphicsPath path = new GraphicsPath())
                {
                    int radius = 6;
                    path.AddArc(rect.X + 2, rect.Y + 2, radius, radius, 180, 90);
                    path.AddArc(rect.Right - radius - 2, rect.Y + 2, radius, radius, 270, 90);
                    path.AddArc(rect.Right - radius - 2, rect.Bottom - radius - 2, radius, radius, 0, 90);
                    path.AddArc(rect.X + 2, rect.Bottom - radius - 2, radius, radius, 90, 90);
                    path.CloseFigure();
                    
                    using (SolidBrush hoverBrush = new SolidBrush(Color.FromArgb(40, _accentColor)))
                    {
                        g.FillPath(hoverBrush, path);
                    }
                    
                    using (Pen hoverPen = new Pen(Color.FromArgb(80, _accentColor), 1))
                    {
                        g.DrawPath(hoverPen, path);
                    }
                }
            }
            
            // Draw button text manually from Tag
            string? text = btn.Tag?.ToString();
            if (!string.IsNullOrEmpty(text))
            {
                using (SolidBrush textBrush = new SolidBrush(btn.ForeColor))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(text, btn.Font, textBrush, rect, sf);
                }
            }
        }
        
        private void OnFormClosing(object? sender, FormClosingEventArgs e)
        {
            // Clean shutdown
        }

        private void HeroPanel_Paint(object? sender, PaintEventArgs e)
        {
            Panel? panel = sender as Panel;
            if (panel == null) return;
            
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            
            Rectangle rect = new Rectangle(0, 0, panel.Width, panel.Height);
            
            // Gradient background
            using (LinearGradientBrush brush = new LinearGradientBrush(
                rect, _cardColor, Color.FromArgb(32, 32, 45), LinearGradientMode.Horizontal))
            {
                g.FillRectangle(brush, rect);
            }
            
            // Border
            using (Pen borderPen = new Pen(_borderColor, 1))
            {
                g.DrawRectangle(borderPen, 0, 0, panel.Width - 1, panel.Height - 1);
            }
            
            // Accent line
            using (Pen accentPen = new Pen(_accentColor, 2))
            {
                g.DrawLine(accentPen, 0, 0, panel.Width, 0);
            }
        }
        
        private void StatCard_Paint(object? sender, PaintEventArgs e, Color accentColor)
        {
            Panel? panel = sender as Panel;
            if (panel == null) return;
            
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            
            Rectangle rect = new Rectangle(0, 0, panel.Width, panel.Height);
            
            // Enhanced rounded rectangle with shadow effect
            using (GraphicsPath path = new GraphicsPath())
            {
                int radius = 12;
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();
                
                // Shadow effect
                Rectangle shadowRect = new Rectangle(rect.X + 2, rect.Y + 2, rect.Width, rect.Height);
                using (GraphicsPath shadowPath = new GraphicsPath())
                {
                    shadowPath.AddArc(shadowRect.X, shadowRect.Y, radius, radius, 180, 90);
                    shadowPath.AddArc(shadowRect.Right - radius, shadowRect.Y, radius, radius, 270, 90);
                    shadowPath.AddArc(shadowRect.Right - radius, shadowRect.Bottom - radius, radius, radius, 0, 90);
                    shadowPath.AddArc(shadowRect.X, shadowRect.Bottom - radius, radius, radius, 90, 90);
                    shadowPath.CloseFigure();
                    
                    using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(30, 0, 0, 0)))
                    {
                        g.FillPath(shadowBrush, shadowPath);
                    }
                }
                
                // Gradient background
                using (LinearGradientBrush gradientBrush = new LinearGradientBrush(
                    rect, panel.BackColor, Color.FromArgb(panel.BackColor.R + 5, panel.BackColor.G + 5, panel.BackColor.B + 10), LinearGradientMode.Vertical))
                {
                    g.FillPath(gradientBrush, path);
                }
                
                // Enhanced border with glow
                using (Pen borderPen = new Pen(Color.FromArgb(100, accentColor), 2))
                {
                    g.DrawPath(borderPen, path);
                }
                
                // Inner glow effect
                using (Pen glowPen = new Pen(Color.FromArgb(40, accentColor), 1))
                {
                    Rectangle innerRect = new Rectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);
                    using (GraphicsPath innerPath = new GraphicsPath())
                    {
                        int innerRadius = radius - 1;
                        innerPath.AddArc(innerRect.X, innerRect.Y, innerRadius, innerRadius, 180, 90);
                        innerPath.AddArc(innerRect.Right - innerRadius, innerRect.Y, innerRadius, innerRadius, 270, 90);
                        innerPath.AddArc(innerRect.Right - innerRadius, innerRect.Bottom - innerRadius, innerRadius, innerRadius, 0, 90);
                        innerPath.AddArc(innerRect.X, innerRect.Bottom - innerRadius, innerRadius, innerRadius, 90, 90);
                        innerPath.CloseFigure();
                        g.DrawPath(glowPen, innerPath);
                    }
                }
            }
        }
        
        private void CreateImGuiContentArea()
        {
            _imguiPanel = new Panel();
            _imguiPanel.Dock = DockStyle.Fill;
            _imguiPanel.BackColor = _backgroundColor;
            _imguiPanel.Padding = new Padding(0, 80, 0, 0); // Space for tab header
            
            // Enable double buffering to prevent flicker
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, _imguiPanel, new object[] { true });
            
            this.Controls.Add(_imguiPanel);
            
            // Initialize ImGui rendering
            InitializeImGui();
        }
        
        private void InitializeImGui()
        {
            try
            {
                // Initialize ImGui context
                _imguiContext = ImGui.CreateContext();
                _imguiInitialized = true;
                SetupImGuiStyle();
                
                // Create initial content without timer to prevent flickering
                // Content creation handled in UpdateImGuiContent()
            }
            catch (Exception ex)
            {
                _imguiInitialized = false;
                _imguiContext = IntPtr.Zero;
                // Fallback to regular Windows Forms content if ImGui fails
                CreateFallbackContent();
            }
        }
        
        private void SetupImGuiStyle()
        {
            if (!_imguiInitialized || _imguiContext == IntPtr.Zero) return;
            
            ImGui.SetCurrentContext(_imguiContext);
            var style = ImGui.GetStyle();
            var colors = style.Colors;
            
            // Dark theme with neon accents matching your design
            colors[(int)ImGuiCol.WindowBg] = new Vector4(0.06f, 0.06f, 0.09f, 1.00f); // _backgroundColor
            colors[(int)ImGuiCol.ChildBg] = new Vector4(0.09f, 0.09f, 0.13f, 1.00f); // _cardColor
            colors[(int)ImGuiCol.PopupBg] = new Vector4(0.09f, 0.09f, 0.13f, 1.00f);
            colors[(int)ImGuiCol.Border] = new Vector4(0.00f, 1.00f, 0.50f, 0.30f); // _accentColor with alpha
            colors[(int)ImGuiCol.FrameBg] = new Vector4(0.13f, 0.13f, 0.18f, 1.00f);
            colors[(int)ImGuiCol.FrameBgHovered] = new Vector4(0.00f, 1.00f, 0.50f, 0.20f);
            colors[(int)ImGuiCol.FrameBgActive] = new Vector4(0.00f, 1.00f, 0.50f, 0.30f);
            colors[(int)ImGuiCol.TitleBg] = new Vector4(0.09f, 0.09f, 0.13f, 1.00f);
            colors[(int)ImGuiCol.TitleBgActive] = new Vector4(0.00f, 1.00f, 0.50f, 0.30f);
            colors[(int)ImGuiCol.MenuBarBg] = new Vector4(0.09f, 0.09f, 0.13f, 1.00f);
            colors[(int)ImGuiCol.ScrollbarBg] = new Vector4(0.06f, 0.06f, 0.09f, 1.00f);
            colors[(int)ImGuiCol.ScrollbarGrab] = new Vector4(0.00f, 1.00f, 0.50f, 0.50f);
            colors[(int)ImGuiCol.ScrollbarGrabHovered] = new Vector4(0.00f, 1.00f, 0.50f, 0.70f);
            colors[(int)ImGuiCol.ScrollbarGrabActive] = new Vector4(0.00f, 1.00f, 0.50f, 1.00f);
            colors[(int)ImGuiCol.CheckMark] = new Vector4(0.00f, 1.00f, 0.50f, 1.00f);
            colors[(int)ImGuiCol.SliderGrab] = new Vector4(0.00f, 1.00f, 0.50f, 0.70f);
            colors[(int)ImGuiCol.SliderGrabActive] = new Vector4(0.00f, 1.00f, 0.50f, 1.00f);
            colors[(int)ImGuiCol.Button] = new Vector4(0.13f, 0.13f, 0.18f, 1.00f);
            colors[(int)ImGuiCol.ButtonHovered] = new Vector4(0.00f, 1.00f, 0.50f, 0.20f);
            colors[(int)ImGuiCol.ButtonActive] = new Vector4(0.00f, 1.00f, 0.50f, 0.30f);
            colors[(int)ImGuiCol.Header] = new Vector4(0.00f, 1.00f, 0.50f, 0.20f);
            colors[(int)ImGuiCol.HeaderHovered] = new Vector4(0.00f, 1.00f, 0.50f, 0.30f);
            colors[(int)ImGuiCol.HeaderActive] = new Vector4(0.00f, 1.00f, 0.50f, 0.40f);
            colors[(int)ImGuiCol.Separator] = new Vector4(0.00f, 1.00f, 0.50f, 0.30f);
            colors[(int)ImGuiCol.SeparatorHovered] = new Vector4(0.00f, 1.00f, 0.50f, 0.50f);
            colors[(int)ImGuiCol.SeparatorActive] = new Vector4(0.00f, 1.00f, 0.50f, 0.70f);
            colors[(int)ImGuiCol.ResizeGrip] = new Vector4(0.00f, 1.00f, 0.50f, 0.30f);
            colors[(int)ImGuiCol.ResizeGripHovered] = new Vector4(0.00f, 1.00f, 0.50f, 0.50f);
            colors[(int)ImGuiCol.ResizeGripActive] = new Vector4(0.00f, 1.00f, 0.50f, 0.70f);
            colors[(int)ImGuiCol.Tab] = new Vector4(0.13f, 0.13f, 0.18f, 1.00f);
            colors[(int)ImGuiCol.TabHovered] = new Vector4(0.00f, 1.00f, 0.50f, 0.30f);
            colors[(int)ImGuiCol.TabActive] = new Vector4(0.00f, 1.00f, 0.50f, 0.40f);
            colors[(int)ImGuiCol.TabUnfocused] = new Vector4(0.09f, 0.09f, 0.13f, 1.00f);
            colors[(int)ImGuiCol.TabUnfocusedActive] = new Vector4(0.13f, 0.13f, 0.18f, 1.00f);
            colors[(int)ImGuiCol.Text] = new Vector4(0.94f, 0.94f, 0.94f, 1.00f); // _textColor
            colors[(int)ImGuiCol.TextDisabled] = new Vector4(0.50f, 0.50f, 0.50f, 1.00f);
            
            // Styling
            style.WindowRounding = 8.0f;
            style.ChildRounding = 8.0f;
            style.FrameRounding = 6.0f;
            style.PopupRounding = 8.0f;
            style.ScrollbarRounding = 8.0f;
            style.GrabRounding = 6.0f;
            style.TabRounding = 6.0f;
            style.WindowBorderSize = 1.0f;
            style.ChildBorderSize = 1.0f;
            style.PopupBorderSize = 1.0f;
            style.FrameBorderSize = 1.0f;
            style.TabBorderSize = 0.0f;
            style.WindowPadding = new Vector2(12.0f, 12.0f);
            style.FramePadding = new Vector2(8.0f, 6.0f);
            style.ItemSpacing = new Vector2(12.0f, 6.0f);
            style.ItemInnerSpacing = new Vector2(6.0f, 6.0f);
            style.IndentSpacing = 24.0f;
            style.ScrollbarSize = 16.0f;
            style.GrabMinSize = 12.0f;
        }
        
        private void UpdateImGuiContent()
        {
            // Clear existing content
            _imguiPanel?.Controls.Clear();
            
            if (_imguiPanel == null) return;
            
            // Create content based on selected tab with ImGui-inspired styling
            switch (_selectedTab)
            {
                case 0: // Dashboard
                    CreateImGuiDashboard();
                    break;
                case 1: // Designer (CrosshairX Style)
                    CreateImGuiDesignerTab();
                    break;
                case 2: // Weapons
                    CreateImGuiWeapons();
                    break;
                case 3: // Crosshair
                    CreateImGuiCrosshairDesigner();
                    break;
                case 4: // Settings
                    CreateImGuiSettings();
                    break;
            }
        }
        
        private void CreateImGuiDesignerTab()
        {
            if (_imguiPanel == null) return;
            
            // Create CrosshairX-style designer interface
            CreateCrosshairXDesigner();
        }
        
        private void CreateCrosshairXDesigner()
        {
            if (_imguiPanel == null) return;
            
            // Main container with CrosshairX-style layout
            Panel mainContainer = new Panel()
            {
                Size = new Size(_imguiPanel.Width - 20, _imguiPanel.Height - 20),
                Location = new DrawingPoint(10, 10),
                BackColor = _backgroundColor,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };
            
            // Left panel for controls (CrosshairX style)
            Panel leftPanel = new Panel()
            {
                Size = new Size(350, mainContainer.Height),
                Location = new DrawingPoint(0, 0),
                BackColor = _cardColor,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom
            };
            
            // Right panel for preview (CrosshairX style)
            Panel rightPanel = new Panel()
            {
                Size = new Size(mainContainer.Width - 360, mainContainer.Height),
                Location = new DrawingPoint(360, 0),
                BackColor = Color.FromArgb(20, 20, 25),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };
            
            // Enable double buffering for smooth rendering
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, leftPanel, new object[] { true });
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, rightPanel, new object[] { true });
            
            // Create CrosshairX-style controls
            CreateCrosshairXControls(leftPanel);
            CreateCrosshairXPreview(rightPanel);
            
            mainContainer.Controls.Add(leftPanel);
            mainContainer.Controls.Add(rightPanel);
            _imguiPanel.Controls.Add(mainContainer);
        }
        
        private void CreateCrosshairXControls(Panel parent)
        {
            int yPos = 20;
            const int CONTROL_HEIGHT = 35;
            const int MARGIN = 15;
            const int LABEL_WIDTH = 120;
            const int SLIDER_WIDTH = 180;
            
            // Title
            Label titleLabel = new Label()
            {
                Text = "🎨 Crosshair Designer",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = _accentColor,
                Size = new Size(parent.Width - 40, 30),
                Location = new DrawingPoint(20, yPos),
                BackColor = Color.Transparent
            };
            parent.Controls.Add(titleLabel);
            yPos += 50;
            
            // General Settings Section
            CreateSectionHeader(parent, "General", ref yPos);
            
            // Crosshair Type (CrosshairX style dropdown)
            CreateCrosshairXDropdown(parent, "Type:", new string[] { "Default", "Small Cross", "Large Cross", "Dot", "Circle", "T-Shape" }, ref yPos);
            
            // Size slider
            CreateCrosshairXSlider(parent, "Size:", 1, 50, _crosshairSettings.Size, (value) => {
                _crosshairSettings.Size = value;
                RefreshCrosshairPreview();
            }, ref yPos);
            
            // Thickness slider
            CreateCrosshairXSlider(parent, "Thickness:", 1, 10, _crosshairSettings.Thickness, (value) => {
                _crosshairSettings.Thickness = value;
                RefreshCrosshairPreview();
            }, ref yPos);
            
            // Gap slider
            CreateCrosshairXSlider(parent, "Gap:", 0, 20, _crosshairSettings.Gap, (value) => {
                _crosshairSettings.Gap = value;
                RefreshCrosshairPreview();
            }, ref yPos);
            
            // Outline Section
            CreateSectionHeader(parent, "Outline", ref yPos);
            
            // Outline thickness
            CreateCrosshairXSlider(parent, "Outline:", 0, 5, _crosshairSettings.OutlineThickness, (value) => {
                _crosshairSettings.OutlineThickness = value;
                RefreshCrosshairPreview();
            }, ref yPos);
            
            // Color Section
            CreateSectionHeader(parent, "Colors", ref yPos);
            
            // Crosshair color picker (CrosshairX style)
            CreateCrosshairXColorPicker(parent, "Crosshair:", _crosshairSettings.CrosshairColor, (color) => {
                _crosshairSettings.CrosshairColor = color;
                RefreshCrosshairPreview();
            }, ref yPos);
            
            // Outline color picker
            CreateCrosshairXColorPicker(parent, "Outline:", _crosshairSettings.OutlineColor, (color) => {
                _crosshairSettings.OutlineColor = color;
                RefreshCrosshairPreview();
            }, ref yPos);
            
            // Visibility Section
            CreateSectionHeader(parent, "Visibility", ref yPos);
            
            // Visibility toggles (CrosshairX style)
            CreateCrosshairXToggle(parent, "Show Top", _crosshairSettings.ShowTop, (value) => {
                _crosshairSettings.ShowTop = value;
                RefreshCrosshairPreview();
            }, ref yPos);
            
            CreateCrosshairXToggle(parent, "Show Bottom", _crosshairSettings.ShowBottom, (value) => {
                _crosshairSettings.ShowBottom = value;
                RefreshCrosshairPreview();
            }, ref yPos);
            
            CreateCrosshairXToggle(parent, "Show Left", _crosshairSettings.ShowLeft, (value) => {
                _crosshairSettings.ShowLeft = value;
                RefreshCrosshairPreview();
            }, ref yPos);
            
            CreateCrosshairXToggle(parent, "Show Right", _crosshairSettings.ShowRight, (value) => {
                _crosshairSettings.ShowRight = value;
                RefreshCrosshairPreview();
            }, ref yPos);
            
            CreateCrosshairXToggle(parent, "Show Dot", _crosshairSettings.ShowDot, (value) => {
                _crosshairSettings.ShowDot = value;
                RefreshCrosshairPreview();
            }, ref yPos);
            
            // Presets Section
            yPos += 20;
            CreateSectionHeader(parent, "Presets", ref yPos);
            
            // Preset buttons (CrosshairX style)
            CreateCrosshairXPresetButtons(parent, ref yPos);
        }
        
        private void CreateSectionHeader(Panel parent, string title, ref int yPos)
        {
            Label sectionLabel = new Label()
            {
                Text = title,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = _accentColor,
                Size = new Size(parent.Width - 40, 25),
                Location = new DrawingPoint(20, yPos),
                BackColor = Color.Transparent
            };
            parent.Controls.Add(sectionLabel);
            yPos += 35;
        }
        
        private void CreateCrosshairXSlider(Panel parent, string label, int min, int max, float value, Action<float> onValueChanged, ref int yPos)
        {
            // Label
            Label lblControl = new Label()
            {
                Text = label,
                Font = new Font("Segoe UI", 10F),
                ForeColor = _textColor,
                Size = new Size(80, 25),
                Location = new DrawingPoint(20, yPos + 5),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };
            
            // Slider (TrackBar styled like CrosshairX)
            TrackBar slider = new TrackBar()
            {
                Minimum = min,
                Maximum = max,
                Value = (int)value,
                Size = new Size(150, 25),
                Location = new DrawingPoint(110, yPos),
                BackColor = _cardColor,
                TickStyle = TickStyle.None
            };
            
            // Value label
            Label valueLabel = new Label()
            {
                Text = ((int)value).ToString(),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = _accentColor,
                Size = new Size(40, 25),
                Location = new DrawingPoint(270, yPos + 5),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter
            };
            
            slider.ValueChanged += (s, e) => {
                valueLabel.Text = slider.Value.ToString();
                onValueChanged((float)slider.Value);
            };
            
            parent.Controls.Add(lblControl);
            parent.Controls.Add(slider);
            parent.Controls.Add(valueLabel);
            yPos += 40;
        }
        
        private void CreateCrosshairXDropdown(Panel parent, string label, string[] options, ref int yPos)
        {
            Label lblControl = new Label()
            {
                Text = label,
                Font = new Font("Segoe UI", 10F),
                ForeColor = _textColor,
                Size = new Size(80, 25),
                Location = new DrawingPoint(20, yPos + 5),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };
            
            ComboBox dropdown = new ComboBox()
            {
                Size = new Size(190, 25),
                Location = new DrawingPoint(110, yPos),
                BackColor = _borderColor,
                ForeColor = _textColor,
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            
            dropdown.Items.AddRange(options);
            dropdown.SelectedIndex = 0;
            
            parent.Controls.Add(lblControl);
            parent.Controls.Add(dropdown);
            yPos += 40;
        }
        
        private void CreateCrosshairXColorPicker(Panel parent, string label, Color currentColor, Action<Color> onColorChanged, ref int yPos)
        {
            Label lblControl = new Label()
            {
                Text = label,
                Font = new Font("Segoe UI", 10F),
                ForeColor = _textColor,
                Size = new Size(80, 25),
                Location = new DrawingPoint(20, yPos + 5),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };
            
            Button colorButton = new Button()
            {
                Size = new Size(190, 30),
                Location = new DrawingPoint(110, yPos),
                BackColor = currentColor,
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderColor = _accentColor, BorderSize = 2 },
                Text = $"#{currentColor.R:X2}{currentColor.G:X2}{currentColor.B:X2}",
                ForeColor = GetContrastColor(currentColor),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            
            colorButton.Click += (s, e) => {
                using (ColorDialog colorDialog = new ColorDialog())
                {
                    colorDialog.Color = currentColor;
                    colorDialog.FullOpen = true;
                    if (colorDialog.ShowDialog() == DialogResult.OK)
                    {
                        colorButton.BackColor = colorDialog.Color;
                        colorButton.Text = $"#{colorDialog.Color.R:X2}{colorDialog.Color.G:X2}{colorDialog.Color.B:X2}";
                        colorButton.ForeColor = GetContrastColor(colorDialog.Color);
                        onColorChanged(colorDialog.Color);
                    }
                }
            };
            
            parent.Controls.Add(lblControl);
            parent.Controls.Add(colorButton);
            yPos += 45;
        }
        
        private void CreateCrosshairXToggle(Panel parent, string label, bool value, Action<bool> onValueChanged, ref int yPos)
        {
            CheckBox toggle = new CheckBox()
            {
                Text = label,
                Font = new Font("Segoe UI", 10F),
                ForeColor = _textColor,
                Size = new Size(200, 25),
                Location = new DrawingPoint(20, yPos),
                BackColor = Color.Transparent,
                Checked = value,
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { CheckedBackColor = _accentColor }
            };
            
            toggle.CheckedChanged += (s, e) => onValueChanged(toggle.Checked);
            
            parent.Controls.Add(toggle);
            yPos += 35;
        }
        
        private void CreateCrosshairXPresetButtons(Panel parent, ref int yPos)
        {
            string[] presets = { "Default", "Pro", "Minimal", "Classic" };
            int buttonWidth = 70;
            int spacing = 10;
            
            for (int i = 0; i < presets.Length; i++)
            {
                Button presetBtn = new Button()
                {
                    Text = presets[i],
                    Size = new Size(buttonWidth, 30),
                    Location = new DrawingPoint(20 + (i * (buttonWidth + spacing)), yPos),
                    BackColor = _borderColor,
                    ForeColor = _textColor,
                    FlatStyle = FlatStyle.Flat,
                    FlatAppearance = { BorderColor = _accentColor, BorderSize = 1 },
                    Font = new Font("Segoe UI", 9F)
                };
                
                string presetName = presets[i];
                presetBtn.Click += (s, e) => LoadCrosshairPreset(presetName);
                
                presetBtn.MouseEnter += (s, e) => {
                    presetBtn.BackColor = _accentColor;
                    presetBtn.ForeColor = Color.Black;
                };
                
                presetBtn.MouseLeave += (s, e) => {
                    presetBtn.BackColor = _borderColor;
                    presetBtn.ForeColor = _textColor;
                };
                
                parent.Controls.Add(presetBtn);
            }
            yPos += 45;
        }
        
        private void CreateCrosshairXPreview(Panel parent)
        {
            // Preview title
            Label previewTitle = new Label()
            {
                Text = "Preview",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = _textColor,
                Size = new Size(200, 30),
                Location = new DrawingPoint(20, 20),
                BackColor = Color.Transparent
            };
            
            // Preview panel with crosshair
            Panel previewPanel = new Panel()
            {
                Size = new Size(parent.Width - 40, parent.Height - 100),
                Location = new DrawingPoint(20, 60),
                BackColor = Color.FromArgb(15, 15, 20),
                BorderStyle = BorderStyle.FixedSingle
            };
            
            // Enable double buffering for smooth crosshair rendering
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, previewPanel, new object[] { true });
            
            previewPanel.Paint += (s, e) => DrawCrosshairPreview(e.Graphics, previewPanel);
            
            // Background selector buttons
            CreatePreviewBackgroundButtons(parent, previewPanel);
            
            parent.Controls.Add(previewTitle);
            parent.Controls.Add(previewPanel);
        }
        
        private void CreatePreviewBackgroundButtons(Panel parent, Panel previewPanel)
        {
            string[] backgrounds = { "Dark", "Light", "Map" };
            Color[] bgColors = { Color.FromArgb(15, 15, 20), Color.FromArgb(200, 200, 200), Color.FromArgb(100, 120, 80) };
            
            for (int i = 0; i < backgrounds.Length; i++)
            {
                Button bgBtn = new Button()
                {
                    Text = backgrounds[i],
                    Size = new Size(60, 25),
                    Location = new DrawingPoint(20 + (i * 70), parent.Height - 35),
                    BackColor = _borderColor,
                    ForeColor = _textColor,
                    FlatStyle = FlatStyle.Flat,
                    FlatAppearance = { BorderColor = _accentColor, BorderSize = 1 },
                    Font = new Font("Segoe UI", 8F)
                };
                
                Color bgColor = bgColors[i];
                bgBtn.Click += (s, e) => {
                    previewPanel.BackColor = bgColor;
                    previewPanel.Invalidate();
                };
                
                parent.Controls.Add(bgBtn);
            }
        }
        
        private void DrawCrosshairPreview(Graphics g, Panel panel)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            
            int centerX = panel.Width / 2;
            int centerY = panel.Height / 2;
            
            int size = (int)_crosshairSettings.Size;
            int thickness = (int)_crosshairSettings.Thickness;
            int gap = (int)_crosshairSettings.Gap;
            int outline = (int)_crosshairSettings.OutlineThickness;
            
            // Draw outline first
            if (outline > 0)
            {
                using (Pen outlinePen = new Pen(_crosshairSettings.OutlineColor, thickness + (outline * 2)))
                {
                    if (_crosshairSettings.ShowTop)
                        g.DrawLine(outlinePen, centerX, centerY - gap - size, centerX, centerY - gap);
                    if (_crosshairSettings.ShowBottom)
                        g.DrawLine(outlinePen, centerX, centerY + gap, centerX, centerY + gap + size);
                    if (_crosshairSettings.ShowLeft)
                        g.DrawLine(outlinePen, centerX - gap - size, centerY, centerX - gap, centerY);
                    if (_crosshairSettings.ShowRight)
                        g.DrawLine(outlinePen, centerX + gap, centerY, centerX + gap + size, centerY);
                }
            }
            
            // Draw main crosshair
            using (Pen crosshairPen = new Pen(_crosshairSettings.CrosshairColor, thickness))
            {
                if (_crosshairSettings.ShowTop)
                    g.DrawLine(crosshairPen, centerX, centerY - gap - size, centerX, centerY - gap);
                if (_crosshairSettings.ShowBottom)
                    g.DrawLine(crosshairPen, centerX, centerY + gap, centerX, centerY + gap + size);
                if (_crosshairSettings.ShowLeft)
                    g.DrawLine(crosshairPen, centerX - gap - size, centerY, centerX - gap, centerY);
                if (_crosshairSettings.ShowRight)
                    g.DrawLine(crosshairPen, centerX + gap, centerY, centerX + gap + size, centerY);
            }
            
            // Draw center dot
            if (_crosshairSettings.ShowDot)
            {
                int dotSize = Math.Max(2, thickness);
                using (SolidBrush dotBrush = new SolidBrush(_crosshairSettings.CrosshairColor))
                {
                    g.FillEllipse(dotBrush, centerX - dotSize/2, centerY - dotSize/2, dotSize, dotSize);
                }
            }
        }
        
        private void LoadCrosshairPreset(string presetName)
        {
            switch (presetName)
            {
                case "Default":
                    _crosshairSettings.Size = 10;
                    _crosshairSettings.Thickness = 2;
                    _crosshairSettings.Gap = 3;
                    _crosshairSettings.CrosshairColor = Color.Lime;
                    break;
                case "Pro":
                    _crosshairSettings.Size = 8;
                    _crosshairSettings.Thickness = 1;
                    _crosshairSettings.Gap = 2;
                    _crosshairSettings.CrosshairColor = Color.Cyan;
                    break;
                case "Minimal":
                    _crosshairSettings.Size = 6;
                    _crosshairSettings.Thickness = 1;
                    _crosshairSettings.Gap = 1;
                    _crosshairSettings.CrosshairColor = Color.White;
                    break;
                case "Classic":
                    _crosshairSettings.Size = 12;
                    _crosshairSettings.Thickness = 3;
                    _crosshairSettings.Gap = 4;
                    _crosshairSettings.CrosshairColor = Color.Yellow;
                    break;
            }
            RefreshCrosshairPreview();
        }
        
        private void RefreshCrosshairPreview()
        {
            // Find and refresh the preview panel
            foreach (Control control in _imguiPanel?.Controls ?? new Control.ControlCollection(this))
            {
                if (control is Panel mainContainer)
                {
                    foreach (Control subControl in mainContainer.Controls)
                    {
                        if (subControl is Panel rightPanel && subControl.Location.X > 300)
                        {
                            foreach (Control previewControl in rightPanel.Controls)
                            {
                                if (previewControl is Panel previewPanel && previewPanel.BorderStyle == BorderStyle.FixedSingle)
                                {
                                    previewPanel.Invalidate();
                                    return;
                                }
                            }
                        }
                    }
                }
            }
        }
        
        private Color GetContrastColor(Color color)
        {
            double luminance = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255;
            return luminance > 0.5 ? Color.Black : Color.White;
        }
        
        private void InitializeImGuiRenderer()
        {
            try
            {
                if (_imguiContext == IntPtr.Zero)
                {
                    _imguiContext = ImGui.CreateContext();
                    ImGui.SetCurrentContext(_imguiContext);
                    
                    // Setup ImGui style for VALHUB theme
                    SetupImGuiDesignerStyle();
                    _imguiInitialized = true;
                }
            }
            catch (Exception ex)
            {
                // Fallback if ImGui initialization fails
                _imguiInitialized = false;
            }
        }
        
        private void SetupImGuiDesignerStyle()
        {
            var style = ImGui.GetStyle();
            var colors = style.Colors;
            
            // VALHUB Dark Theme Colors
            colors[(int)ImGuiCol.Text] = new Vector4(0.94f, 0.94f, 0.94f, 1.0f);
            colors[(int)ImGuiCol.TextDisabled] = new Vector4(0.5f, 0.5f, 0.5f, 1.0f);
            colors[(int)ImGuiCol.WindowBg] = new Vector4(0.06f, 0.06f, 0.09f, 1.0f);
            colors[(int)ImGuiCol.ChildBg] = new Vector4(0.11f, 0.13f, 0.16f, 1.0f);
            colors[(int)ImGuiCol.PopupBg] = new Vector4(0.08f, 0.08f, 0.12f, 1.0f);
            colors[(int)ImGuiCol.Border] = new Vector4(0.18f, 0.18f, 0.24f, 1.0f);
            colors[(int)ImGuiCol.BorderShadow] = new Vector4(0.0f, 0.0f, 0.0f, 0.0f);
            colors[(int)ImGuiCol.FrameBg] = new Vector4(0.18f, 0.18f, 0.24f, 1.0f);
            colors[(int)ImGuiCol.FrameBgHovered] = new Vector4(0.0f, 1.0f, 0.5f, 0.2f); // Neon green hover
            colors[(int)ImGuiCol.FrameBgActive] = new Vector4(0.0f, 1.0f, 0.5f, 0.3f); // Neon green active
            colors[(int)ImGuiCol.TitleBg] = new Vector4(0.09f, 0.09f, 0.13f, 1.0f);
            colors[(int)ImGuiCol.TitleBgActive] = new Vector4(0.0f, 1.0f, 0.5f, 0.8f); // Neon green title
            colors[(int)ImGuiCol.TitleBgCollapsed] = new Vector4(0.0f, 0.0f, 0.0f, 0.5f);
            colors[(int)ImGuiCol.MenuBarBg] = new Vector4(0.14f, 0.14f, 0.18f, 1.0f);
            colors[(int)ImGuiCol.ScrollbarBg] = new Vector4(0.02f, 0.02f, 0.03f, 0.5f);
            colors[(int)ImGuiCol.ScrollbarGrab] = new Vector4(0.31f, 0.31f, 0.31f, 1.0f);
            colors[(int)ImGuiCol.ScrollbarGrabHovered] = new Vector4(0.41f, 0.41f, 0.41f, 1.0f);
            colors[(int)ImGuiCol.ScrollbarGrabActive] = new Vector4(0.51f, 0.51f, 0.51f, 1.0f);
            colors[(int)ImGuiCol.CheckMark] = new Vector4(0.0f, 1.0f, 0.5f, 1.0f); // Neon green checkmark
            colors[(int)ImGuiCol.SliderGrab] = new Vector4(0.0f, 1.0f, 0.5f, 1.0f); // Neon green slider
            colors[(int)ImGuiCol.SliderGrabActive] = new Vector4(0.0f, 0.8f, 0.4f, 1.0f);
            colors[(int)ImGuiCol.Button] = new Vector4(0.18f, 0.18f, 0.24f, 1.0f);
            colors[(int)ImGuiCol.ButtonHovered] = new Vector4(0.0f, 1.0f, 0.5f, 0.4f); // Neon green button hover
            colors[(int)ImGuiCol.ButtonActive] = new Vector4(0.0f, 1.0f, 0.5f, 0.6f); // Neon green button active
            colors[(int)ImGuiCol.Header] = new Vector4(0.0f, 1.0f, 0.5f, 0.3f); // Neon green header
            colors[(int)ImGuiCol.HeaderHovered] = new Vector4(0.0f, 1.0f, 0.5f, 0.4f);
            colors[(int)ImGuiCol.HeaderActive] = new Vector4(0.0f, 1.0f, 0.5f, 0.5f);
            colors[(int)ImGuiCol.Separator] = new Vector4(0.28f, 0.28f, 0.28f, 0.29f);
            colors[(int)ImGuiCol.SeparatorHovered] = new Vector4(0.0f, 1.0f, 0.5f, 0.78f);
            colors[(int)ImGuiCol.SeparatorActive] = new Vector4(0.0f, 1.0f, 0.5f, 1.0f);
            colors[(int)ImGuiCol.ResizeGrip] = new Vector4(0.0f, 1.0f, 0.5f, 0.2f);
            colors[(int)ImGuiCol.ResizeGripHovered] = new Vector4(0.0f, 1.0f, 0.5f, 0.67f);
            colors[(int)ImGuiCol.ResizeGripActive] = new Vector4(0.0f, 1.0f, 0.5f, 0.95f);
            colors[(int)ImGuiCol.Tab] = new Vector4(0.18f, 0.18f, 0.24f, 1.0f);
            colors[(int)ImGuiCol.TabHovered] = new Vector4(0.0f, 1.0f, 0.5f, 0.8f);
            colors[(int)ImGuiCol.TabActive] = new Vector4(0.0f, 1.0f, 0.5f, 1.0f);
            colors[(int)ImGuiCol.TabUnfocused] = new Vector4(0.07f, 0.10f, 0.15f, 0.97f);
            colors[(int)ImGuiCol.TabUnfocusedActive] = new Vector4(0.14f, 0.26f, 0.42f, 1.0f);
            colors[(int)ImGuiCol.PlotLines] = new Vector4(0.61f, 0.61f, 0.61f, 1.0f);
            colors[(int)ImGuiCol.PlotLinesHovered] = new Vector4(1.0f, 0.43f, 0.35f, 1.0f);
            colors[(int)ImGuiCol.PlotHistogram] = new Vector4(0.0f, 1.0f, 0.5f, 1.0f);
            colors[(int)ImGuiCol.PlotHistogramHovered] = new Vector4(1.0f, 0.60f, 0.0f, 1.0f);
            colors[(int)ImGuiCol.TableHeaderBg] = new Vector4(0.19f, 0.19f, 0.20f, 1.0f);
            colors[(int)ImGuiCol.TableBorderStrong] = new Vector4(0.31f, 0.31f, 0.35f, 1.0f);
            colors[(int)ImGuiCol.TableBorderLight] = new Vector4(0.23f, 0.23f, 0.25f, 1.0f);
            colors[(int)ImGuiCol.TableRowBg] = new Vector4(0.0f, 0.0f, 0.0f, 0.0f);
            colors[(int)ImGuiCol.TableRowBgAlt] = new Vector4(1.0f, 1.0f, 1.0f, 0.06f);
            colors[(int)ImGuiCol.TextSelectedBg] = new Vector4(0.0f, 1.0f, 0.5f, 0.35f);
            colors[(int)ImGuiCol.DragDropTarget] = new Vector4(1.0f, 1.0f, 0.0f, 0.9f);
            colors[(int)ImGuiCol.NavHighlight] = new Vector4(0.0f, 1.0f, 0.5f, 1.0f);
            colors[(int)ImGuiCol.NavWindowingHighlight] = new Vector4(1.0f, 1.0f, 1.0f, 0.7f);
            colors[(int)ImGuiCol.NavWindowingDimBg] = new Vector4(0.8f, 0.8f, 0.8f, 0.2f);
            colors[(int)ImGuiCol.ModalWindowDimBg] = new Vector4(0.8f, 0.8f, 0.8f, 0.35f);
            
            // Style settings
            style.WindowPadding = new Vector2(15, 15);
            style.WindowRounding = 8.0f;
            style.FramePadding = new Vector2(8, 6);
            style.FrameRounding = 4.0f;
            style.ItemSpacing = new Vector2(12, 8);
            style.ItemInnerSpacing = new Vector2(8, 6);
            style.IndentSpacing = 25.0f;
            style.ScrollbarSize = 15.0f;
            style.ScrollbarRounding = 9.0f;
            style.GrabMinSize = 12.0f;
            style.GrabRounding = 3.0f;
            style.TabRounding = 4.0f;
            style.ChildRounding = 4.0f;
            style.PopupRounding = 4.0f;
            // style.BorderSize = 1.0f; // Property not available in this ImGui version
            style.TabBorderSize = 1.0f;
        }
        
        private void RenderImGuiDesigner(object? sender, PaintEventArgs e)
        {
            if (!_imguiInitialized || _imguiContext == IntPtr.Zero) return;
            
            try
            {
                Panel? panel = sender as Panel;
                if (panel == null) return;
                
                ImGui.SetCurrentContext(_imguiContext);
                
                // Begin new ImGui frame
                ImGui.NewFrame();
                
                // Create main designer window
                ImGui.SetNextWindowPos(new Vector2(0, 0));
                ImGui.SetNextWindowSize(new Vector2(panel.Width, panel.Height));
                
                if (ImGui.Begin("🎨 Advanced Crosshair Designer", ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoTitleBar))
                {
                    RenderCrosshairDesignerContent();
                }
                ImGui.End();
                
                // Render ImGui
                ImGui.Render();
                
                // Note: In a real implementation, you would need to render ImGui draw data to the graphics context
                // For now, we'll draw a placeholder indicating ImGui would render here
                DrawImGuiPlaceholder(e.Graphics, panel);
            }
            catch (Exception ex)
            {
                // Fallback rendering if ImGui fails
                if (sender is Panel fallbackPanel)
                    DrawImGuiPlaceholder(e.Graphics, fallbackPanel);
            }
        }
        
        private void RenderCrosshairDesignerContent()
        {
            // Simplified crosshair designer placeholder
            Label placeholderLabel = new Label()
            {
                Text = "Basic Crosshair Designer\n\nThis tab provides basic crosshair settings.\nUse the Designer tab for advanced customization.",
                ForeColor = Color.FromArgb(200, 200, 200),
                Font = new Font("Segoe UI", 12F),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
            
            if (_imguiPanel != null)
            {
                _imguiPanel.Controls.Clear();
                _imguiPanel.Controls.Add(placeholderLabel);
            }
            
            // Preview area (placeholder)
            ImGui.BeginChild("PreviewArea", new Vector2(0, 300), true);
            ImGui.Text("Crosshair Preview");
            ImGui.Text("(Real-time preview would render here)");
            ImGui.EndChild();
            
            // Removed ImGui code that used _designerState
        }
        
        private void DrawImGuiPlaceholder(Graphics g, Panel panel)
        {
            // Draw a placeholder showing that ImGui would render here
            g.SmoothingMode = SmoothingMode.AntiAlias;
            
            // Background
            using (SolidBrush bgBrush = new SolidBrush(_backgroundColor))
            {
                g.FillRectangle(bgBrush, 0, 0, panel.Width, panel.Height);
            }
            
            // Title
            using (SolidBrush titleBrush = new SolidBrush(_accentColor))
            using (Font titleFont = new Font("Segoe UI", 24F, FontStyle.Bold))
            {
                string title = "🎨 Advanced Crosshair Designer";
                SizeF titleSize = g.MeasureString(title, titleFont);
                g.DrawString(title, titleFont, titleBrush, 
                    (panel.Width - titleSize.Width) / 2, 30);
            }
            
            // Subtitle
            using (SolidBrush subtitleBrush = new SolidBrush(_textColor))
            using (Font subtitleFont = new Font("Segoe UI", 14F))
            {
                string subtitle = "Powered by Dear ImGui - Professional Crosshair Creation Tool";
                SizeF subtitleSize = g.MeasureString(subtitle, subtitleFont);
                g.DrawString(subtitle, subtitleFont, subtitleBrush, 
                    (panel.Width - subtitleSize.Width) / 2, 80);
            }
            
            // Feature list
            using (SolidBrush textBrush = new SolidBrush(_textColor))
            using (Font textFont = new Font("Segoe UI", 12F))
            {
                string[] features = {
                    "• Real-time crosshair preview with advanced rendering",
                    "• Comprehensive customization options (Size, Color, Effects)",
                    "• Animation system with pulse and recoil effects",
                    "• Dynamic crosshair with movement-based scaling",
                    "• Hitmarker system with customizable appearance",
                    "• Preset management for quick crosshair switching",
                    "• Export functionality (Image & Config files)",
                    "• Professional ImGui interface with VALHUB theming"
                };
                
                int yPos = 140;
                foreach (string feature in features)
                {
                    g.DrawString(feature, textFont, textBrush, 50, yPos);
                    yPos += 35;
                }
            }
            
            // Status
            using (SolidBrush statusBrush = new SolidBrush(Color.FromArgb(255, 200, 100)))
            using (Font statusFont = new Font("Segoe UI", 11F, FontStyle.Italic))
            {
                string status = _imguiInitialized ? "ImGui Initialized ✓" : "ImGui Initializing...";
                g.DrawString(status, statusFont, statusBrush, 50, panel.Height - 40);
            }
        }
        
        private void LoadPreset(int presetIndex)
        {
            // Placeholder for preset loading
        }
        
        private void SaveCurrentAsPreset()
        {
            // Save current settings as a custom preset
            // Implementation would save to file or registry
        }
        
        private void ExportCrosshair()
        {
            // Export crosshair as image or config file
            // Implementation would handle file saving
        }
        
        // Removed ResetToDefault method
        
        private void CreateImGuiCrosshairDesigner()
        {
            if (_imguiPanel == null) return;
            
            Panel mainContainer = new Panel();
            mainContainer.Size = new Size(_imguiPanel.Width - 40, _imguiPanel.Height - 20);
            mainContainer.Location = new DrawingPoint(20, 10);
            mainContainer.BackColor = _backgroundColor;
            mainContainer.Padding = new Padding(12);
            mainContainer.AutoScroll = false;
            mainContainer.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            
            // Enable double buffering
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, mainContainer, new object[] { true });
            
            // Title
            Label titleLabel = new Label();
            titleLabel.Text = "🎯 Crosshair Designer";
            titleLabel.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titleLabel.ForeColor = _accentColor;
            titleLabel.Location = new DrawingPoint(12, 12);
            titleLabel.AutoSize = true;
            
            // Separator line
            Panel separator = new Panel();
            separator.Size = new Size(mainContainer.Width - 24, 1);
            separator.Location = new DrawingPoint(12, 45);
            separator.BackColor = Color.FromArgb(60, _accentColor);
            separator.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            // Left panel - Controls
            Panel controlsPanel = CreateImGuiChildPanel("⚙️ Crosshair Settings", 12, 60, 350, 420);
            controlsPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;
            CreateCrosshairControls(controlsPanel);
            
            // Right panel - Preview
            Panel previewPanel = CreateImGuiChildPanel("👁️ Live Preview", 375, 60, 350, 420);
            previewPanel.Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;
            CreateCrosshairPreview(previewPanel);
            
            mainContainer.Controls.AddRange(new Control[] { 
                titleLabel, separator, controlsPanel, previewPanel 
            });
            
            _imguiPanel.Controls.Add(mainContainer);
        }
        
        private void CreateCrosshairControls(Panel parent)
        {
            int yPos = 35;
            int spacing = 45;
            
            // Size slider
            CreateSliderControl(parent, "Size", _crosshairSettings.Size, 1.0f, 20.0f, 12, yPos, (v) => _crosshairSettings.Size = v);
            yPos += spacing;
            
            // Thickness slider
            CreateSliderControl(parent, "Thickness", _crosshairSettings.Thickness, 1.0f, 10.0f, 12, yPos, (v) => _crosshairSettings.Thickness = v);
            yPos += spacing;
            
            // Gap slider
            CreateSliderControl(parent, "Gap", _crosshairSettings.Gap, 0.0f, 20.0f, 12, yPos, (v) => _crosshairSettings.Gap = v);
            yPos += spacing;
            
            // Outline thickness
            CreateSliderControl(parent, "Outline", _crosshairSettings.OutlineThickness, 0.0f, 5.0f, 12, yPos, (v) => _crosshairSettings.OutlineThickness = v);
            yPos += spacing;
            
            // Alpha slider
            CreateSliderControl(parent, "Opacity", _crosshairSettings.Alpha, 0.1f, 1.0f, 12, yPos, (v) => _crosshairSettings.Alpha = v);
            yPos += spacing;
            
            // Color picker button
            Button colorButton = new Button();
            colorButton.Text = "🎨 Crosshair Color";
            colorButton.Size = new Size(150, 30);
            colorButton.Location = new DrawingPoint(12, yPos);
            colorButton.BackColor = _crosshairSettings.CrosshairColor;
            colorButton.ForeColor = Color.White;
            colorButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            colorButton.FlatStyle = FlatStyle.Flat;
            colorButton.FlatAppearance.BorderSize = 0;
            colorButton.Click += (s, e) => ShowColorPicker();
            parent.Controls.Add(colorButton);
            
            yPos += spacing;
            
            // Checkboxes for visibility
            CreateCheckbox(parent, "Show Outline", _crosshairSettings.ShowOutline, 12, yPos, (v) => _crosshairSettings.ShowOutline = v);
            yPos += 25;
            CreateCheckbox(parent, "Show Dot", _crosshairSettings.ShowDot, 12, yPos, (v) => _crosshairSettings.ShowDot = v);
            yPos += 25;
            CreateCheckbox(parent, "Show Top", _crosshairSettings.ShowTop, 12, yPos, (v) => _crosshairSettings.ShowTop = v);
            yPos += 25;
            CreateCheckbox(parent, "Show Bottom", _crosshairSettings.ShowBottom, 12, yPos, (v) => _crosshairSettings.ShowBottom = v);
            yPos += 25;
            CreateCheckbox(parent, "Show Left", _crosshairSettings.ShowLeft, 12, yPos, (v) => _crosshairSettings.ShowLeft = v);
            yPos += 25;
            CreateCheckbox(parent, "Show Right", _crosshairSettings.ShowRight, 12, yPos, (v) => _crosshairSettings.ShowRight = v);
        }
        
        private void CreateSliderControl(Panel parent, string label, float value, float min, float max, int x, int y, Action<float> onValueChanged)
        {
            Label nameLabel = new Label();
            nameLabel.Text = label;
            nameLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            nameLabel.ForeColor = _textColor;
            nameLabel.Location = new DrawingPoint(x, y);
            nameLabel.Size = new Size(80, 20);
            
            TrackBar slider = new TrackBar();
            slider.Minimum = (int)(min * 10);
            slider.Maximum = (int)(max * 10);
            slider.Value = (int)(value * 10);
            slider.Size = new Size(180, 25);
            slider.Location = new DrawingPoint(x + 90, y - 5);
            slider.TickStyle = TickStyle.None;
            
            Label valueLabel = new Label();
            valueLabel.Text = value.ToString("F1");
            valueLabel.Font = new Font("Segoe UI", 9F);
            valueLabel.ForeColor = _accentColor;
            valueLabel.Location = new DrawingPoint(x + 280, y);
            valueLabel.Size = new Size(40, 20);
            
            slider.ValueChanged += (s, e) => {
                float newValue = slider.Value / 10.0f;
                valueLabel.Text = newValue.ToString("F1");
                onValueChanged(newValue);
                RefreshCrosshairPreview();
            };
            
            parent.Controls.AddRange(new Control[] { nameLabel, slider, valueLabel });
        }
        
        private void CreateCheckbox(Panel parent, string label, bool value, int x, int y, Action<bool> onChanged)
        {
            CheckBox checkbox = new CheckBox();
            checkbox.Text = label;
            checkbox.Checked = value;
            checkbox.Font = new Font("Segoe UI", 9F);
            checkbox.ForeColor = _textColor;
            checkbox.Location = new DrawingPoint(x, y);
            checkbox.Size = new Size(120, 20);
            checkbox.CheckedChanged += (s, e) => {
                onChanged(checkbox.Checked);
                RefreshCrosshairPreview();
            };
            parent.Controls.Add(checkbox);
        }
        
        private void CreateCrosshairPreview(Panel parent)
        {
            Panel previewArea = new Panel();
            previewArea.Size = new Size(300, 300);
            previewArea.Location = new DrawingPoint(25, 50);
            previewArea.BackColor = Color.FromArgb(20, 25, 30);
            previewArea.Paint += DrawCrosshairPreview;
            previewArea.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            
            // Background options
            Label bgLabel = new Label();
            bgLabel.Text = "Background:";
            bgLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            bgLabel.ForeColor = _textColor;
            bgLabel.Location = new DrawingPoint(25, 360);
            bgLabel.AutoSize = true;
            
            Button darkBg = new Button();
            darkBg.Text = "Dark";
            darkBg.Size = new Size(60, 25);
            darkBg.Location = new DrawingPoint(25, 380);
            darkBg.BackColor = Color.FromArgb(40, 40, 50);
            darkBg.ForeColor = _textColor;
            darkBg.FlatStyle = FlatStyle.Flat;
            darkBg.Click += (s, e) => {
                previewArea.BackColor = Color.FromArgb(20, 25, 30);
                previewArea.Invalidate();
            };
            
            Button lightBg = new Button();
            lightBg.Text = "Light";
            lightBg.Size = new Size(60, 25);
            lightBg.Location = new DrawingPoint(95, 380);
            lightBg.BackColor = Color.FromArgb(40, 40, 50);
            lightBg.ForeColor = _textColor;
            lightBg.FlatStyle = FlatStyle.Flat;
            lightBg.Click += (s, e) => {
                previewArea.BackColor = Color.FromArgb(200, 200, 200);
                previewArea.Invalidate();
            };
            
            Button mapBg = new Button();
            mapBg.Text = "Map";
            mapBg.Size = new Size(60, 25);
            mapBg.Location = new DrawingPoint(165, 380);
            mapBg.BackColor = Color.FromArgb(40, 40, 50);
            mapBg.ForeColor = _textColor;
            mapBg.FlatStyle = FlatStyle.Flat;
            mapBg.Click += (s, e) => {
                previewArea.BackColor = Color.FromArgb(100, 120, 90);
                previewArea.Invalidate();
            };
            
            parent.Controls.AddRange(new Control[] { previewArea, bgLabel, darkBg, lightBg, mapBg });
        }
        
        private void DrawCrosshairPreview(object? sender, PaintEventArgs e)
        {
            Panel? panel = sender as Panel;
            if (panel == null) return;
            
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            
            int centerX = panel.Width / 2;
            int centerY = panel.Height / 2;
            
            float size = _crosshairSettings.Size * 3; // Scale for preview
            float thickness = _crosshairSettings.Thickness * 2;
            float gap = _crosshairSettings.Gap * 3;
            float outlineThickness = _crosshairSettings.OutlineThickness * 2;
            
            Color crosshairColor = Color.FromArgb(
                (int)(_crosshairSettings.Alpha * 255),
                _crosshairSettings.CrosshairColor);
            Color outlineColor = Color.FromArgb(
                (int)(_crosshairSettings.Alpha * 255),
                _crosshairSettings.OutlineColor);
            
            using (Pen outlinePen = new Pen(outlineColor, thickness + outlineThickness * 2))
            using (Pen crosshairPen = new Pen(crosshairColor, thickness))
            {
                // Draw outline first if enabled
                if (_crosshairSettings.ShowOutline && outlineThickness > 0)
                {
                    if (_crosshairSettings.ShowTop)
                        g.DrawLine(outlinePen, centerX, centerY - gap - size, centerX, centerY - gap);
                    if (_crosshairSettings.ShowBottom)
                        g.DrawLine(outlinePen, centerX, centerY + gap, centerX, centerY + gap + size);
                    if (_crosshairSettings.ShowLeft)
                        g.DrawLine(outlinePen, centerX - gap - size, centerY, centerX - gap, centerY);
                    if (_crosshairSettings.ShowRight)
                        g.DrawLine(outlinePen, centerX + gap, centerY, centerX + gap + size, centerY);
                }
                
                // Draw main crosshair
                if (_crosshairSettings.ShowTop)
                    g.DrawLine(crosshairPen, centerX, centerY - gap - size, centerX, centerY - gap);
                if (_crosshairSettings.ShowBottom)
                    g.DrawLine(crosshairPen, centerX, centerY + gap, centerX, centerY + gap + size);
                if (_crosshairSettings.ShowLeft)
                    g.DrawLine(crosshairPen, centerX - gap - size, centerY, centerX - gap, centerY);
                if (_crosshairSettings.ShowRight)
                    g.DrawLine(crosshairPen, centerX + gap, centerY, centerX + gap + size, centerY);
                
                // Draw center dot if enabled
                if (_crosshairSettings.ShowDot)
                {
                    float dotSize = _crosshairSettings.DotSize * 2;
                    using (SolidBrush dotBrush = new SolidBrush(crosshairColor))
                    {
                        g.FillEllipse(dotBrush, centerX - dotSize/2, centerY - dotSize/2, dotSize, dotSize);
                    }
                }
            }
        }
        
        private void RefreshCrosshairPreviewOld()
        {
            // Find and refresh the preview panel
            if (_imguiPanel?.Controls != null)
            foreach (Control control in _imguiPanel.Controls)
            {
                if (control is Panel mainContainer)
                {
                    foreach (Control child in mainContainer.Controls)
                    {
                        if (child is Panel panel && panel.Controls.Count > 0)
                        {
                            foreach (Control grandChild in panel.Controls)
                            {
                                if (grandChild.GetType() == typeof(Panel) && grandChild.Size.Width == 300)
                                {
                                    grandChild.Invalidate();
                                    return;
                                }
                            }
                        }
                    }
                }
            }
        }
        
        private void ShowColorPicker()
        {
            using (ColorDialog colorDialog = new ColorDialog())
            {
                colorDialog.Color = _crosshairSettings.CrosshairColor;
                colorDialog.FullOpen = true;
                
                if (colorDialog.ShowDialog() == DialogResult.OK)
                {
                    _crosshairSettings.CrosshairColor = colorDialog.Color;
                    RefreshCrosshairPreview();
                    
                    // Update color button
                    if (_imguiPanel?.Controls != null)
                    foreach (Control control in _imguiPanel.Controls)
                    {
                        if (control is Panel mainContainer)
                        {
                            foreach (Control child in mainContainer.Controls)
                            {
                                if (child is Panel panel)
                                {
                                    foreach (Control grandChild in panel.Controls)
                                    {
                                        if (grandChild is Button btn && btn.Text.Contains("Color"))
                                        {
                                            btn.BackColor = _crosshairSettings.CrosshairColor;
                                            return;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        

        private async void ConnectButton_Click(object sender, EventArgs e)
        {
            // Simplified connection - use StatsLoginForm directly
            using (var loginForm = new StatsLoginForm())
            {
                if (loginForm.ShowDialog() == DialogResult.OK)
                {
                    // Get username from form (assuming it has a way to get the username)
                    string username = "TestUser#0000"; // Placeholder
                    
                    // Parse username to extract gameName and tagLine
                    string gameName, tagLine;
                    if (username.Contains("#"))
                    {
                        string[] parts = username.Split('#');
                        gameName = parts[0].Trim();
                        tagLine = parts.Length > 1 ? parts[1].Trim() : "0000";
                    }
                    else
                    {
                        gameName = username.Trim();
                        tagLine = "0000"; // Default tag if none provided
                    }
                    
                    try
                    {
                        // Fetch real stats from Tracker.gg
                        _currentPlayerProfile = await TrackerGGService.GetPlayerProfileAsync(gameName, tagLine);
                        
                        if (_currentPlayerProfile != null)
                        {
                            _currentPlayerProfile.PlayerName = username; // Keep original input format
                        }
                    }
                    catch (Exception ex)
                    {
                        // If API fails, create a profile with error message
                        _currentPlayerProfile = new PlayerProfile
                        {
                            PlayerName = username,
                            CurrentRank = "API Error",
                            PeakRank = "Unable to fetch stats",
                            Level = 0,
                            RankRating = 0,
                            Stats = new Dictionary<string, object>
                            {
                                ["KillDeathRatio"] = "N/A",
                                ["WinRate"] = "N/A",
                                ["Kills"] = "N/A",
                                ["Deaths"] = "N/A",
                                ["Assists"] = "N/A",
                                ["HeadshotPercentage"] = "N/A",
                                ["AverageCombatScore"] = "N/A",
                                ["MatchesPlayed"] = "N/A",
                                ["Wins"] = "N/A"
                            }
                        };
                    }
                    
                    // Refresh the dashboard display
                    CreateImGuiDashboard();
                    
                    PlayClickSound();
                }
            }
        }

        private async void RefreshStats_Click(object sender, EventArgs e)
        {
            if (_currentPlayerProfile == null) return;
            
            string username = _currentPlayerProfile.PlayerName;
            
            // Parse username to extract gameName and tagLine
            string gameName, tagLine;
            if (username.Contains("#"))
            {
                string[] parts = username.Split('#');
                gameName = parts[0].Trim();
                tagLine = parts.Length > 1 ? parts[1].Trim() : "0000";
            }
            else
            {
                gameName = username.Trim();
                tagLine = "0000";
            }
            
            try
            {
                // Fetch updated stats from Tracker.gg
                var updatedProfile = await TrackerGGService.GetPlayerProfileAsync(gameName, tagLine);
                
                if (updatedProfile != null)
                {
                    updatedProfile.PlayerName = username; // Keep original input format
                    _currentPlayerProfile = updatedProfile;
                    
                    // Refresh the dashboard display
                    CreateImGuiDashboard();
                    
                    PlayClickSound();
                }
            }
            catch (Exception ex)
            {
                // Keep existing profile but show error in stats
                _currentPlayerProfile.CurrentRank = "Refresh Failed";
                _currentPlayerProfile.PeakRank = "Unable to update stats";
                CreateImGuiDashboard();
            }
        }

        private void DrawPlayerHeader(Graphics g, Size size)
        {
            using (LinearGradientBrush brush = new LinearGradientBrush(
                new Rectangle(0, 0, size.Width, size.Height),
                _cardColor,
                Color.FromArgb(40, 40, 55),
                45f))
            {
                g.FillRectangle(brush, 0, 0, size.Width, size.Height);
            }

            using (Pen pen = new Pen(_accentColor, 2))
            {
                g.DrawRectangle(pen, 0, 0, size.Width - 1, size.Height - 1);
            }
        }

        private void DrawRankPanel(Graphics g, Size size)
        {
            using (LinearGradientBrush brush = new LinearGradientBrush(
                new Rectangle(0, 0, size.Width, size.Height),
                _cardColor,
                Color.FromArgb(35, 35, 50),
                90f))
            {
                g.FillRectangle(brush, 0, 0, size.Width, size.Height);
            }

            using (Pen pen = new Pen(_secondaryAccent, 1))
            {
                g.DrawRectangle(pen, 0, 0, size.Width - 1, size.Height - 1);
            }
        }

        private void DrawStatCard(Graphics g, Size size)
        {
            using (SolidBrush brush = new SolidBrush(_cardColor))
            {
                g.FillRectangle(brush, 0, 0, size.Width, size.Height);
            }

            using (Pen pen = new Pen(_borderColor, 1))
            {
                g.DrawRectangle(pen, 0, 0, size.Width - 1, size.Height - 1);
            }
        }

        private void CreateFallbackContent()
        {
            // Fallback to original Windows Forms content if ImGui fails
            ShowContent(_selectedTab);
        }
        
        private void CreateImGuiDashboard()
        {
            if (_imguiPanel == null) return;
            
            // Create ImGui-style dashboard with Windows Forms controls
            Panel mainContainer = new Panel();
            mainContainer.Size = new Size(_imguiPanel.Width - 40, _imguiPanel.Height - 20);
            mainContainer.Location = new DrawingPoint(20, 10);
            mainContainer.BackColor = _backgroundColor;
            mainContainer.Padding = new Padding(12);
            mainContainer.AutoScroll = true;
            mainContainer.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            
            // Enable double buffering
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, mainContainer, new object[] { true });
            
            // Add animated background and particles to dashboard
            mainContainer.Paint += (s, e) => DrawAnimatedBackground(e.Graphics, mainContainer);
            CreateFloatingParticles(mainContainer);
            
            // Title with ImGui styling
            Label titleLabel = new Label();
            titleLabel.Text = "🏠 VALHUB Dashboard";
            titleLabel.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titleLabel.ForeColor = _accentColor;
            titleLabel.Location = new DrawingPoint(12, 12);
            titleLabel.AutoSize = true;
            
            // Separator line
            Panel separator = new Panel();
            separator.Size = new Size(mainContainer.Width - 24, 1);
            separator.Location = new DrawingPoint(12, 45);
            separator.BackColor = Color.FromArgb(60, _accentColor);
            separator.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            // Hero section with perfect alignment
            Panel heroPanel = CreateImGuiChildPanel("🏠 Welcome to VALHUB", 12, 60, 750, 80);
            heroPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            Label welcomeLabel = new Label();
            welcomeLabel.Text = "Welcome back, Agent!";
            welcomeLabel.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            welcomeLabel.ForeColor = _accentColor;
            welcomeLabel.Location = new DrawingPoint(12, 25);
            welcomeLabel.AutoSize = true;
            
            Label subtitleLabel = new Label();
            subtitleLabel.Text = "Your ultimate Valorant companion with precision interface";
            subtitleLabel.Font = new Font("Segoe UI", 9F);
            subtitleLabel.ForeColor = _textColor;
            subtitleLabel.Location = new DrawingPoint(12, 45);
            subtitleLabel.AutoSize = true;
            
            Label statusLabel = new Label();
            statusLabel.Text = "🟢 ONLINE & READY";
            statusLabel.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            statusLabel.ForeColor = Color.FromArgb(67, 181, 129);
            statusLabel.Location = new DrawingPoint(12, 60);
            statusLabel.AutoSize = true;
            
            heroPanel.Controls.AddRange(new Control[] { welcomeLabel, subtitleLabel, statusLabel });
            
            // Stats section with perfect spacing
            Panel statsPanel = CreateImGuiChildPanel("📊 Performance Analytics", 12, 155, 750, 90);
            statsPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            CreateImGuiStatsCards(statsPanel);
            
            // Quick Actions section with consistent spacing
            Panel actionsPanel = CreateImGuiChildPanel("⚡ Quick Actions", 12, 260, 750, 70);
            actionsPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            CreateImGuiActionButtons(actionsPanel);
            
            // Bottom row with perfect mathematical spacing - exact alignment
            int bottomY = 345;
            int panelWidth = 240;
            int gap = 15; // Perfect mathematical spacing: (750 - 240*3) / 2 = 15
            
            Panel discordPanel = CreateImGuiChildPanel("🎮 Discord Server", 12, bottomY, panelWidth, 100);
            discordPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            CreateImGuiDiscordWidget(discordPanel);
            
            Panel activityPanel = CreateImGuiChildPanel("📈 Recent Activity", 12 + panelWidth + gap, bottomY, panelWidth, 100);
            activityPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            CreateImGuiActivityList(activityPanel);
            
            Panel newsPanel = CreateImGuiChildPanel("📰 Latest Updates", 12 + (panelWidth + gap) * 2, bottomY, panelWidth, 100);
            newsPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            CreateImGuiNewsList(newsPanel);
            
            mainContainer.Controls.AddRange(new Control[] { 
                titleLabel, separator, heroPanel, statsPanel, actionsPanel, discordPanel, activityPanel, newsPanel 
            });
            
            _imguiPanel.Controls.Add(mainContainer);
        }
        
        private void CreateImGuiWeapons()
        {
            if (_imguiPanel == null) return;
            
            Panel mainContainer = new Panel();
            mainContainer.Size = new Size(_imguiPanel.Width - 40, _imguiPanel.Height - 20);
            mainContainer.Location = new DrawingPoint(20, 10);
            mainContainer.BackColor = _backgroundColor;
            mainContainer.Padding = new Padding(12);
            mainContainer.AutoScroll = true;
            mainContainer.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, mainContainer, new object[] { true });
            
            Label titleLabel = new Label();
            titleLabel.Text = "🔫 WEAPON ARSENAL";
            titleLabel.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titleLabel.ForeColor = _accentColor;
            titleLabel.Location = new DrawingPoint(12, 12);
            titleLabel.AutoSize = true;
            
            Panel separator = new Panel();
            separator.Size = new Size(850, 1);
            separator.Location = new DrawingPoint(12, 45);
            separator.BackColor = Color.FromArgb(60, _accentColor);
            
            // Create Valorant-style buy menu layout
            CreateValorantBuyMenu(mainContainer);
            
            mainContainer.Controls.AddRange(new Control[] { titleLabel, separator });
            _imguiPanel.Controls.Add(mainContainer);
        }
        
        private void CreateImGuiSettings()
        {
            if (_imguiPanel == null) return;
            
            Panel mainContainer = new Panel();
            mainContainer.Size = new Size(_imguiPanel.Width - 40, _imguiPanel.Height - 20);
            mainContainer.Location = new DrawingPoint(20, 10);
            mainContainer.BackColor = _backgroundColor;
            mainContainer.Padding = new Padding(12);
            mainContainer.AutoScroll = true;
            mainContainer.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, mainContainer, new object[] { true });
            
            // Add animated background and particles to settings
            mainContainer.Paint += (s, e) => DrawAnimatedBackground(e.Graphics, mainContainer);
            CreateFloatingParticles(mainContainer);
            
            Label titleLabel = new Label();
            titleLabel.Text = "⚙ Settings";
            titleLabel.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titleLabel.ForeColor = _accentColor;
            titleLabel.Location = new DrawingPoint(12, 12);
            titleLabel.AutoSize = true;
            
            Panel separator = new Panel();
            separator.Size = new Size(mainContainer.Width - 24, 1);
            separator.Location = new DrawingPoint(12, 45);
            separator.BackColor = Color.FromArgb(60, _accentColor);
            separator.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            // Settings panels
            Panel generalPanel = CreateImGuiChildPanel("General", 12, 60, 750, 150);
            CreateImGuiGeneralSettings(generalPanel);
            
            Panel crosshairPanel = CreateImGuiChildPanel("Crosshair", 12, 225, 750, 150);
            CreateImGuiCrosshairSettings(crosshairPanel);
            
            mainContainer.Controls.AddRange(new Control[] { titleLabel, separator, generalPanel, crosshairPanel });
            _imguiPanel.Controls.Add(mainContainer);
        }
        
        private void CreateImGuiAbout()
        {
            if (_imguiPanel == null) return;
            
            Panel mainContainer = new Panel();
            mainContainer.Size = new Size(_imguiPanel.Width - 40, _imguiPanel.Height - 20);
            mainContainer.Location = new DrawingPoint(20, 10);
            mainContainer.BackColor = _backgroundColor;
            mainContainer.Padding = new Padding(12);
            mainContainer.AutoScroll = true;
            mainContainer.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, mainContainer, new object[] { true });
            
            // Add animated background and particles to about
            mainContainer.Paint += (s, e) => DrawAnimatedBackground(e.Graphics, mainContainer);
            CreateFloatingParticles(mainContainer);
            
            Label titleLabel = new Label();
            titleLabel.Text = "❓ Help & Support";
            titleLabel.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titleLabel.ForeColor = _accentColor;
            titleLabel.Location = new DrawingPoint(12, 12);
            titleLabel.AutoSize = true;
            
            Panel separator = new Panel();
            separator.Size = new Size(mainContainer.Width - 24, 1);
            separator.Location = new DrawingPoint(12, 45);
            separator.BackColor = Color.FromArgb(60, _accentColor);
            separator.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            // About content
            Panel aboutPanel = CreateImGuiChildPanel("About VALHUB", 12, 60, 750, 200);
            CreateImGuiAboutContent(aboutPanel);
            
            Panel supportPanel = CreateImGuiChildPanel("Support", 12, 275, 750, 150);
            // Add support content inline
            Label supportLabel = new Label();
            supportLabel.Text = "Need help? Contact support for assistance.";
            supportLabel.Font = new Font("Segoe UI", 11F);
            supportLabel.ForeColor = _textColor;
            supportLabel.Location = new DrawingPoint(12, 35);
            supportLabel.AutoSize = true;
            
            Button contactBtn = new Button();
            contactBtn.Text = "Contact Support";
            contactBtn.Size = new Size(120, 35);
            contactBtn.Location = new DrawingPoint(12, 70);
            contactBtn.BackColor = Color.FromArgb(50, 50, 70);
            contactBtn.ForeColor = _textColor;
            contactBtn.FlatStyle = FlatStyle.Flat;
            contactBtn.FlatAppearance.BorderColor = _accentColor;
            contactBtn.Font = new Font("Segoe UI", 9F);
            contactBtn.Click += (s, e) => PlayClickSound();
            
            supportPanel.Controls.AddRange(new Control[] { supportLabel, contactBtn });
            
            mainContainer.Controls.AddRange(new Control[] { titleLabel, separator, aboutPanel, supportPanel });
            _imguiPanel.Controls.Add(mainContainer);
        }
        
        private Panel CreateImGuiChildPanel(string title, int x, int y, int width, int height)
        {
            Panel childPanel = new Panel();
            childPanel.Location = new DrawingPoint(x, y);
            childPanel.Size = new Size(width, height);
            childPanel.BackColor = Color.FromArgb(32, 34, 37);
            childPanel.Paint += (s, e) => DrawEnhancedImGuiPanel(e.Graphics, childPanel);
            childPanel.Padding = new Padding(12);
            
            // Enable double buffering
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, childPanel, new object[] { true });
            
            // Add title label with perfect positioning
            Label titleLabel = new Label();
            titleLabel.Text = title;
            titleLabel.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            titleLabel.ForeColor = _accentColor;
            titleLabel.Location = new DrawingPoint(12, 8);
            titleLabel.AutoSize = true;
            titleLabel.BackColor = Color.Transparent;
            
            childPanel.Controls.Add(titleLabel);
            
            return childPanel;
        }
        
        private void CreateImGuiStatsCards(Panel parent)
        {
            if (_currentPlayerProfile == null)
            {
                // Show connect button when no profile is linked
                CreateDashboardConnectPrompt(parent);
            }
            else
            {
                // Show actual player stats
                CreateDashboardPlayerStats(parent);
            }
        }

        private void CreateDashboardConnectPrompt(Panel parent)
        {
            // Connect button
            Button connectButton = new Button
            {
                Text = "🔗 Connect Tracker.gg",
                Size = new Size(180, 40),
                Location = new DrawingPoint(12, 35),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                BackColor = _accentColor,
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            connectButton.FlatAppearance.BorderSize = 0;
            connectButton.Click += ConnectButton_Click;

            // Info label
            Label infoLabel = new Label
            {
                Text = "Connect your Riot account to view live Valorant statistics",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(180, 180, 180),
                Size = new Size(400, 20),
                Location = new DrawingPoint(210, 45),
                TextAlign = ContentAlignment.MiddleLeft
            };

            parent.Controls.AddRange(new Control[] { connectButton, infoLabel });
        }

        private void CreateDashboardPlayerStats(Panel parent)
        {
            if (_currentPlayerProfile?.Stats == null) return;

            // Player name and refresh button - ensure username is visible
            Label playerLabel = new Label
            {
                Text = $"📊 Player: {_currentPlayerProfile.PlayerName}",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = _accentColor,
                Size = new Size(500, 35),
                Location = new DrawingPoint(12, 5),
                AutoSize = false,
                BackColor = Color.FromArgb(20, 20, 30),
                BorderStyle = BorderStyle.FixedSingle,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(5)
            };

            Button refreshButton = new Button
            {
                Text = "🔄",
                Size = new Size(25, 25),
                Location = new DrawingPoint(220, 12),
                Font = new Font("Segoe UI", 8),
                BackColor = Color.FromArgb(50, 50, 70),
                ForeColor = _textColor,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            refreshButton.FlatAppearance.BorderSize = 0;
            refreshButton.Click += RefreshStats_Click;

            // Stats cards
            string[] statKeys = { "CurrentRank", "Wins", "KillDeathRatio", "WinRate" };
            string[] statLabels = { "Rank", "Wins", "K/D", "Win Rate" };
            string[] statValues = {
                _currentPlayerProfile.CurrentRank ?? "Unranked",
                _currentPlayerProfile.Stats.ContainsKey("Wins") ? _currentPlayerProfile.Stats["Wins"].ToString() : "0",
                _currentPlayerProfile.Stats.ContainsKey("KillDeathRatio") ? _currentPlayerProfile.Stats["KillDeathRatio"].ToString() : "0.00",
                _currentPlayerProfile.Stats.ContainsKey("WinRate") ? _currentPlayerProfile.Stats["WinRate"].ToString() : "0%"
            };

            Color[] colors = { 
                Color.FromArgb(255, 100, 200), // Rank - Pink
                Color.FromArgb(100, 255, 150), // Wins - Green
                Color.FromArgb(255, 200, 100), // K/D - Orange
                Color.FromArgb(100, 150, 255)  // Win Rate - Blue
            };
            
            int cardWidth = 120;
            int cardSpacing = 10;
            
            for (int i = 0; i < statLabels.Length; i++)
            {
                Panel statCard = new Panel();
                statCard.Size = new Size(cardWidth, 45);
                statCard.Location = new DrawingPoint(12 + (i * (cardWidth + cardSpacing)), 50);
                statCard.BackColor = Color.FromArgb(35, 35, 50);
                statCard.BorderStyle = BorderStyle.FixedSingle;
                
                Label valueLabel = new Label();
                valueLabel.Text = statValues[i];
                valueLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
                valueLabel.ForeColor = colors[i];
                valueLabel.Location = new DrawingPoint(8, 8);
                valueLabel.AutoSize = true;
                
                Label keyLabel = new Label();
                keyLabel.Text = statLabels[i];
                keyLabel.Font = new Font("Segoe UI", 8F);
                keyLabel.ForeColor = _textColor;
                keyLabel.Location = new DrawingPoint(8, 25);
                keyLabel.AutoSize = true;
                
                statCard.Controls.AddRange(new Control[] { valueLabel, keyLabel });
                parent.Controls.Add(statCard);
            }

            Button disconnectButton = new Button
            {
                Text = "❌",
                Size = new Size(25, 25),
                Location = new DrawingPoint(250, 12),
                Font = new Font("Segoe UI", 8),
                BackColor = Color.FromArgb(70, 50, 50),
                ForeColor = Color.FromArgb(255, 100, 100),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            disconnectButton.FlatAppearance.BorderSize = 0;
            disconnectButton.Click += (s, e) => {
                _currentPlayerProfile = null;
                CreateImGuiDashboard(); // Refresh dashboard
                PlayClickSound();
            };

            parent.Controls.AddRange(new Control[] { playerLabel, refreshButton, disconnectButton });
        }
        
        private void CreateImGuiActionButtons(Panel parent)
        {
            string[] actions = { "Launch Game", "View Profile", "Settings", "Update" };
            
            int buttonWidth = 110;
            int buttonSpacing = 15;
            
            for (int i = 0; i < actions.Length; i++)
            {
                Button actionBtn = new Button();
                actionBtn.Text = actions[i];
                actionBtn.Size = new Size(buttonWidth, 30);
                actionBtn.Location = new DrawingPoint(12 + (i * (buttonWidth + buttonSpacing)), 35);
                actionBtn.BackColor = Color.FromArgb(50, 50, 70);
                actionBtn.ForeColor = _textColor;
                actionBtn.FlatStyle = FlatStyle.Flat;
                actionBtn.FlatAppearance.BorderColor = _accentColor;
                actionBtn.Font = new Font("Segoe UI", 8F);
                actionBtn.Click += (s, e) => PlayClickSound();
                
                parent.Controls.Add(actionBtn);
            }
        }
        
        private void CreateImGuiActivityList(Panel parent)
        {
            string[] activities = { "Match completed", "Rank updated", "Friend online" };
            
            for (int i = 0; i < activities.Length; i++)
            {
                Label activityLabel = new Label();
                activityLabel.Text = $"• {activities[i]}";
                activityLabel.Font = new Font("Segoe UI", 9F);
                activityLabel.ForeColor = _textColor;
                activityLabel.Location = new DrawingPoint(12, 35 + (i * 20));
                activityLabel.AutoSize = true;
                
                parent.Controls.Add(activityLabel);
            }
        }
        
        private void CreateImGuiNewsList(Panel parent)
        {
            string[] news = { "Patch 8.11 released", "New agent revealed", "Tournament starts" };
            
            for (int i = 0; i < news.Length; i++)
            {
                Label newsLabel = new Label();
                newsLabel.Text = $"• {news[i]}";
                newsLabel.Font = new Font("Segoe UI", 9F);
                newsLabel.ForeColor = _textColor;
                newsLabel.Location = new DrawingPoint(12, 35 + (i * 20));
                newsLabel.AutoSize = true;
                
                parent.Controls.Add(newsLabel);
            }
        }
        
        private void CreateValorantBuyMenu(Panel parent)
        {
            // Add animated background effects
            parent.Paint += (s, e) => DrawAnimatedBackground(e.Graphics, parent);
            
            // Add floating particles
            CreateFloatingParticles(parent);
            
            // Create proper Valorant buy menu layout - organized by weapon categories in columns
            int cardWidth = 120;
            int cardHeight = 90;
            int spacing = 12;
            int startX = 30;
            int startY = 50;
            int columnSpacing = 150;
            
            // SIDEARMS Column (Left)
            CreateCategoryHeader(parent, "SIDEARMS", startX, startY);
            CreateWeaponCard(parent, "Classic", startX, startY + 25);
            CreateWeaponCard(parent, "Shorty", startX, startY + 25 + cardHeight + spacing);
            CreateWeaponCard(parent, "Frenzy", startX, startY + 25 + (cardHeight + spacing) * 2);
            CreateWeaponCard(parent, "Ghost", startX, startY + 25 + (cardHeight + spacing) * 3);
            CreateWeaponCard(parent, "Sheriff", startX, startY + 25 + (cardHeight + spacing) * 4);
            
            // SMGS Column
            CreateCategoryHeader(parent, "SMGS", startX + columnSpacing, startY);
            CreateWeaponCard(parent, "Stinger", startX + columnSpacing, startY + 25);
            CreateWeaponCard(parent, "Spectre", startX + columnSpacing, startY + 25 + cardHeight + spacing);
            
            // SHOTGUNS Column  
            CreateCategoryHeader(parent, "SHOTGUNS", startX + columnSpacing * 2, startY);
            CreateWeaponCard(parent, "Bucky", startX + columnSpacing * 2, startY + 25);
            CreateWeaponCard(parent, "Judge", startX + columnSpacing * 2, startY + 25 + cardHeight + spacing);
            
            // RIFLES Column
            CreateCategoryHeader(parent, "RIFLES", startX + columnSpacing * 3, startY);
            CreateWeaponCard(parent, "Bulldog", startX + columnSpacing * 3, startY + 25);
            CreateWeaponCard(parent, "Guardian", startX + columnSpacing * 3, startY + 25 + cardHeight + spacing);
            CreateWeaponCard(parent, "Phantom", startX + columnSpacing * 3, startY + 25 + (cardHeight + spacing) * 2);
            CreateWeaponCard(parent, "Vandal", startX + columnSpacing * 3, startY + 25 + (cardHeight + spacing) * 3);
            
            // SNIPERS Column
            CreateCategoryHeader(parent, "SNIPERS", startX + columnSpacing * 4, startY);
            CreateWeaponCard(parent, "Marshal", startX + columnSpacing * 4, startY + 25);
            CreateWeaponCard(parent, "Outlaw", startX + columnSpacing * 4, startY + 25 + cardHeight + spacing);
            CreateWeaponCard(parent, "Operator", startX + columnSpacing * 4, startY + 25 + (cardHeight + spacing) * 2);
            
            // HEAVY Column
            CreateCategoryHeader(parent, "HEAVY", startX + columnSpacing * 5, startY);
            CreateWeaponCard(parent, "Ares", startX + columnSpacing * 5, startY + 25);
            CreateWeaponCard(parent, "Odin", startX + columnSpacing * 5, startY + 25 + cardHeight + spacing);
        }
        
        private void DrawAnimatedBackground(Graphics g, Control control)
        {
            // Fill entire control area with animated gradient background
            Rectangle fullRect = new Rectangle(0, 0, control.Width, control.Height);
            
            float time = DateTime.Now.Millisecond / 3000.0f;
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                fullRect, 
                Color.FromArgb(16, 16, 24), 
                Color.FromArgb(12, 18, 28), 
                30f + (time * 40)))
            {
                g.FillRectangle(bgBrush, fullRect);
            }
            
            // Animated grid pattern covering full area
            DrawAnimatedGrid(g, control);
            
            // Corner glow effects
            DrawGlowEffects(g, control);
        }
        
        private void DrawAnimatedGrid(Graphics g, Control control)
        {
            int gridSize = 50;
            float time = DateTime.Now.Millisecond / 1000.0f;
            
            using (Pen gridPen = new Pen(Color.FromArgb(30, _accentColor), 1))
            {
                // Vertical lines
                for (int x = 0; x < control.Width; x += gridSize)
                {
                    float alpha = (float)(Math.Sin(time + x * 0.01) * 0.5 + 0.5);
                    gridPen.Color = Color.FromArgb((int)(20 * alpha), _accentColor);
                    g.DrawLine(gridPen, x, 0, x, control.Height);
                }
                
                // Horizontal lines
                for (int y = 0; y < control.Height; y += gridSize)
                {
                    float alpha = (float)(Math.Sin(time + y * 0.01) * 0.5 + 0.5);
                    gridPen.Color = Color.FromArgb((int)(20 * alpha), _accentColor);
                    g.DrawLine(gridPen, 0, y, control.Width, y);
                }
            }
        }
        
        private void DrawGlowEffects(Graphics g, Control control)
        {
            float time = DateTime.Now.Millisecond / 2000.0f;
            
            // Corner glow effects
            Point[] glowPoints = {
                new Point(50, 50),
                new Point(control.Width - 50, 50),
                new Point(50, control.Height - 50),
                new Point(control.Width - 50, control.Height - 50)
            };
            
            foreach (Point point in glowPoints)
            {
                float glowIntensity = (float)(Math.Sin(time + point.X * 0.001 + point.Y * 0.001) * 0.3 + 0.7);
                using (GraphicsPath glowPath = new GraphicsPath())
                {
                    glowPath.AddEllipse(point.X - 30, point.Y - 30, 60, 60);
                    using (PathGradientBrush glowBrush = new PathGradientBrush(glowPath))
                    {
                        glowBrush.CenterColor = Color.FromArgb((int)(40 * glowIntensity), _accentColor);
                        glowBrush.SurroundColors = new Color[] { Color.Transparent };
                        g.FillPath(glowBrush, glowPath);
                    }
                }
            }
        }
        
        private void CreateFloatingParticles(Panel parent)
        {
            System.Windows.Forms.Timer particleTimer = new System.Windows.Forms.Timer();
            particleTimer.Interval = 30; // ~33 FPS for particles
            List<Particle> particles = new List<Particle>();
            Point mousePosition = new Point(0, 0);
            int snapRadius = 150;
            
            // Initialize more particles
            Random rand = new Random();
            for (int i = 0; i < 50; i++)
            {
                particles.Add(new Particle
                {
                    X = rand.Next(parent.Width),
                    Y = rand.Next(parent.Height),
                    VelocityX = (float)(rand.NextDouble() - 0.5) * 2.0f,
                    VelocityY = (float)(rand.NextDouble() - 0.5) * 2.0f,
                    Size = rand.Next(2, 6),
                    Alpha = rand.Next(40, 120),
                    OriginalAlpha = rand.Next(40, 120)
                });
            }
            
            // Track mouse movement
            parent.MouseMove += (s, e) => {
                mousePosition = e.Location;
            };
            
            parent.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                
                // Draw particles
                foreach (var particle in particles)
                {
                    using (SolidBrush particleBrush = new SolidBrush(Color.FromArgb(particle.Alpha, _accentColor)))
                    {
                        e.Graphics.FillEllipse(particleBrush, particle.X, particle.Y, particle.Size, particle.Size);
                    }
                }
                
                // Draw snap lines to cursor
                using (Pen snapPen = new Pen(Color.FromArgb(60, _accentColor), 1))
                {
                    foreach (var particle in particles)
                    {
                        float distance = (float)Math.Sqrt(Math.Pow(particle.X - mousePosition.X, 2) + Math.Pow(particle.Y - mousePosition.Y, 2));
                        if (distance <= snapRadius)
                        {
                            float alpha = 1.0f - (distance / snapRadius);
                            snapPen.Color = Color.FromArgb((int)(80 * alpha), _accentColor);
                            e.Graphics.DrawLine(snapPen, particle.X + particle.Size/2, particle.Y + particle.Size/2, mousePosition.X, mousePosition.Y);
                        }
                    }
                }
            };
            
            particleTimer.Tick += (s, e) => {
                foreach (var particle in particles)
                {
                    // Calculate distance to mouse for attraction effect
                    float distance = (float)Math.Sqrt(Math.Pow(particle.X - mousePosition.X, 2) + Math.Pow(particle.Y - mousePosition.Y, 2));
                    
                    if (distance <= snapRadius && distance > 0)
                    {
                        // Slight attraction to cursor
                        float attractionStrength = 0.02f * (1.0f - distance / snapRadius);
                        float directionX = (mousePosition.X - particle.X) / distance;
                        float directionY = (mousePosition.Y - particle.Y) / distance;
                        
                        particle.VelocityX += directionX * attractionStrength;
                        particle.VelocityY += directionY * attractionStrength;
                        
                        // Increase alpha when near cursor
                        particle.Alpha = Math.Min(255, (int)(particle.OriginalAlpha * (1.5f - distance / snapRadius)));
                    }
                    else
                    {
                        particle.Alpha = particle.OriginalAlpha;
                    }
                    
                    // Apply velocity with damping
                    particle.VelocityX *= 0.99f;
                    particle.VelocityY *= 0.99f;
                    
                    particle.X += particle.VelocityX;
                    particle.Y += particle.VelocityY;
                    
                    // Wrap around screen
                    if (particle.X < -particle.Size) particle.X = parent.Width + particle.Size;
                    if (particle.X > parent.Width + particle.Size) particle.X = -particle.Size;
                    if (particle.Y < -particle.Size) particle.Y = parent.Height + particle.Size;
                    if (particle.Y > parent.Height + particle.Size) particle.Y = -particle.Size;
                }
                parent.Invalidate();
            };
            
            particleTimer.Start();
        }
        
        private class Particle
        {
            public float X { get; set; }
            public float Y { get; set; }
            public float VelocityX { get; set; }
            public float VelocityY { get; set; }
            public int Size { get; set; }
            public int Alpha { get; set; }
            public int OriginalAlpha { get; set; }
        }
        
        
        private Panel CreateWeaponCategoryPanel(string category, int x, int y, int width)
        {
            Panel categoryPanel = new Panel();
            categoryPanel.Location = new DrawingPoint(x, y);
            categoryPanel.Size = new Size(width, 280);
            categoryPanel.BackColor = Color.FromArgb(20, 25, 35);
            categoryPanel.BorderStyle = BorderStyle.FixedSingle;
            
            // Category header
            Label headerLabel = new Label();
            headerLabel.Text = category;
            headerLabel.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            headerLabel.ForeColor = _accentColor;
            headerLabel.Location = new DrawingPoint(10, 10);
            headerLabel.AutoSize = true;
            
            // Header separator
            Panel headerSep = new Panel();
            headerSep.Size = new Size(width - 20, 1);
            headerSep.Location = new DrawingPoint(10, 35);
            headerSep.BackColor = Color.FromArgb(60, _accentColor);
            
            categoryPanel.Controls.AddRange(new Control[] { headerLabel, headerSep });
            
            return categoryPanel;
        }
        
        private void CreateCategoryHeader(Panel parent, string category, int x, int y)
        {
            Label headerLabel = new Label();
            headerLabel.Text = category;
            headerLabel.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            headerLabel.ForeColor = Color.FromArgb(180, 180, 180);
            headerLabel.Location = new DrawingPoint(x, y);
            headerLabel.AutoSize = true;
            
            parent.Controls.Add(headerLabel);
        }
        
        private void CreateWeaponCard(Panel parent, string weaponName, int x, int y)
        {
            Panel weaponCard = new Panel();
            weaponCard.Size = new Size(120, 90);
            weaponCard.Location = new DrawingPoint(x, y);
            weaponCard.BackColor = Color.FromArgb(45, 45, 55);
            weaponCard.BorderStyle = BorderStyle.None;
            
            // Enable double buffering to prevent flickering
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, weaponCard, new object[] { true });
            weaponCard.Paint += (s, e) => {
                var tag = weaponCard.Tag as dynamic;
                float animProgress = tag?.AnimationProgress ?? 0.0f;
                bool isHovered = tag?.IsHovered ?? false;
                DrawAdvancedWeaponCard(e.Graphics, weaponCard, weaponName, animProgress, isHovered);
            };
            weaponCard.Tag = new { IsHovered = false, AnimationProgress = 0.0f, WeaponName = weaponName };
            
            // Load weapon icon for drawing in Paint event
            Image weaponIconImage = null;
            try
            {
                string iconPath = Path.Combine(@"C:\Users\dezni\Desktop\@ＶＴー Sωıft #project VALHUB v1.2\@ＶＴー Sωıft #project VALHUB v1.2\src\images\icons", $"{weaponName}_icon.png");
                if (File.Exists(iconPath))
                {
                    weaponIconImage = Image.FromFile(iconPath);
                }
            }
            catch
            {
                // Will be handled in Paint event
            }
            
            // Store icon in tag for Paint event
            weaponCard.Tag = new { 
                IsHovered = false, 
                AnimationProgress = 0.0f, 
                WeaponName = weaponName,
                WeaponIcon = weaponIconImage
            };
            
            // Optimized hover effects with smooth animations
            System.Windows.Forms.Timer hoverTimer = new System.Windows.Forms.Timer();
            hoverTimer.Interval = 16; // 60 FPS for smooth animation without flickering
            float hoverProgress = 0.0f;
            float targetProgress = 0.0f;
            bool isHovering = false;
            DateTime hoverStartTime = DateTime.Now;
            float lastProgress = 0.0f;
            
            weaponCard.MouseEnter += (s, e) => {
                isHovering = true;
                targetProgress = 1.0f;
                hoverStartTime = DateTime.Now;
                hoverTimer.Start();
                // Hover sound removed per user request
            };
            
            weaponCard.MouseLeave += (s, e) => {
                isHovering = false;
                targetProgress = 0.0f;
            };
            
            hoverTimer.Tick += (s, e) => {
                // Smooth easing animation with improved fade-out
                float speed = isHovering ? 0.12f : 0.08f; // Faster response, smoother fade-out
                float difference = targetProgress - hoverProgress;
                
                if (Math.Abs(difference) > 0.001f) // Lower threshold to prevent stopping
                {
                    // Exponential ease-out for natural deceleration
                    hoverProgress += difference * speed;
                    hoverProgress = Math.Max(0.0f, Math.Min(1.0f, hoverProgress));
                    
                    // Always update and invalidate during animation
                    weaponCard.Tag = new { 
                        IsHovered = isHovering, 
                        AnimationProgress = hoverProgress, 
                        WeaponName = weaponName,
                        HoverTime = (DateTime.Now - hoverStartTime).TotalMilliseconds,
                        WeaponIcon = weaponIconImage
                    };
                    weaponCard.Invalidate();
                }
                else
                {
                    // Snap to target and stop timer only when fully complete
                    hoverProgress = targetProgress;
                    weaponCard.Tag = new { 
                        IsHovered = isHovering, 
                        AnimationProgress = hoverProgress, 
                        WeaponName = weaponName,
                        HoverTime = (DateTime.Now - hoverStartTime).TotalMilliseconds,
                        WeaponIcon = weaponIconImage
                    };
                    weaponCard.Invalidate();
                    
                    if (!isHovering && hoverProgress <= 0.0f)
                    {
                        hoverTimer.Stop();
                    }
                }
            };
            
            weaponCard.Click += (s, e) => {
                PlayClickSound();
                // Future: Show weapon details
            };
            
            // No child controls needed - everything drawn in Paint event
            
            parent.Controls.Add(weaponCard);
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
        
        private void DrawAdvancedWeaponCard(Graphics g, Panel card, string weaponName, float animProgress, bool isHovered)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.CompositingQuality = CompositingQuality.HighQuality;
            
            // Clear the background first
            g.Clear(Color.FromArgb(45, 45, 55));
            
            Rectangle rect = new Rectangle(0, 0, card.Width, card.Height);
            
            // Dynamic 3D perspective transformation
            float perspectiveScale = 1.0f + (animProgress * 0.15f);
            float rotationAngle = animProgress * 3.0f; // Subtle 3D tilt
            float elevationZ = animProgress * 12.0f; // Simulated Z-depth
            
            // Calculate transformed rectangle with perspective
            Rectangle transformedRect = new Rectangle(
                rect.X - (int)((perspectiveScale - 1.0f) * rect.Width / 2),
                rect.Y - (int)((perspectiveScale - 1.0f) * rect.Height / 2) - (int)elevationZ,
                (int)(rect.Width * perspectiveScale),
                (int)(rect.Height * perspectiveScale)
            );
            
            int dynamicRadius = (int)(8 + (6 * animProgress));
            
            // Cinematic shadow system with multiple layers
            if (animProgress > 0)
            {
                // Ultra-deep shadow (maximum depth)
                for (int layer = 8; layer >= 1; layer--)
                {
                    float layerProgress = animProgress * (layer / 8.0f);
                    Rectangle shadowRect = new Rectangle(
                        transformedRect.X + layer * 2,
                        transformedRect.Y + layer * 2 + (int)(elevationZ * 0.3f),
                        transformedRect.Width,
                        transformedRect.Height
                    );
                    
                    using (GraphicsPath shadowPath = CreateRoundedRect(shadowRect, dynamicRadius))
                    {
                        int shadowAlpha = (int)(15 * layerProgress / layer);
                        Color shadowColor = Color.FromArgb(shadowAlpha, 0, 0, 0);
                        using (SolidBrush shadowBrush = new SolidBrush(shadowColor))
                        {
                            g.FillPath(shadowBrush, shadowPath);
                        }
                    }
                }
                
                // Volumetric lighting effect
                Rectangle lightRect = new Rectangle(
                    transformedRect.X - 5,
                    transformedRect.Y - 5,
                    transformedRect.Width + 10,
                    transformedRect.Height + 10
                );
                
                using (GraphicsPath lightPath = CreateRoundedRect(lightRect, dynamicRadius + 3))
                {
                    using (PathGradientBrush lightBrush = new PathGradientBrush(lightPath))
                    {
                        lightBrush.CenterColor = Color.FromArgb((int)(25 * animProgress), _accentColor);
                        lightBrush.SurroundColors = new Color[] { Color.Transparent };
                        lightBrush.FocusScales = new PointF(0.3f, 0.3f);
                        g.FillPath(lightBrush, lightPath);
                    }
                }
            }
            
            using (GraphicsPath path = CreateRoundedRect(transformedRect, dynamicRadius))
            {
                
                // Holographic gradient system with iridescent effects
                float time = (float)(Environment.TickCount * 0.002);
                float wave1 = (float)(Math.Sin(time + animProgress * 5) * 0.3 + 0.7);
                float wave2 = (float)(Math.Cos(time * 1.3 + animProgress * 3) * 0.2 + 0.8);
                float wave3 = (float)(Math.Sin(time * 0.7 + animProgress * 7) * 0.4 + 0.6);
                
                // Dynamic color palette based on animation and time
                Color baseColor = Color.FromArgb(
                    (int)(45 + animProgress * 20),
                    (int)(45 + animProgress * 30 * wave1),
                    (int)(55 + animProgress * 40 * wave2)
                );
                
                Color midColor = Color.FromArgb(
                    (int)(55 + animProgress * 35 * wave2),
                    (int)(65 + animProgress * 45 * wave3),
                    (int)(80 + animProgress * 50 * wave1)
                );
                
                Color accentColor = Color.FromArgb(
                    (int)(75 + animProgress * 60 * wave3),
                    (int)(85 + animProgress * 70 * wave1),
                    (int)(110 + animProgress * 80 * wave2)
                );
                
                // Multi-layer gradient rendering
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                    transformedRect, baseColor, accentColor, 45f + (animProgress * 90)))
                {
                    ColorBlend blend = new ColorBlend();
                    blend.Colors = new Color[] { 
                        baseColor,
                        InterpolateColor(baseColor, midColor, 0.3f),
                        midColor,
                        InterpolateColor(midColor, accentColor, 0.7f),
                        accentColor
                    };
                    blend.Positions = new float[] { 0.0f, 0.25f, 0.5f, 0.75f, 1.0f };
                    bgBrush.InterpolationColors = blend;
                    
                    g.FillPath(bgBrush, path);
                }
                
                // Overlay holographic shimmer effect
                if (animProgress > 0.2f)
                {
                    float shimmerProgress = (animProgress - 0.2f) / 0.8f;
                    Rectangle shimmerRect = new Rectangle(
                        transformedRect.X,
                        transformedRect.Y - (int)(transformedRect.Height * shimmerProgress),
                        transformedRect.Width,
                        (int)(transformedRect.Height * 0.3f)
                    );
                    
                    using (LinearGradientBrush shimmerBrush = new LinearGradientBrush(
                        shimmerRect, 
                        Color.FromArgb((int)(80 * shimmerProgress), Color.White),
                        Color.FromArgb((int)(40 * shimmerProgress), _accentColor),
                        90f))
                    {
                        using (GraphicsPath shimmerPath = CreateRoundedRect(shimmerRect, dynamicRadius))
                        {
                            g.SetClip(path);
                            g.FillPath(shimmerBrush, shimmerPath);
                            g.ResetClip();
                        }
                    }
                }
                
                // Optimized glow system with reduced complexity
                if (animProgress > 0.1f)
                {
                    float glowTime = (float)(Environment.TickCount * 0.005);
                    
                    // Reduced ring count for better performance
                    for (int ring = 0; ring < 4; ring++)
                    {
                        float ringProgress = animProgress * (1.0f - ring * 0.15f);
                        if (ringProgress <= 0) continue;
                        
                        float ringPhase = glowTime + ring * 0.8f;
                        float ringIntensity = (float)(0.4 + 0.6 * Math.Sin(ringPhase));
                        float ringRadius = 1 + ring * 2.0f + (animProgress * 6);
                        
                        Color ringColor = Color.FromArgb(
                            Math.Max(0, Math.Min(255, (int)(60 * ringProgress * ringIntensity))),
                            Math.Max(0, Math.Min(255, (int)(_accentColor.R + Math.Sin(ringPhase) * 20))),
                            Math.Max(0, Math.Min(255, (int)(_accentColor.G + Math.Cos(ringPhase) * 25))),
                            Math.Max(0, Math.Min(255, (int)(_accentColor.B + Math.Sin(ringPhase * 0.5) * 30)))
                        );
                        
                        using (Pen ringPen = new Pen(ringColor, Math.Max(1, ringRadius)))
                        {
                            g.DrawPath(ringPen, path);
                        }
                    }
                    
                    // Simplified plasma effects for better performance
                    if (animProgress > 0.5f)
                    {
                        Random rand = new Random((int)(glowTime * 80) % 800);
                        for (int spark = 0; spark < 6; spark++) // Reduced spark count
                        {
                            float sparkAngle = (float)(rand.NextDouble() * Math.PI * 2);
                            float sparkDistance = 12 + (float)(rand.NextDouble() * 18 * animProgress);
                            float sparkLife = (float)(Math.Sin(glowTime * 2 + spark) * 0.5 + 0.5);
                            
                            if (sparkLife > 0.4f)
                            {
                                PointF sparkPos = new PointF(
                                    transformedRect.X + transformedRect.Width / 2 + (float)(Math.Cos(sparkAngle) * sparkDistance),
                                    transformedRect.Y + transformedRect.Height / 2 + (float)(Math.Sin(sparkAngle) * sparkDistance)
                                );
                                
                                Color sparkColor = Color.FromArgb(
                                    (int)(180 * sparkLife * animProgress),
                                    255, 255, 255
                                );
                                
                                using (SolidBrush sparkBrush = new SolidBrush(sparkColor))
                                {
                                    g.FillEllipse(sparkBrush, sparkPos.X - 1, sparkPos.Y - 1, 2, 2);
                                }
                            }
                        }
                    }
                }
                
                // Animated scale effect (subtle card lift)
                if (animProgress > 0.5f)
                {
                    float scaleProgress = (animProgress - 0.5f) * 2;
                    Rectangle scaledRect = new Rectangle(
                        rect.X - (int)(2 * scaleProgress),
                        rect.Y - (int)(2 * scaleProgress),
                        rect.Width + (int)(4 * scaleProgress),
                        rect.Height + (int)(4 * scaleProgress)
                    );
                    
                    using (GraphicsPath scaledPath = CreateRoundedRect(scaledRect, dynamicRadius + 2))
                    {
                        Color scaleGlow = Color.FromArgb((int)(60 * scaleProgress), _accentColor);
                        using (Pen scalePen = new Pen(scaleGlow, 1))
                        {
                            g.DrawPath(scalePen, scaledPath);
                        }
                    }
                }
                
                // Subtle inner border with animation
                Color borderColor = InterpolateColor(
                    Color.FromArgb(80, 90, 100), 
                    Color.FromArgb(120, 130, 150), 
                    animProgress);
                using (Pen borderPen = new Pen(borderColor, 1))
                {
                    g.DrawPath(borderPen, path);
                }
            }
            
            // Cyberpunk-level highlight matrix
            if (animProgress > 0)
            {
                float time = (float)(Environment.TickCount * 0.005);
                
                // Digital grid overlay with matrix effect
                if (animProgress > 0.1f)
                {
                    float gridProgress = (animProgress - 0.1f) / 0.9f;
                    int gridSpacing = 8;
                    
                    for (int x = transformedRect.X; x < transformedRect.Right; x += gridSpacing)
                    {
                        for (int y = transformedRect.Y; y < transformedRect.Bottom; y += gridSpacing)
                        {
                            float nodePhase = time + (x + y) * 0.01f;
                            float nodeIntensity = (float)(Math.Sin(nodePhase) * 0.5 + 0.5) * gridProgress;
                            
                            if (nodeIntensity > 0.7f)
                            {
                                Color nodeColor = Color.FromArgb(
                                    (int)(120 * nodeIntensity),
                                    (int)(_accentColor.R * nodeIntensity),
                                    (int)(_accentColor.G * nodeIntensity),
                                    (int)(_accentColor.B * nodeIntensity)
                                );
                                
                                using (SolidBrush nodeBrush = new SolidBrush(nodeColor))
                                {
                                    g.FillEllipse(nodeBrush, x - 1, y - 1, 2, 2);
                                }
                            }
                        }
                    }
                }
                
                // Holographic edge tracing
                if (animProgress > 0.2f)
                {
                    float traceProgress = (animProgress - 0.2f) / 0.8f;
                    float tracePhase = time * 2 + traceProgress * 8;
                    
                    // Trace around the perimeter
                    PointF[] tracePoints = new PointF[100];
                    for (int i = 0; i < 100; i++)
                    {
                        float t = i / 99.0f * traceProgress;
                        float perimeter = 2 * (transformedRect.Width + transformedRect.Height);
                        float distance = t * perimeter;
                        
                        PointF point;
                        if (distance < transformedRect.Width)
                        {
                            point = new PointF(transformedRect.X + distance, transformedRect.Y);
                        }
                        else if (distance < transformedRect.Width + transformedRect.Height)
                        {
                            point = new PointF(transformedRect.Right, transformedRect.Y + (distance - transformedRect.Width));
                        }
                        else if (distance < 2 * transformedRect.Width + transformedRect.Height)
                        {
                            point = new PointF(transformedRect.Right - (distance - transformedRect.Width - transformedRect.Height), transformedRect.Bottom);
                        }
                        else
                        {
                            point = new PointF(transformedRect.X, transformedRect.Bottom - (distance - 2 * transformedRect.Width - transformedRect.Height));
                        }
                        
                        tracePoints[i] = point;
                    }
                    
                    for (int i = 0; i < tracePoints.Length - 1; i++)
                    {
                        float segmentIntensity = (float)(Math.Sin(tracePhase + i * 0.1) * 0.5 + 0.5);
                        Color traceColor = Color.FromArgb(
                            (int)(200 * segmentIntensity * traceProgress),
                            255, 255, 255
                        );
                        
                        using (Pen tracePen = new Pen(traceColor, 2))
                        {
                            g.DrawLine(tracePen, tracePoints[i], tracePoints[i + 1]);
                        }
                    }
                }
                
                // Quantum interference patterns
                if (animProgress > 0.5f)
                {
                    float interferenceProgress = (animProgress - 0.5f) / 0.5f;
                    
                    for (int wave = 0; wave < 5; wave++)
                    {
                        float wavePhase = time * (1 + wave * 0.3f) + wave * 2;
                        float waveAmplitude = 15 * interferenceProgress;
                        
                        PointF[] wavePoints = new PointF[50];
                        for (int i = 0; i < 50; i++)
                        {
                            float x = transformedRect.X + (transformedRect.Width * i / 49.0f);
                            float y = transformedRect.Y + transformedRect.Height / 2 + 
                                     (float)(Math.Sin(wavePhase + i * 0.2) * waveAmplitude);
                            wavePoints[i] = new PointF(x, y);
                        }
                        
                        Color waveColor = Color.FromArgb(
                            (int)(60 * interferenceProgress),
                            _accentColor.R, _accentColor.G, _accentColor.B
                        );
                        
                        using (Pen wavePen = new Pen(waveColor, 1))
                        {
                            for (int i = 0; i < wavePoints.Length - 1; i++)
                            {
                                g.DrawLine(wavePen, wavePoints[i], wavePoints[i + 1]);
                            }
                        }
                    }
                }
                
                // Particle burst system
                if (animProgress > 0.7f)
                {
                    float burstTime = (float)(Environment.TickCount * 0.008);
                    float burstProgress = (animProgress - 0.7f) / 0.3f;
                    Random rand = new Random((int)(burstTime * 50) % 500);
                    
                    for (int particle = 0; particle < 25; particle++)
                    {
                        float particleAge = (burstTime * 2 + particle * 0.1f) % 1.0f;
                        if (particleAge > burstProgress) continue;
                        
                        float angle = (float)(rand.NextDouble() * Math.PI * 2);
                        float speed = 20 + (float)(rand.NextDouble() * 30);
                        float life = 1.0f - particleAge;
                        
                        PointF particlePos = new PointF(
                            transformedRect.X + transformedRect.Width / 2 + (float)(Math.Cos(angle) * speed * particleAge),
                            transformedRect.Y + transformedRect.Height / 2 + (float)(Math.Sin(angle) * speed * particleAge)
                        );
                        
                        Color particleColor = Color.FromArgb(
                            (int)(255 * life * burstProgress),
                            (int)(255 * life), (int)(255 * life), (int)(255 * life)
                        );
                        
                        float particleSize = 3 * life;
                        using (SolidBrush particleBrush = new SolidBrush(particleColor))
                        {
                            g.FillEllipse(particleBrush, 
                                particlePos.X - particleSize/2, 
                                particlePos.Y - particleSize/2, 
                                particleSize, particleSize);
                        }
                    }
                }
            }
            
            // Draw weapon content (icon and name) on top of all effects
            var tag = card.Tag as dynamic;
            Image weaponIcon = tag?.WeaponIcon;
            
            // Draw weapon icon with proper aspect ratio
            if (weaponIcon != null)
            {
                Rectangle iconBounds = new Rectangle(25, 15, 70, 40);
                
                // Calculate aspect ratio preserving dimensions
                float iconAspect = (float)weaponIcon.Width / weaponIcon.Height;
                float boundsAspect = (float)iconBounds.Width / iconBounds.Height;
                
                Rectangle drawRect;
                if (iconAspect > boundsAspect)
                {
                    // Icon is wider - fit to width
                    int newHeight = (int)(iconBounds.Width / iconAspect);
                    drawRect = new Rectangle(
                        iconBounds.X,
                        iconBounds.Y + (iconBounds.Height - newHeight) / 2,
                        iconBounds.Width,
                        newHeight
                    );
                }
                else
                {
                    // Icon is taller - fit to height
                    int newWidth = (int)(iconBounds.Height * iconAspect);
                    drawRect = new Rectangle(
                        iconBounds.X + (iconBounds.Width - newWidth) / 2,
                        iconBounds.Y,
                        newWidth,
                        iconBounds.Height
                    );
                }
                
                g.DrawImage(weaponIcon, drawRect);
            }
            else
            {
                // Fallback icon placeholder
                Rectangle iconRect = new Rectangle(25, 15, 70, 40);
                using (SolidBrush iconBrush = new SolidBrush(Color.FromArgb(60, 60, 70)))
                {
                    g.FillRectangle(iconBrush, iconRect);
                }
                
                // Draw weapon initial
                using (Font iconFont = new Font("Segoe UI", 16F, FontStyle.Bold))
                using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(120, 120, 120)))
                {
                    string initial = weaponName.Substring(0, 1).ToUpper();
                    SizeF textSize = g.MeasureString(initial, iconFont);
                    PointF textPos = new PointF(
                        iconRect.X + (iconRect.Width - textSize.Width) / 2,
                        iconRect.Y + (iconRect.Height - textSize.Height) / 2
                    );
                    g.DrawString(initial, iconFont, textBrush, textPos);
                }
            }
            
            // Draw weapon name
            using (Font nameFont = new Font("Segoe UI", 7F, FontStyle.Bold))
            using (SolidBrush nameBrush = new SolidBrush(Color.White))
            {
                string displayName = weaponName.ToUpper();
                SizeF nameSize = g.MeasureString(displayName, nameFont);
                PointF namePos = new PointF(
                    (card.Width - nameSize.Width) / 2,
                    card.Height - 20
                );
                g.DrawString(displayName, nameFont, nameBrush, namePos);
            }
        }
        
        private Color InterpolateColor(Color color1, Color color2, float factor)
        {
            factor = Math.Max(0, Math.Min(1, factor));
            return Color.FromArgb(
                (int)(color1.A + (color2.A - color1.A) * factor),
                (int)(color1.R + (color2.R - color1.R) * factor),
                (int)(color1.G + (color2.G - color1.G) * factor),
                (int)(color1.B + (color2.B - color1.B) * factor)
            );
        }
        
        
        private void CreateImGuiGeneralSettings(Panel parent)
        {
            CheckBox autoStartCheck = new CheckBox();
            autoStartCheck.Text = "Auto-start with Windows";
            autoStartCheck.Font = new Font("Segoe UI", 10F);
            autoStartCheck.ForeColor = _textColor;
            autoStartCheck.Location = new DrawingPoint(12, 35);
            autoStartCheck.AutoSize = true;
            
            CheckBox soundCheck = new CheckBox();
            soundCheck.Text = "Enable sound effects";
            soundCheck.Font = new Font("Segoe UI", 10F);
            soundCheck.ForeColor = _textColor;
            soundCheck.Location = new DrawingPoint(12, 60);
            soundCheck.AutoSize = true;
            soundCheck.Checked = true;
            
            TrackBar volumeSlider = new TrackBar();
            volumeSlider.Location = new DrawingPoint(12, 85);
            volumeSlider.Size = new Size(200, 45);
            volumeSlider.Minimum = 0;
            volumeSlider.Maximum = 100;
            volumeSlider.Value = 75;
            
            Label volumeLabel = new Label();
            volumeLabel.Text = "Volume: 75%";
            volumeLabel.Font = new Font("Segoe UI", 9F);
            volumeLabel.ForeColor = _textColor;
            volumeLabel.Location = new DrawingPoint(220, 95);
            volumeLabel.AutoSize = true;
            
            parent.Controls.AddRange(new Control[] { autoStartCheck, soundCheck, volumeSlider, volumeLabel });
        }
        
        private void CreateImGuiCrosshairSettings(Panel parent)
        {
            Label colorLabel = new Label();
            colorLabel.Text = "Crosshair Color:";
            colorLabel.Font = new Font("Segoe UI", 10F);
            colorLabel.ForeColor = _textColor;
            colorLabel.Location = new DrawingPoint(12, 35);
            colorLabel.AutoSize = true;
            
            ComboBox colorCombo = new ComboBox();
            colorCombo.Items.AddRange(new string[] { "Green", "Red", "Blue", "White", "Yellow" });
            colorCombo.SelectedIndex = 0;
            colorCombo.Location = new DrawingPoint(120, 32);
            colorCombo.Size = new Size(100, 23);
            colorCombo.BackColor = Color.FromArgb(35, 35, 50);
            colorCombo.ForeColor = _textColor;
            
            Label sizeLabel = new Label();
            sizeLabel.Text = "Size:";
            sizeLabel.Font = new Font("Segoe UI", 10F);
            sizeLabel.ForeColor = _textColor;
            sizeLabel.Location = new DrawingPoint(12, 65);
            sizeLabel.AutoSize = true;
            
            TrackBar sizeSlider = new TrackBar();
            sizeSlider.Location = new DrawingPoint(60, 60);
            sizeSlider.Size = new Size(150, 45);
            sizeSlider.Minimum = 1;
            sizeSlider.Maximum = 10;
            sizeSlider.Value = 4;
            
            Button testBtn = new Button();
            testBtn.Text = "Test Crosshair";
            testBtn.Size = new Size(100, 30);
            testBtn.Location = new DrawingPoint(12, 105);
            testBtn.BackColor = Color.FromArgb(50, 50, 70);
            testBtn.ForeColor = _textColor;
            testBtn.FlatStyle = FlatStyle.Flat;
            testBtn.FlatAppearance.BorderColor = _accentColor;
            testBtn.Font = new Font("Segoe UI", 9F);
            testBtn.Click += (s, e) => PlayClickSound();
            
            parent.Controls.AddRange(new Control[] { colorLabel, colorCombo, sizeLabel, sizeSlider, testBtn });
        }
        
        private void CreateImGuiAboutContent(Panel parent)
        {
            Label appLabel = new Label();
            appLabel.Text = "VALHUB v1.2";
            appLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            appLabel.ForeColor = _accentColor;
            appLabel.Location = new DrawingPoint(12, 35);
            appLabel.AutoSize = true;
            
            Label authorLabel = new Label();
            authorLabel.Text = "Created by @ＶＴー Sωıft";
            authorLabel.Font = new Font("Segoe UI", 11F);
            authorLabel.ForeColor = _textColor;
            authorLabel.Location = new DrawingPoint(12, 65);
            authorLabel.AutoSize = true;
            
            Label descLabel = new Label();
            descLabel.Text = "Your ultimate Valorant companion application\nwith modern ImGui-powered interface.";
            descLabel.Font = new Font("Segoe UI", 10F);
            descLabel.ForeColor = _textColor;
            descLabel.Location = new DrawingPoint(12, 95);
            descLabel.Size = new Size(400, 40);
            
            Button supportBtn = new Button();
            supportBtn.Text = "Get Support";
            supportBtn.Size = new Size(100, 35);
            supportBtn.Location = new DrawingPoint(12, 150);
            supportBtn.BackColor = Color.FromArgb(50, 50, 70);
            supportBtn.ForeColor = _textColor;
            supportBtn.FlatStyle = FlatStyle.Flat;
            supportBtn.FlatAppearance.BorderColor = _accentColor;
            supportBtn.Font = new Font("Segoe UI", 9F);
            supportBtn.Click += (s, e) => PlayClickSound();
            
            Button updateBtn = new Button();
            updateBtn.Text = "Check Updates";
            updateBtn.Size = new Size(110, 35);
            updateBtn.Location = new DrawingPoint(125, 150);
            updateBtn.BackColor = Color.FromArgb(50, 50, 70);
            updateBtn.ForeColor = _textColor;
            updateBtn.FlatStyle = FlatStyle.Flat;
            updateBtn.FlatAppearance.BorderColor = _accentColor;
            updateBtn.Font = new Font("Segoe UI", 9F);
            updateBtn.Click += (s, e) => PlayClickSound();
            
            parent.Controls.AddRange(new Control[] { appLabel, authorLabel, descLabel, supportBtn, updateBtn });
        }
        
        private Panel CreateResponsiveHeroPanel(int width, int y)
        {
            Panel hero = new Panel();
            hero.Size = new Size(width, 96); // 4 grid units = 96px
            hero.Location = new DrawingPoint(24, y);
            hero.BackColor = _cardColor;
            hero.Paint += HeroPanel_Paint;
            hero.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            // Enable double buffering to prevent flicker
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, hero, new object[] { true });
            
            // Perfect 24px padding inside
            Label welcome = new Label();
            welcome.Text = "Welcome to VALHUB";
            welcome.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            welcome.ForeColor = _accentColor;
            welcome.Location = new DrawingPoint(24, 16);
            welcome.AutoSize = true;
            
            Label subtitle = new Label();
            subtitle.Text = "Your ultimate Valorant companion with modern interface";
            subtitle.Font = new Font("Segoe UI", 11F);
            subtitle.ForeColor = _textColor;
            subtitle.Location = new DrawingPoint(24, 48);
            subtitle.AutoSize = true;
            
            Label status = new Label();
            status.Text = "● Online";
            status.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            status.ForeColor = Color.FromArgb(0, 255, 100);
            status.Location = new DrawingPoint(24, 72);
            status.AutoSize = true;
            
            hero.Controls.AddRange(new Control[] { welcome, subtitle, status });
            return hero;
        }
        
        private Panel CreatePerfectStatsGrid(int width, int y)
        {
            Panel container = new Panel();
            container.Size = new Size(width, 120); // 5 grid units
            container.Location = new DrawingPoint(24, y);
            container.BackColor = Color.Transparent;
            container.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            // Perfect 3-column grid with 12px gaps
            int cardWidth = (width - 24) / 3; // 2 gaps of 12px = 24px total
            
            Panel weapons = CreatePerfectStatCard("25+", "Weapons", "Complete Arsenal", 
                Color.FromArgb(0, 255, 100), 0, cardWidth);
            Panel skins = CreatePerfectStatCard("2500+", "Skins", "Every Variant", 
                Color.FromArgb(0, 200, 255), cardWidth + 12, cardWidth);
            Panel modern = CreatePerfectStatCard("100%", "Modern", "Dark Interface", 
                Color.FromArgb(255, 100, 100), (cardWidth + 12) * 2, cardWidth);
            
            // Add resize handler to recalculate stat card positions
            container.Resize += (s, e) => {
                if (container.Controls.Count >= 3)
                {
                    container.SuspendLayout();
                    
                    int newWidth = container.Width;
                    int newCardWidth = (newWidth - 24) / 3;
                    
                    for (int i = 0; i < 3; i++)
                    {
                        Panel card = (Panel)container.Controls[i];
                        card.SuspendLayout();
                        
                        card.Size = new Size(newCardWidth, 120);
                        card.Location = new DrawingPoint((newCardWidth + 12) * i, 0);
                        
                        // Update progress bar width inside each card
                        if (card.Controls.Count >= 4)
                        {
                            Panel progressBar = (Panel)card.Controls[3];
                            progressBar.Size = new Size(newCardWidth - 32, 4);
                            
                            if (progressBar.Controls.Count > 0)
                            {
                                Panel progressFill = (Panel)progressBar.Controls[0];
                                progressFill.Size = new Size((int)((newCardWidth - 32) * 0.85), 4);
                            }
                        }
                        
                        card.ResumeLayout(false);
                        card.Invalidate();
                    }
                    
                    container.ResumeLayout(true);
                }
            };
            
            container.Controls.AddRange(new Control[] { weapons, skins, modern });
            return container;
        }
        
        private Panel CreatePerfectStatCard(string number, string title, string subtitle, Color accent, int x, int cardWidth)
        {
            Panel card = new Panel();
            card.Size = new Size(cardWidth, 120);
            card.Location = new DrawingPoint(x, 0);
            card.BackColor = _cardColor;
            card.Cursor = Cursors.Hand;
            card.Paint += (s, e) => StatCard_Paint(s, e, accent);
            card.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            
            // Enable double buffering to prevent flicker
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, card, new object[] { true });
            
            // Mathematical spacing - 16px padding
            Label num = new Label();
            num.Text = number;
            num.Font = new Font("Segoe UI", 28F, FontStyle.Bold);
            num.ForeColor = accent;
            num.Location = new DrawingPoint(16, 16);
            num.AutoSize = true;
            
            Label tit = new Label();
            tit.Text = title;
            tit.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            tit.ForeColor = _textColor;
            tit.Location = new DrawingPoint(16, 64);
            tit.AutoSize = true;
            
            Label sub = new Label();
            sub.Text = subtitle;
            sub.Font = new Font("Segoe UI", 10F);
            sub.ForeColor = Color.FromArgb(160, 160, 160);
            sub.Location = new DrawingPoint(16, 88);
            sub.AutoSize = true;
            
            // Perfect progress bar - 8px from bottom, full width minus 32px padding
            Panel progress = new Panel();
            progress.Size = new Size(cardWidth - 32, 4);
            progress.Location = new DrawingPoint(16, 108);
            progress.BackColor = Color.FromArgb(40, 40, 55);
            
            Panel fill = new Panel();
            fill.Size = new Size((int)((cardWidth - 32) * 0.85), 4);
            fill.Location = new DrawingPoint(0, 0);
            fill.BackColor = accent;
            progress.Controls.Add(fill);
            
            card.Controls.AddRange(new Control[] { num, tit, sub, progress });
            return card;
        }
        
        private Panel CreateResponsiveActionsPanel(int width, int y)
        {
            Panel panel = new Panel();
            panel.Size = new Size(width, 96); // 4 grid units
            panel.Location = new DrawingPoint(24, y);
            panel.BackColor = _cardColor;
            panel.Paint += (s, e) => DrawPerfectPanel(s, e, "Quick Actions");
            panel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            // Enable double buffering to prevent flicker
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, panel, new object[] { true });
            
            // Perfect 4-button grid with mathematical spacing
            int buttonWidth = (width - 24 - 36) / 4; // 3 gaps of 12px = 36px
            
            Button[] buttons = {
                CreatePerfectActionButton("🔫", "Browse Weapons", 0, buttonWidth),
                CreatePerfectActionButton("⊕", "Crosshair Overlay", buttonWidth + 12, buttonWidth),
                CreatePerfectActionButton("⚙", "Settings", (buttonWidth + 12) * 2, buttonWidth),
                CreatePerfectActionButton("❓", "Help & Support", (buttonWidth + 12) * 3, buttonWidth)
            };
            
            // Add resize handler to recalculate button positions
            panel.Resize += (s, e) => {
                if (panel.Controls.Count >= 4)
                {
                    panel.SuspendLayout();
                    
                    int newWidth = panel.Width;
                    int newButtonWidth = (newWidth - 24 - 36) / 4;
                    
                    for (int i = 0; i < 4; i++)
                    {
                        Button btn = (Button)panel.Controls[i];
                        btn.Size = new Size(newButtonWidth, 48);
                        btn.Location = new DrawingPoint((newButtonWidth + 12) * i + 24, 36);
                    }
                    
                    panel.ResumeLayout(true);
                    panel.Invalidate();
                }
            };
            
            panel.Controls.AddRange(buttons);
            return panel;
        }
        
        private (Panel left, Panel right) CreatePerfectBottomRow(int width, int y)
        {
            int panelWidth = (width - 12) / 2; // 12px gap between panels
            
            Panel left = new Panel();
            left.Size = new Size(panelWidth, 120);
            left.Location = new DrawingPoint(24, y);
            left.BackColor = _cardColor;
            left.Paint += (s, e) => DrawPerfectPanel(s, e, "Recent Activity");
            left.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            // Enable double buffering to prevent flicker
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, left, new object[] { true });
            
            Panel right = new Panel();
            right.Size = new Size(panelWidth, 120);
            right.Location = new DrawingPoint(24 + panelWidth + 12, y);
            right.BackColor = _cardColor;
            right.Paint += (s, e) => DrawPerfectPanel(s, e, "Latest Updates");
            right.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            
            // Enable double buffering to prevent flicker
            typeof(Panel).InvokeMember("DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null, right, new object[] { true });
            
            // Perfect content alignment
            AddPerfectActivityItems(left);
            AddPerfectNewsItems(right);
            
            return (left, right);
        }
        
        private Button CreatePerfectActionButton(string icon, string text, int x, int buttonWidth)
        {
            Button btn = new Button();
            btn.Size = new Size(buttonWidth, 48); // 2 grid units
            btn.Location = new DrawingPoint(x + 24, 36); // Centered vertically
            btn.BackColor = Color.FromArgb(35, 35, 50);
            btn.ForeColor = _textColor;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = _borderColor;
            btn.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
            btn.Text = $"{icon}\\n{text}";
            btn.TextAlign = ContentAlignment.MiddleCenter;
            btn.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            
            btn.MouseEnter += (s, e) => {
                btn.BackColor = Color.FromArgb(45, 45, 65);
                btn.FlatAppearance.BorderColor = _accentColor;
                PlayHoverSound();
            };
            btn.MouseLeave += (s, e) => {
                btn.BackColor = Color.FromArgb(35, 35, 50);
                btn.FlatAppearance.BorderColor = _borderColor;
            };
            
            btn.Click += (s, e) => {
                PlayClickSound();
                if (text.Contains("Weapons")) _selectedTab = 1;
                else if (text.Contains("Settings")) _selectedTab = 2;
                else if (text.Contains("Help")) _selectedTab = 3;
                
                if (_selectedTab != 0) {
                    UpdateActiveTab();
                    ShowContent(_selectedTab);
                }
            };
            
            return btn;
        }
        
        private void AddPerfectActivityItems(Panel panel)
        {
            string[] activities = { "Viewed Vandal skins", "Updated crosshair settings", "Browsed Phantom collection" };
            string[] times = { "2 min ago", "15 min ago", "1 hour ago" };
            
            for (int i = 0; i < activities.Length; i++)
            {
                Label item = new Label();
                item.Text = $"• {activities[i]}";
                item.Font = new Font("Segoe UI", 9F);
                item.ForeColor = _textColor;
                item.Location = new DrawingPoint(16, 48 + (i * 20)); // Perfect 20px spacing
                item.AutoSize = true;
                
                Label time = new Label();
                time.Text = times[i];
                time.Font = new Font("Segoe UI", 8F);
                time.ForeColor = Color.FromArgb(120, 120, 120);
                time.Location = new DrawingPoint(panel.Width - 80, 48 + (i * 20));
                time.AutoSize = true;
                
                panel.Controls.AddRange(new Control[] { item, time });
            }
        }
        
        private void AddPerfectNewsItems(Panel panel)
        {
            string[] news = { "New weapon skins added", "Crosshair improvements", "UI enhancements" };
            string[] subs = { "Episode 8 Act 2", "Better precision", "Dark theme refined" };
            
            for (int i = 0; i < news.Length; i++)
            {
                Label item = new Label();
                item.Text = $"🔥 {news[i]}";
                item.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                item.ForeColor = _accentColor;
                item.Location = new DrawingPoint(16, 48 + (i * 20));
                item.AutoSize = true;
                
                panel.Controls.Add(item);
            }
        }
        
        private void DrawPerfectPanel(object? sender, PaintEventArgs e, string title)
        {
            Panel? panel = sender as Panel;
            if (panel == null) return;
            
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            
            Rectangle rect = new Rectangle(0, 0, panel.Width, panel.Height);
            
            // Perfect rounded corners - 8px radius
            using (GraphicsPath path = new GraphicsPath())
            {
                int radius = 8;
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();
                
                // Subtle gradient
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    rect, panel.BackColor, Color.FromArgb(panel.BackColor.R + 5, panel.BackColor.G + 5, panel.BackColor.B + 8), LinearGradientMode.Vertical))
                {
                    g.FillPath(brush, path);
                }
                
                // Perfect 1px border
                using (Pen borderPen = new Pen(Color.FromArgb(60, _accentColor), 1))
                {
                    g.DrawPath(borderPen, path);
                }
            }
            
            // Perfect title positioning
            using (SolidBrush titleBrush = new SolidBrush(_accentColor))
            {
                Font titleFont = new Font("Segoe UI", 11F, FontStyle.Bold);
                g.DrawString(title, titleFont, titleBrush, new DrawingPoint(16, 12));
            }
            
            // Perfect accent line - 2px thick, positioned at 32px from top
            using (Pen accentPen = new Pen(_accentColor, 2))
            {
                int lineWidth = (int)g.MeasureString(title, new Font("Segoe UI", 11F, FontStyle.Bold)).Width;
                g.DrawLine(accentPen, 16, 32, 16 + lineWidth, 32);
            }
        }
        
        private Panel CreateQuickActionsPanel()
        {
            Panel panel = new Panel();
            panel.Size = new Size(_contentPanel!.Width - 40, 120);
            panel.BackColor = _cardColor;
            panel.Paint += (s, e) => DrawEnhancedPanel(s, e, "Quick Actions");
            panel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            
            // Action buttons
            Button weaponsBtn = CreateActionButton("🔫", "Browse Weapons", new DrawingPoint(30, 50));
            Button crosshairBtn = CreateActionButton("⊕", "Crosshair Overlay", new DrawingPoint(200, 50));
            Button settingsBtn = CreateActionButton("⚙", "Settings", new DrawingPoint(370, 50));
            Button helpBtn = CreateActionButton("❓", "Help & Support", new DrawingPoint(540, 50));
            
            panel.Controls.AddRange(new Control[] { weaponsBtn, crosshairBtn, settingsBtn, helpBtn });
            return panel;
        }
        
        private Panel CreateRecentActivityPanel()
        {
            Panel panel = new Panel();
            panel.Size = new Size((_contentPanel!.Width - 60) / 2, 150);
            panel.BackColor = _cardColor;
            panel.Paint += (s, e) => DrawEnhancedPanel(s, e, "Recent Activity");
            panel.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            
            // Activity items
            Label activity1 = CreateActivityItem("Viewed Vandal skins", "2 minutes ago", new DrawingPoint(20, 50));
            Label activity2 = CreateActivityItem("Updated crosshair settings", "15 minutes ago", new DrawingPoint(20, 80));
            Label activity3 = CreateActivityItem("Browsed Phantom collection", "1 hour ago", new DrawingPoint(20, 110));
            
            panel.Controls.AddRange(new Control[] { activity1, activity2, activity3 });
            return panel;
        }
        
        private Panel CreateNewsPanel()
        {
            Panel panel = new Panel();
            panel.Size = new Size((_contentPanel!.Width - 60) / 2, 150);
            panel.BackColor = _cardColor;
            panel.Paint += (s, e) => DrawEnhancedPanel(s, e, "Latest Updates");
            panel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            
            // News items
            Label news1 = CreateNewsItem("New weapon skins added", "Episode 8 Act 2", new DrawingPoint(20, 50));
            Label news2 = CreateNewsItem("Crosshair improvements", "Better precision", new DrawingPoint(20, 80));
            Label news3 = CreateNewsItem("UI enhancements", "Dark theme refined", new DrawingPoint(20, 110));
            
            panel.Controls.AddRange(new Control[] { news1, news2, news3 });
            return panel;
        }
        
        private Button CreateActionButton(string icon, string text, Point location)
        {
            Button btn = new Button();
            btn.Size = new Size(140, 50);
            btn.Location = location;
            btn.BackColor = Color.FromArgb(35, 35, 50);
            btn.ForeColor = _textColor;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = _borderColor;
            btn.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
            btn.Text = $"{icon}\n{text}";
            btn.TextAlign = ContentAlignment.MiddleCenter;
            
            // Hover effects
            btn.MouseEnter += (s, e) => {
                btn.BackColor = Color.FromArgb(45, 45, 65);
                btn.FlatAppearance.BorderColor = _accentColor;
                PlayHoverSound();
            };
            btn.MouseLeave += (s, e) => {
                btn.BackColor = Color.FromArgb(35, 35, 50);
                btn.FlatAppearance.BorderColor = _borderColor;
            };
            
            btn.Click += (s, e) => {
                PlayClickSound();
                // Handle action based on text
                if (text.Contains("Weapons")) _selectedTab = 1;
                else if (text.Contains("Settings")) _selectedTab = 2;
                else if (text.Contains("Help")) _selectedTab = 3;
                
                if (_selectedTab != 0) {
                    UpdateActiveTab();
                    ShowContent(_selectedTab);
                }
            };
            
            return btn;
        }
        
        private Label CreateActivityItem(string action, string time, Point location)
        {
            Label label = new Label();
            label.Text = $"• {action}";
            label.Font = new Font("Segoe UI", 9F);
            label.ForeColor = _textColor;
            label.Location = location;
            label.AutoSize = true;
            
            Label timeLabel = new Label();
            timeLabel.Text = time;
            timeLabel.Font = new Font("Segoe UI", 8F);
            timeLabel.ForeColor = Color.FromArgb(120, 120, 120);
            timeLabel.Location = new DrawingPoint(location.X + 200, location.Y);
            timeLabel.AutoSize = true;
            
            return label;
        }
        
        private Label CreateNewsItem(string title, string subtitle, Point location)
        {
            Label label = new Label();
            label.Text = $"🔥 {title}";
            label.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            label.ForeColor = _accentColor;
            label.Location = location;
            label.AutoSize = true;
            
            Label subLabel = new Label();
            subLabel.Text = subtitle;
            subLabel.Font = new Font("Segoe UI", 8F);
            subLabel.ForeColor = Color.FromArgb(150, 150, 150);
            subLabel.Location = new DrawingPoint(location.X + 20, location.Y + 15);
            subLabel.AutoSize = true;
            
            return label;
        }
        
        private void DrawEnhancedPanel(object? sender, PaintEventArgs e, string title)
        {
            Panel? panel = sender as Panel;
            if (panel == null) return;
            
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            
            Rectangle rect = new Rectangle(0, 0, panel.Width, panel.Height);
            
            // Enhanced rounded rectangle with gradient
            using (GraphicsPath path = new GraphicsPath())
            {
                int radius = 12;
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();
                
                // Gradient background
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    rect, panel.BackColor, Color.FromArgb(panel.BackColor.R + 8, panel.BackColor.G + 8, panel.BackColor.B + 15), LinearGradientMode.Vertical))
                {
                    g.FillPath(brush, path);
                }
                
                // Border with subtle glow
                using (Pen borderPen = new Pen(Color.FromArgb(80, _accentColor), 1))
                {
                    g.DrawPath(borderPen, path);
                }
            }
            
            // Title
            using (SolidBrush titleBrush = new SolidBrush(_accentColor))
            {
                Font titleFont = new Font("Segoe UI", 12F, FontStyle.Bold);
                g.DrawString(title, titleFont, titleBrush, new DrawingPoint(20, 15));
            }
            
            // Accent line under title
            using (Pen accentPen = new Pen(_accentColor, 2))
            {
                g.DrawLine(accentPen, 20, 35, 20 + (int)g.MeasureString(title, new Font("Segoe UI", 12F, FontStyle.Bold)).Width, 35);
            }
        }
        
        private void InitializeSounds()
        {
            try
            {
                // Use absolute paths as specified by user
                string hoverSoundPath = @"C:\Users\dezni\Desktop\@ＶＴー Sωıft #project VALHUB v1.2\@ＶＴー Sωıft #project VALHUB v1.2\src\sounds\hover.wav";
                string clickSoundPath = @"C:\Users\dezni\Desktop\@ＶＴー Sωıft #project VALHUB v1.2\@ＶＴー Sωıft #project VALHUB v1.2\src\sounds\click.wav";
                
                // Debug: Log the paths being checked
                System.Diagnostics.Debug.WriteLine($"Looking for hover sound at: {hoverSoundPath}");
                System.Diagnostics.Debug.WriteLine($"Looking for click sound at: {clickSoundPath}");
                System.Diagnostics.Debug.WriteLine($"Hover file exists: {File.Exists(hoverSoundPath)}");
                System.Diagnostics.Debug.WriteLine($"Click file exists: {File.Exists(clickSoundPath)}");
                
                if (File.Exists(hoverSoundPath))
                {
                    _hoverSound = new SoundPlayer(hoverSoundPath);
                    _hoverSound.Load(); // Use synchronous load to ensure it's ready
                    System.Diagnostics.Debug.WriteLine("Custom hover sound loaded successfully");
                }
                else
                {
                    // Fallback to system sound
                    _hoverSound = null;
                    System.Diagnostics.Debug.WriteLine("Using system hover sound fallback");
                }
                
                if (File.Exists(clickSoundPath))
                {
                    _clickSound = new SoundPlayer(clickSoundPath);
                    _clickSound.Load(); // Use synchronous load to ensure it's ready
                    System.Diagnostics.Debug.WriteLine("Custom click sound loaded successfully");
                }
                else
                {
                    // Fallback to system sound
                    _clickSound = null;
                    System.Diagnostics.Debug.WriteLine("Using system click sound fallback");
                }
            }
            catch (Exception ex)
            {
                // Fallback to system sounds if custom sounds fail
                System.Diagnostics.Debug.WriteLine($"Sound loading error: {ex.Message}");
                _hoverSound = null;
                _clickSound = null;
            }
        }
        
        private void PlayHoverSound()
        {
            // Hover sounds removed per user request
        }

        private void PlayClickSound()
        {
            try
            {
                if (_clickSound != null)
                {
                    System.Diagnostics.Debug.WriteLine("Playing custom click sound");
                    _clickSound.Play();
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("Playing system click sound fallback");
                    SystemSounds.Beep.Play();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Click sound error: {ex.Message}");
            }
        }
        
        private void CreateFpsCounter()
        {
            // Create FPS counter label in bottom right
            _fpsLabel = new Label();
            _fpsLabel.Text = "FPS: 0";
            _fpsLabel.Font = new Font("Consolas", 10F, FontStyle.Bold);
            _fpsLabel.ForeColor = Color.FromArgb(0, 255, 100); // Bright green
            _fpsLabel.BackColor = Color.FromArgb(120, 0, 0, 0); // Semi-transparent dark background
            _fpsLabel.Size = new Size(80, 25);
            _fpsLabel.TextAlign = ContentAlignment.MiddleCenter;
            _fpsLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            
            // Position in bottom right corner
            _fpsLabel.Location = new DrawingPoint(this.ClientSize.Width - 90, this.ClientSize.Height - 35);
            
            // Style like ImGui overlay
            _fpsLabel.BorderStyle = BorderStyle.FixedSingle;
            _fpsLabel.FlatStyle = FlatStyle.Flat;
            
            // Add to form
            this.Controls.Add(_fpsLabel);
            _fpsLabel.BringToFront();
            
            // Create FPS update timer
            _fpsTimer = new System.Windows.Forms.Timer();
            _fpsTimer.Interval = 100; // Update every 100ms
            _fpsTimer.Tick += UpdateFpsCounter;
            _fpsTimer.Start();
            
            // Hook into form paint event to count frames
            this.Paint += (s, e) => _frameCount++;
        }
        
        private void UpdateFpsCounter(object? sender, EventArgs e)
        {
            if (_fpsLabel == null) return;
            
            var now = DateTime.Now;
            var elapsed = (now - _lastFpsUpdate).TotalSeconds;
            
            if (elapsed >= 1.0) // Update FPS display every second
            {
                var fps = (int)(_frameCount / elapsed);
                _fpsLabel.Text = $"FPS: {fps}";
                
                // Color coding based on FPS
                if (fps >= 60)
                    _fpsLabel.ForeColor = Color.FromArgb(0, 255, 100); // Green
                else if (fps >= 30)
                    _fpsLabel.ForeColor = Color.FromArgb(255, 255, 0); // Yellow
                else
                    _fpsLabel.ForeColor = Color.FromArgb(255, 100, 100); // Red
                
                _frameCount = 0;
                _lastFpsUpdate = now;
            }
            
            // Update position to stay in bottom right
            if (_fpsLabel.Parent != null)
            {
                _fpsLabel.Location = new DrawingPoint(
                    _fpsLabel.Parent.ClientSize.Width - 90,
                    _fpsLabel.Parent.ClientSize.Height - 35
                );
            }
        }

        
        private async void InitializeDiscordIntegration()
        {
            // Initialize Discord update timer
            _discordUpdateTimer = new System.Windows.Forms.Timer();
            _discordUpdateTimer.Interval = 120000; // Update every 2 minutes
            _discordUpdateTimer.Tick += async (s, e) => await UpdateDiscordInfo();
            
            // Load initial Discord server info
            await UpdateDiscordInfo();
            _discordUpdateTimer.Start();
        }
        
        private async Task UpdateDiscordInfo()
        {
            try
            {
                // Use the real Discord invite URL to fetch server data
                _discordServerInfo = await DiscordService.GetServerInfoAsync("https://discord.gg/YnbhjyhRD3");
            }
            catch (Exception)
            {
                // Fallback to mock data on error
                _discordServerInfo = null;
            }
        }
        
        private void CreateImGuiDiscordWidget(Panel parent)
        {
            if (_discordServerInfo == null)
            {
                // Create loading state with animated dots
                Panel loadingContainer = new Panel();
                loadingContainer.Size = new Size(280, 120);
                loadingContainer.Location = new DrawingPoint(0, 0);
                loadingContainer.BackColor = Color.FromArgb(47, 49, 54);
                loadingContainer.Paint += (s, e) => DrawDiscordContainer(e.Graphics, loadingContainer, true);
                
                Label loadingLabel = new Label();
                loadingLabel.Text = "🔄 Connecting to Discord...";
                loadingLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
                loadingLabel.ForeColor = Color.FromArgb(114, 137, 218);
                loadingLabel.Location = new DrawingPoint(60, 45);
                loadingLabel.AutoSize = true;
                loadingLabel.BackColor = Color.Transparent;
                loadingContainer.Controls.Add(loadingLabel);
                parent.Controls.Add(loadingContainer);
                return;
            }
            
            // Main Discord container with modern styling and animations
            Panel discordContainer = new Panel();
            discordContainer.Size = new Size(280, 120);
            discordContainer.Location = new DrawingPoint(0, 0);
            discordContainer.BackColor = Color.FromArgb(47, 49, 54);
            discordContainer.Paint += (s, e) => DrawDiscordContainer(e.Graphics, discordContainer, false);
            discordContainer.Cursor = Cursors.Hand;
            
            // Enhanced hover effects
            discordContainer.MouseEnter += (s, e) => {
                PlayHoverSound();
                StartHoverAnimation(discordContainer, true);
            };
            discordContainer.MouseLeave += (s, e) => {
                StartHoverAnimation(discordContainer, false);
            };
            discordContainer.Click += (s, e) => {
                PlayHoverSound();
                DiscordService.OpenDiscordInvite(_discordServerInfo.InstantInvite);
            };
            
            // Enhanced server icon with glow effect
            Panel serverIcon = new Panel();
            serverIcon.Size = new Size(48, 48);
            serverIcon.Location = new DrawingPoint(16, 20);
            serverIcon.BackColor = Color.Transparent;
            serverIcon.Paint += (s, e) => DrawEnhancedServerIcon(e.Graphics, serverIcon, _discordServerInfo.ServerIcon);
            
            // Enhanced server name with gradient text
            Label serverLabel = new Label();
            serverLabel.Text = _discordServerInfo.Name;
            serverLabel.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            serverLabel.ForeColor = Color.White;
            serverLabel.Location = new DrawingPoint(75, 18);
            serverLabel.Size = new Size(180, 22);
            serverLabel.BackColor = Color.Transparent;
            serverLabel.Paint += (s, e) => DrawGradientText(e.Graphics, serverLabel);
            
            // Enhanced online members with animated pulse
            Panel onlineIndicator = new Panel();
            onlineIndicator.Size = new Size(16, 16);
            onlineIndicator.Location = new DrawingPoint(75, 45);
            onlineIndicator.BackColor = Color.Transparent;
            onlineIndicator.Paint += (s, e) => DrawPulsingDot(e.Graphics, onlineIndicator, Color.FromArgb(67, 181, 129));
            
            Label onlineLabel = new Label();
            onlineLabel.Text = $"🟢 {_discordServerInfo.PresenceCount} online";
            onlineLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            onlineLabel.ForeColor = Color.FromArgb(67, 181, 129);
            onlineLabel.Location = new DrawingPoint(95, 43);
            onlineLabel.Size = new Size(100, 18);
            onlineLabel.BackColor = Color.Transparent;
            
            // Enhanced total members with icon
            Panel totalIndicator = new Panel();
            totalIndicator.Size = new Size(16, 16);
            totalIndicator.Location = new DrawingPoint(75, 68);
            totalIndicator.BackColor = Color.Transparent;
            totalIndicator.Paint += (s, e) => DrawMemberIcon(e.Graphics, totalIndicator);
            
            Label totalLabel = new Label();
            totalLabel.Text = $"👥 {_discordServerInfo.Members?.Length ?? 0} members";
            totalLabel.Font = new Font("Segoe UI", 9F);
            totalLabel.ForeColor = Color.FromArgb(185, 187, 190);
            totalLabel.Location = new DrawingPoint(95, 66);
            totalLabel.Size = new Size(100, 18);
            totalLabel.BackColor = Color.Transparent;
            
            // Enhanced join button with gradient and glow
            Button joinButton = new Button();
            joinButton.Text = "🚀 JOIN SERVER";
            joinButton.Size = new Size(120, 32);
            joinButton.Location = new DrawingPoint(140, 82);
            joinButton.BackColor = Color.FromArgb(114, 137, 218);
            joinButton.ForeColor = Color.White;
            joinButton.FlatStyle = FlatStyle.Flat;
            joinButton.FlatAppearance.BorderSize = 0;
            joinButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            joinButton.Cursor = Cursors.Hand;
            joinButton.Paint += (s, e) => DrawEnhancedButton(e.Graphics, joinButton);
            
            // Enhanced button hover effects
            joinButton.MouseEnter += (s, e) => {
                joinButton.BackColor = Color.FromArgb(103, 123, 196);
                PlayHoverSound();
            };
            joinButton.MouseLeave += (s, e) => {
                joinButton.BackColor = Color.FromArgb(114, 137, 218);
            };
            joinButton.Click += (s, e) => {
                PlayHoverSound();
                DiscordService.OpenDiscordInvite(_discordServerInfo.InstantInvite);
            };
            
            discordContainer.Controls.AddRange(new Control[] { 
                serverIcon, serverLabel, onlineIndicator, onlineLabel, totalIndicator, totalLabel, joinButton 
            });
            
            parent.Controls.Add(discordContainer);
        }
        
        private void DrawModernDiscordWidget(Graphics g, Panel container)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            
            Rectangle rect = new Rectangle(0, 0, container.Width, container.Height);
            
            // Draw rounded rectangle background
            using (GraphicsPath path = new GraphicsPath())
            {
                int radius = 8;
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();
                
                // Background with subtle gradient
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    rect, Color.FromArgb(54, 57, 63), Color.FromArgb(47, 49, 54), LinearGradientMode.Vertical))
                {
                    g.FillPath(brush, path);
                }
                
                // Subtle border
                using (Pen borderPen = new Pen(Color.FromArgb(32, 34, 37), 1))
                {
                    g.DrawPath(borderPen, path);
                }
            }
        }
        
        // New enhanced drawing methods
        private void DrawDiscordContainer(Graphics g, Panel container, bool isLoading)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, container.Width, container.Height);
            
            using (GraphicsPath path = new GraphicsPath())
            {
                int radius = 12;
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();
                
                // Enhanced gradient background
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    rect, Color.FromArgb(47, 49, 54), Color.FromArgb(32, 34, 37), LinearGradientMode.Vertical))
                {
                    g.FillPath(brush, path);
                }
                
                // Glowing border effect
                using (Pen glowPen = new Pen(Color.FromArgb(114, 137, 218), 2))
                {
                    g.DrawPath(glowPen, path);
                }
                
                // Inner shadow effect
                using (Pen shadowPen = new Pen(Color.FromArgb(20, 0, 0, 0), 1))
                {
                    Rectangle innerRect = new Rectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);
                    using (GraphicsPath innerPath = new GraphicsPath())
                    {
                        innerPath.AddArc(innerRect.X, innerRect.Y, radius - 1, radius - 1, 180, 90);
                        innerPath.AddArc(innerRect.Right - radius + 1, innerRect.Y, radius - 1, radius - 1, 270, 90);
                        innerPath.AddArc(innerRect.Right - radius + 1, innerRect.Bottom - radius + 1, radius - 1, radius - 1, 0, 90);
                        innerPath.AddArc(innerRect.X, innerRect.Bottom - radius + 1, radius - 1, radius - 1, 90, 90);
                        innerPath.CloseFigure();
                        g.DrawPath(shadowPen, innerPath);
                    }
                }
            }
        }
        
        private void DrawEnhancedServerIcon(Graphics g, Panel panel, Image serverIcon = null)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int centerX = panel.Width / 2;
            int centerY = panel.Height / 2;
            int size = Math.Min(panel.Width, panel.Height) - 8;
            
            // Glow effect
            using (GraphicsPath glowPath = new GraphicsPath())
            {
                Rectangle glowRect = new Rectangle(centerX - size/2 - 4, centerY - size/2 - 4, size + 8, size + 8);
                glowPath.AddEllipse(glowRect);
                
                using (PathGradientBrush glowBrush = new PathGradientBrush(glowPath))
                {
                    glowBrush.CenterColor = Color.FromArgb(50, 114, 137, 218);
                    glowBrush.SurroundColors = new[] { Color.Transparent };
                    g.FillPath(glowBrush, glowPath);
                }
            }
            
            if (serverIcon != null)
            {
                // Draw the actual Discord server icon with enhanced styling
                Rectangle iconRect = new Rectangle(centerX - size/2, centerY - size/2, size, size);
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddEllipse(iconRect);
                    g.SetClip(path);
                    g.DrawImage(serverIcon, iconRect);
                    g.ResetClip();
                    
                    // Enhanced border with gradient
                    using (Pen borderPen = new Pen(Color.FromArgb(114, 137, 218), 3))
                    {
                        g.DrawEllipse(borderPen, iconRect);
                    }
                }
            }
            else
            {
                // Enhanced fallback with gradient
                Rectangle iconRect = new Rectangle(centerX - size/2, centerY - size/2, size, size);
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddEllipse(iconRect);
                    
                    using (LinearGradientBrush brush = new LinearGradientBrush(
                        iconRect, Color.FromArgb(114, 137, 218), Color.FromArgb(88, 101, 242), LinearGradientMode.Vertical))
                    {
                        g.FillPath(brush, path);
                    }
                    
                    // Enhanced border
                    using (Pen borderPen = new Pen(Color.FromArgb(200, 255, 255, 255), 2))
                    {
                        g.DrawEllipse(borderPen, iconRect);
                    }
                }
                
                // Draw server initial with shadow
                string initial = _discordServerInfo?.Name?.Substring(0, 1).ToUpper() ?? "S";
                using (Font font = new Font("Segoe UI", 16F, FontStyle.Bold))
                {
                    SizeF textSize = g.MeasureString(initial, font);
                    PointF textPos = new PointF(centerX - textSize.Width / 2, centerY - textSize.Height / 2);
                    
                    // Text shadow
                    using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(100, 0, 0, 0)))
                    {
                        g.DrawString(initial, font, shadowBrush, textPos.X + 1, textPos.Y + 1);
                    }
                    
                    // Main text
                    using (SolidBrush textBrush = new SolidBrush(Color.White))
                    {
                        g.DrawString(initial, font, textBrush, textPos);
                    }
                }
            }
        }
        
        private void DrawGradientText(Graphics g, Label label)
        {
            // This will be handled by the label's default rendering with enhanced font
        }
        
        private void DrawPulsingDot(Graphics g, Panel panel, Color dotColor)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int centerX = panel.Width / 2;
            int centerY = panel.Height / 2;
            
            // Pulsing glow effect
            for (int i = 3; i >= 0; i--)
            {
                int alpha = 60 - (i * 15);
                using (SolidBrush glowBrush = new SolidBrush(Color.FromArgb(alpha, dotColor)))
                {
                    int glowSize = 8 + (i * 2);
                    g.FillEllipse(glowBrush, centerX - glowSize/2, centerY - glowSize/2, glowSize, glowSize);
                }
            }
            
            // Main dot
            using (SolidBrush brush = new SolidBrush(dotColor))
            {
                g.FillEllipse(brush, centerX - 4, centerY - 4, 8, 8);
            }
        }
        
        private void DrawMemberIcon(Graphics g, Panel panel)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int centerX = panel.Width / 2;
            int centerY = panel.Height / 2;
            
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(185, 187, 190)))
            {
                // Simple member icon representation
                g.FillEllipse(brush, centerX - 3, centerY - 5, 6, 6); // Head
                g.FillEllipse(brush, centerX - 4, centerY + 1, 8, 6); // Body
            }
        }
        
        private void DrawEnhancedButton(Graphics g, Button button)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, button.Width, button.Height);
            
            using (GraphicsPath path = new GraphicsPath())
            {
                int radius = 8;
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();
                
                // Gradient background
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    rect, Color.FromArgb(114, 137, 218), Color.FromArgb(88, 101, 242), LinearGradientMode.Vertical))
                {
                    g.FillPath(brush, path);
                }
                
                // Subtle glow
                using (Pen glowPen = new Pen(Color.FromArgb(50, 255, 255, 255), 1))
                {
                    g.DrawPath(glowPen, path);
                }
            }
        }
        
        private void StartHoverAnimation(Control control, bool isEntering)
        {
            // Simple hover effect - could be enhanced with actual animation timers
            if (isEntering)
            {
                control.BackColor = Color.FromArgb(54, 57, 63);
            }
            else
            {
                control.BackColor = Color.FromArgb(47, 49, 54);
            }
            control.Invalidate();
        }
        
        private void DrawRoundedButton(Graphics g, Button button)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            
            Rectangle rect = new Rectangle(0, 0, button.Width, button.Height);
            
            using (GraphicsPath path = new GraphicsPath())
            {
                int radius = 4;
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();
                
                using (SolidBrush brush = new SolidBrush(button.BackColor))
                {
                    g.FillPath(brush, path);
                }
            }
            
            // Draw button text manually
            using (SolidBrush textBrush = new SolidBrush(button.ForeColor))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(button.Text, button.Font, textBrush, rect, sf);
            }
        }
        
        private void DrawEnhancedImGuiPanel(Graphics g, Panel panel)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, panel.Width, panel.Height);
            
            using (GraphicsPath path = new GraphicsPath())
            {
                int radius = 8;
                path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                path.CloseFigure();
                
                // Enhanced gradient background
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    rect, Color.FromArgb(32, 34, 37), Color.FromArgb(25, 25, 35), LinearGradientMode.Vertical))
                {
                    g.FillPath(brush, path);
                }
                
                // Subtle accent border
                using (Pen borderPen = new Pen(Color.FromArgb(60, _accentColor), 1))
                {
                    g.DrawPath(borderPen, path);
                }
                
                // Inner highlight
                using (Pen highlightPen = new Pen(Color.FromArgb(20, 255, 255, 255), 1))
                {
                    Rectangle innerRect = new Rectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);
                    using (GraphicsPath innerPath = new GraphicsPath())
                    {
                        innerPath.AddArc(innerRect.X, innerRect.Y, radius - 1, radius - 1, 180, 90);
                        innerPath.AddArc(innerRect.Right - radius + 1, innerRect.Y, radius - 1, radius - 1, 270, 90);
                        innerPath.AddArc(innerRect.Right - radius + 1, innerRect.Bottom - radius + 1, radius - 1, radius - 1, 0, 90);
                        innerPath.AddArc(innerRect.X, innerRect.Bottom - radius + 1, radius - 1, radius - 1, 90, 90);
                        innerPath.CloseFigure();
                        g.DrawPath(highlightPen, innerPath);
                    }
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hoverSound?.Dispose();
                _clickSound?.Dispose();
                _fpsTimer?.Stop();
                _fpsTimer?.Dispose();
                _discordUpdateTimer?.Stop();
                _discordUpdateTimer?.Dispose();
            }
            
            base.Dispose(disposing);
        }
    }
}
