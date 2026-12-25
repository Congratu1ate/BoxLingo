using System.ComponentModel;
using System.Drawing.Drawing2D;
using BoxLingo.App;
using BoxLingo.Config;
using BoxLingo.Hotkeys;

namespace BoxLingo.Settings;

public sealed class SettingsForm : Form
{
    private static readonly Color PageBack = Color.FromArgb(243, 246, 251);
    private static readonly Color BrandNavy = Color.FromArgb(11, 16, 38);
    private static readonly Color BrandBlue = Color.FromArgb(36, 107, 222);
    private static readonly Color BrandBlueHover = Color.FromArgb(52, 122, 235);
    private static readonly Color BrandBluePress = Color.FromArgb(28, 92, 196);
    private static readonly Color TextPrimary = Color.FromArgb(22, 31, 51);
    private static readonly Color TextSecondary = Color.FromArgb(112, 124, 148);
    private static readonly Color CardBorder = Color.FromArgb(226, 232, 241);
    private static readonly Color FieldBorder = Color.FromArgb(204, 214, 230);
    private static readonly Color SoftBlue = Color.FromArgb(232, 240, 255);

    private static readonly Font SectionFont = new("Microsoft YaHei UI", 11.5f, FontStyle.Bold);
    private static readonly Font SubTitleFont = new("Microsoft YaHei UI", 10f, FontStyle.Bold);
    private static readonly Font BodyFont = new("Microsoft YaHei UI", 9.5f);
    private static readonly Font DescFont = new("Microsoft YaHei UI", 8.75f);

    private readonly AppConfig _config;
    private readonly Func<Hotkey, bool> _isHotkeyAvailable;

    private readonly TextBox _hotkeyBox;
    private readonly ComboBox _providerBox;
    private readonly TextBox _appIdBox;
    private readonly TextBox _apiKeyBox;
    private readonly ToggleSwitch _autoStartSwitch;
    private readonly PillButton _captureButton;
    private readonly PillButton _saveButton;
    private readonly PillButton _cancelButton;
    private bool _capturing;

    public SettingsForm(AppConfig config, Func<Hotkey, bool> isHotkeyAvailable)
    {
        _config = config;
        _isHotkeyAvailable = isHotkeyAvailable;

        Icon = AppIcon.Shared;
        Text = "框译 · 设置";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        KeyPreview = true;
        BackColor = PageBack;
        DoubleBuffered = true;
        Font = BodyFont;

        // ------- 头部品牌区 -------
        var header = new HeaderPanel(GetVersionText())
        {
            Location = new Point(0, 0),
            Size = new Size(560, 104),
        };
        Controls.Add(header);

        // ------- 卡片 1：快捷键 -------
        var hotkeyCard = new CardPanel { Location = new Point(20, 124), Size = new Size(520, 128) };
        hotkeyCard.Controls.Add(MakeSectionTitle("截屏快捷键", 20, 14));
        hotkeyCard.Controls.Add(MakeDescription("按下快捷键后框选屏幕区域；点击「捕获」可录制新的组合键。", 20, 44));

        var hotkeyInput = new RoundedInput { Location = new Point(20, 68), Size = new Size(340, 36) };
        hotkeyInput.Field.Text = config.Hotkey;
        hotkeyInput.Field.PlaceholderText = "例如 Ctrl+Alt+T";
        _hotkeyBox = hotkeyInput.Field;
        hotkeyCard.Controls.Add(hotkeyInput);

        _captureButton = new PillButton
        {
            Text = "捕获",
            Location = new Point(372, 68),
            Size = new Size(108, 36),
            FillColor = Color.White,
            HoverColor = SoftBlue,
            PressColor = Color.FromArgb(217, 230, 252),
            TextColor = BrandBlue,
            BorderColor = Color.FromArgb(181, 204, 240),
            Radius = 8,
        };
        _captureButton.Click += (_, _) => StartCapture();
        hotkeyCard.Controls.Add(_captureButton);
        Controls.Add(hotkeyCard);

        // ------- 卡片 2：翻译服务 -------
        var transCard = new CardPanel { Location = new Point(20, 266), Size = new Size(520, 244) };
        transCard.Controls.Add(MakeSectionTitle("翻译服务", 20, 14));
        transCard.Controls.Add(MakeDescription("选择翻译接口并填写应用凭据（仅保存在本机，密钥会加密存储）。", 20, 44));

        transCard.Controls.Add(MakeFieldLabel("翻译接口", 20, 80));
        var providerHost = new RoundedHost { Location = new Point(110, 70), Size = new Size(390, 36) };
        _providerBox = new ComboBox
        {
            Location = new Point(10, (36 - 24) / 2),
            Width = 370,
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            Font = BodyFont,
            BackColor = Color.White,
            ForeColor = TextPrimary,
        };
        _providerBox.Items.Add("有道翻译");
        _providerBox.Items.Add("百度翻译");
        _providerBox.SelectedIndex = config.TranslationProvider == "baidu" ? 1 : 0;
        _providerBox.Location = new Point(10, Math.Max(1, (36 - _providerBox.Height) / 2));
        providerHost.Controls.Add(_providerBox);
        transCard.Controls.Add(providerHost);

        transCard.Controls.Add(MakeFieldLabel("APP Key", 20, 118));
        var appIdInput = new RoundedInput { Location = new Point(110, 110), Size = new Size(390, 36) };
        appIdInput.Field.Text = config.TranslationAppId;
        appIdInput.Field.PlaceholderText = "应用 ID / 应用 Key";
        _appIdBox = appIdInput.Field;
        transCard.Controls.Add(appIdInput);

        transCard.Controls.Add(MakeFieldLabel("密钥", 20, 162));
        var apiKeyInput = new RoundedInput { Location = new Point(110, 154), Size = new Size(390, 36) };
        apiKeyInput.Field.Text = config.TranslationApiKey;
        apiKeyInput.Field.UseSystemPasswordChar = true;
        apiKeyInput.Field.PlaceholderText = "应用密钥";
        _apiKeyBox = apiKeyInput.Field;
        transCard.Controls.Add(apiKeyInput);

        transCard.Controls.Add(MakeDescription("有道智云：ai.youdao.com → 自然语言翻译服务 → 应用 ID 与应用密钥", 20, 202));
        Controls.Add(transCard);

        // ------- 卡片 3：开机自启 -------
        var startupCard = new CardPanel { Location = new Point(20, 524), Size = new Size(520, 92) };
        _autoStartSwitch = new ToggleSwitch
        {
            Location = new Point(20, 34),
            Size = new Size(46, 26),
            Checked = config.AutoStart,
        };
        startupCard.Controls.Add(_autoStartSwitch);
        startupCard.Controls.Add(new Label
        {
            Text = "开机自启",
            AutoSize = true,
            Location = new Point(80, 20),
            Font = SubTitleFont,
            ForeColor = TextPrimary,
            BackColor = Color.White,
        });
        startupCard.Controls.Add(MakeDescription("登录 Windows 后自动启动框译。", 80, 46));
        Controls.Add(startupCard);

        // ------- 底部按钮 -------
        _saveButton = new PillButton
        {
            Text = "保存",
            Location = new Point(430, 638),
            Size = new Size(110, 40),
            FillColor = BrandBlue,
            HoverColor = BrandBlueHover,
            PressColor = BrandBluePress,
            TextColor = Color.White,
            Radius = 10,
            Font = SubTitleFont,
        };
        _saveButton.Click += (_, _) => OnSave();
        Controls.Add(_saveButton);

        _cancelButton = new PillButton
        {
            Text = "取消",
            Location = new Point(326, 638),
            Size = new Size(92, 40),
            FillColor = Color.White,
            HoverColor = Color.FromArgb(238, 243, 252),
            PressColor = Color.FromArgb(226, 234, 248),
            TextColor = TextPrimary,
            BorderColor = FieldBorder,
            Radius = 10,
            Font = SubTitleFont,
            DialogResult = DialogResult.Cancel,
        };
        Controls.Add(_cancelButton);

        AcceptButton = _saveButton;
        CancelButton = _cancelButton;

        ClientSize = new Size(560, 700);
        if (DeviceDpi != 96)
            Scale(new SizeF(DeviceDpi / 96f, DeviceDpi / 96f));
    }

    private static string GetVersionText()
    {
        var v = typeof(SettingsForm).Assembly.GetName().Version;
        return v is null ? "" : $"v{v.Major}.{v.Minor}.{v.Build}";
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _hotkeyBox.Select(0, 0);
    }

    private static Label MakeSectionTitle(string text, int x, int y) => new()
    {
        Text = text,
        AutoSize = true,
        Location = new Point(x, y),
        Font = SectionFont,
        ForeColor = TextPrimary,
        BackColor = Color.White,
    };

    private static Label MakeDescription(string text, int x, int y) => new()
    {
        Text = text,
        AutoSize = true,
        Location = new Point(x, y),
        Font = DescFont,
        ForeColor = TextSecondary,
        BackColor = Color.White,
    };

    private static Label MakeFieldLabel(string text, int x, int y) => new()
    {
        Text = text,
        AutoSize = true,
        Location = new Point(x, y),
        Font = BodyFont,
        ForeColor = Color.FromArgb(63, 78, 104),
        BackColor = Color.White,
    };

    private static GraphicsPath RoundedRect(Rectangle rect, int radius)
    {
        var path = new GraphicsPath();
        if (radius <= 0 || rect.Width <= 0 || rect.Height <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

        var d = radius * 2;
        if (d > rect.Width) d = rect.Width;
        if (d > rect.Height) d = rect.Height;

        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // ---------- 行为 ----------

    private void StartCapture()
    {
        _capturing = true;
        _captureButton.Text = "请按组合键…";
        Focus();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_capturing)
        {
            if (keyData == Keys.Escape)
            {
                _capturing = false;
                _captureButton.Text = "捕获";
                return true;
            }

            var key = keyData & Keys.KeyCode;
            if (key != Keys.None &&
                key is not (Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin))
            {
                var hotkey = new Hotkey(ToModifiers(keyData & Keys.Modifiers), key);
                _hotkeyBox.Text = hotkey.ToString();
                _capturing = false;
                _captureButton.Text = "捕获";
                return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private static HotkeyModifiers ToModifiers(Keys modifiers)
    {
        var result = HotkeyModifiers.None;
        if ((modifiers & Keys.Control) == Keys.Control) result |= HotkeyModifiers.Control;
        if ((modifiers & Keys.Shift) == Keys.Shift) result |= HotkeyModifiers.Shift;
        if ((modifiers & Keys.Alt) == Keys.Alt) result |= HotkeyModifiers.Alt;
        return result;
    }

    private void OnSave()
    {
        if (!Hotkey.TryParse(_hotkeyBox.Text, out var hotkey))
        {
            MessageBox.Show("快捷键格式无效，请使用类似 Ctrl+Alt+T 的格式。", "框译", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var isCurrent = Hotkey.TryParse(_config.Hotkey, out var current) && current == hotkey;
        if (!isCurrent && !_isHotkeyAvailable(hotkey))
        {
            MessageBox.Show($"快捷键 {hotkey} 已被其它程序占用，请更换。", "框译", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _config.Hotkey = hotkey.ToString();
        _config.TranslationProvider = _providerBox.SelectedIndex == 1 ? "baidu" : "youdao";
        _config.TranslationAppId = _appIdBox.Text.Trim();
        _config.TranslationApiKey = _apiKeyBox.Text.Trim();
        _config.AutoStart = _autoStartSwitch.Checked;

        DialogResult = DialogResult.OK;
        Close();
    }

    // ---------- 自定义控件 ----------

    private sealed class HeaderPanel : Panel
    {
        private readonly string _version;

        public HeaderPanel(string version)
        {
            _version = version;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var brush = new LinearGradientBrush(
                new Rectangle(0, 0, Width, Height),
                BrandNavy,
                Color.FromArgb(26, 72, 150),
                12f);
            g.FillRectangle(brush, ClientRectangle);

            // 装饰性光晕
            using (var glow = new SolidBrush(Color.FromArgb(40, 0, 217, 139)))
                g.FillEllipse(glow, Width - 170, -80, 230, 230);
            using (var glow2 = new SolidBrush(Color.FromArgb(50, 36, 107, 222)))
                g.FillEllipse(glow2, Width - 320, Height - 90, 260, 200);

            var s = DeviceDpi / 96f;
            var iconSize = (int)Math.Round(48 * s);
            using (var sized = new Icon(AppIcon.Shared, new Size(iconSize, iconSize)))
            using (var bmp = sized.ToBitmap())
                g.DrawImage(bmp, new Rectangle((int)Math.Round(22 * s), (int)Math.Round(27 * s), iconSize, iconSize));

            using var titleFont = new Font("Microsoft YaHei UI", 17f, FontStyle.Bold);
            using var subFont = new Font("Microsoft YaHei UI", 9.5f);
            TextRenderer.DrawText(g, "框译 · 设置", titleFont,
                new Point((int)Math.Round(88 * s), (int)Math.Round(20 * s)), Color.White, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "BoxLingo · 截屏翻译", subFont,
                new Point((int)Math.Round(90 * s), (int)Math.Round(60 * s)), Color.FromArgb(156, 183, 232), TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, _version, subFont,
                new Rectangle(0, (int)Math.Round(28 * s), Width - (int)Math.Round(24 * s), (int)Math.Round(24 * s)),
                Color.FromArgb(156, 183, 232), TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    private sealed class CardPanel : Panel
    {
        public CardPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(PageBack);

            var radius = (int)Math.Round(12 * DeviceDpi / 96f);
            using var path = RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), radius);
            using var brush = new SolidBrush(Color.White);
            e.Graphics.FillPath(brush, path);
            using var pen = new Pen(CardBorder, 1f);
            e.Graphics.DrawPath(pen, path);
        }
    }

    private sealed class RoundedInput : Panel
    {
        public TextBox Field { get; }

        public RoundedInput()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            Padding = new Padding(10, 7, 10, 7);

            Field = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ForeColor = TextPrimary,
                Dock = DockStyle.Fill,
                Font = new Font("Microsoft YaHei UI", 10f),
            };
            Field.GotFocus += (_, _) => Invalidate();
            Field.LostFocus += (_, _) => Invalidate();
            Controls.Add(Field);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Color.White);
            var radius = (int)Math.Round(8 * DeviceDpi / 96f);
            using var path = RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), radius);
            using var brush = new SolidBrush(Color.White);
            e.Graphics.FillPath(brush, path);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var radius = (int)Math.Round(8 * DeviceDpi / 96f);
            using var path = RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), radius);
            using var pen = new Pen(Field.Focused ? BrandBlue : FieldBorder, Field.Focused ? 1.6f : 1f);
            e.Graphics.DrawPath(pen, path);
        }
    }

    private sealed class RoundedHost : Panel
    {
        public RoundedHost()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Color.White);
            var radius = (int)Math.Round(8 * DeviceDpi / 96f);
            using var path = RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), radius);
            using var brush = new SolidBrush(Color.White);
            e.Graphics.FillPath(brush, path);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var radius = (int)Math.Round(8 * DeviceDpi / 96f);
            using var path = RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), radius);
            using var pen = new Pen(FieldBorder, 1f);
            e.Graphics.DrawPath(pen, path);
        }
    }

    private sealed class PillButton : Button
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color FillColor { get; set; } = Color.White;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color HoverColor { get; set; } = Color.White;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color PressColor { get; set; } = Color.White;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color TextColor { get; set; } = Color.Black;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color BorderColor { get; set; } = Color.Transparent;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Radius { get; set; } = 10;

        private bool _hover;
        private bool _press;

        public PillButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            UseVisualStyleBackColor = false;
            TabStop = true;

            MouseEnter += (_, _) => { _hover = true; Invalidate(); };
            MouseLeave += (_, _) => { _hover = false; _press = false; Invalidate(); };
            MouseDown += (_, _) => { _press = true; Invalidate(); };
            MouseUp += (_, _) => { _press = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            var g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? PageBack);

            var radius = (int)Math.Round(Radius * DeviceDpi / 96f);
            using var path = RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), radius);
            using (var brush = new SolidBrush(_press ? PressColor : _hover ? HoverColor : FillColor))
                g.FillPath(brush, path);

            if (BorderColor.A > 0)
            {
                using var pen = new Pen(BorderColor, 1f);
                g.DrawPath(pen, path);
            }

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    private sealed class ToggleSwitch : Control
    {
        private bool _checked;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Checked
        {
            get => _checked;
            set { _checked = value; Invalidate(); }
        }

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(46, 26);
            TabStop = true;
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                Checked = !Checked;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Color.White);

            var track = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = RoundedRect(track, track.Height / 2))
            using (var brush = new SolidBrush(_checked ? BrandBlue : Color.FromArgb(184, 196, 214)))
                g.FillPath(brush, path);

            var d = Height - 4;
            var knob = new Rectangle(_checked ? Width - d - 2 : 2, 2, d, d);
            using var knobBrush = new SolidBrush(Color.White);
            g.FillEllipse(knobBrush, knob);
        }
    }
}
