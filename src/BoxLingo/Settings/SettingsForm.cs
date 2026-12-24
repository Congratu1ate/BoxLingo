using BoxLingo.Config;
using BoxLingo.Hotkeys;
using BoxLingo.App;

namespace BoxLingo.Settings;

public sealed class SettingsForm : Form
{
    private readonly AppConfig _config;
    private readonly Func<Hotkey, bool> _isHotkeyAvailable;

    private readonly TextBox _hotkeyBox;
    private readonly ComboBox _providerBox;
    private readonly TextBox _appIdBox;
    private readonly TextBox _apiKeyBox;
    private readonly CheckBox _autoStartBox;
    private readonly Button _captureButton;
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
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;
        ClientSize = new Size(460, 280);

        _hotkeyBox = new TextBox { Text = config.Hotkey, Width = 200 };
        _captureButton = new Button { Text = "捕获", AutoSize = true };
        _captureButton.Click += (_, _) => StartCapture();

        var hotkeyPanel = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        hotkeyPanel.Controls.Add(_hotkeyBox);
        hotkeyPanel.Controls.Add(_captureButton);

        _providerBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280 };
        _providerBox.Items.Add("有道翻译");
        _providerBox.Items.Add("百度翻译");
        _providerBox.SelectedIndex = config.TranslationProvider == "baidu" ? 1 : 0;

        _appIdBox = new TextBox { Text = config.TranslationAppId, Width = 280 };
        _apiKeyBox = new TextBox { Text = config.TranslationApiKey, Width = 280, UseSystemPasswordChar = true };
        _autoStartBox = new CheckBox { Text = "开机自启", Checked = config.AutoStart, AutoSize = true };

        var ok = new Button { Text = "保存", AutoSize = true };
        ok.Click += (_, _) => OnSave();
        var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel, AutoSize = true };

        var buttonPanel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        buttonPanel.Controls.Add(ok);
        buttonPanel.Controls.Add(cancel);

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12),
            ColumnCount = 2,
            RowCount = 6,
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        for (var i = 0; i < 6; i++)
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        AddRow(table, 0, "快捷键", hotkeyPanel);
        AddRow(table, 1, "翻译接口", _providerBox);
        AddRow(table, 2, "APP Key", _appIdBox);
        AddRow(table, 3, "密钥", _apiKeyBox);
        AddRow(table, 4, "启动", _autoStartBox);
        table.Controls.Add(buttonPanel, 1, 5);

        Controls.Add(table);
    }

    private static void AddRow(TableLayoutPanel table, int row, string label, Control control)
    {
        table.Controls.Add(
            new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 12, 6) },
            0, row);
        table.Controls.Add(control, 1, row);
    }

    private void StartCapture()
    {
        _capturing = true;
        _captureButton.Text = "请按下组合键…";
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
        _config.AutoStart = _autoStartBox.Checked;

        DialogResult = DialogResult.OK;
        Close();
    }
}
