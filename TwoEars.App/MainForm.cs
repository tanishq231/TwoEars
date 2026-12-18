using TwoEars.Core;
using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;

namespace TwoEars.App;

internal sealed class MainForm : Form
{
    private static readonly Color PageColor = Color.FromArgb(247, 248, 250);
    private static readonly Color HeaderColor = Color.FromArgb(23, 43, 77);
    private static readonly Color AccentColor = Color.FromArgb(12, 102, 228);
    private static readonly Color MutedColor = Color.FromArgb(80, 95, 121);
    private static readonly Color BorderColor = Color.FromArgb(223, 225, 230);
    private static readonly Color SuccessColor = Color.FromArgb(0, 102, 68);

    private readonly IAudioDeviceCatalog _deviceCatalog;
    private readonly IAudioRelay _relay;
    private readonly AudioVolumeLevels _volumeLevels = new();
    private readonly Icon _windowIcon;
    private readonly ComboBox _sourcePicker = new();
    private readonly Label _sourceState = new();
    private readonly TrackBar _sourceVolume = new() { Minimum = 0, Maximum = 100, TickFrequency = 25, SmallChange = 5, LargeChange = 10 };
    private readonly Label _sourceVolumeValue = new();
    private readonly ComboBox _destinationPicker = new();
    private readonly Label _destinationState = new();
    private readonly TrackBar _destinationVolume = new() { Minimum = 0, Maximum = 100, Value = 100, TickFrequency = 25, SmallChange = 5, LargeChange = 10 };
    private readonly Label _destinationVolumeValue = new();
    private readonly Label _status = new();
    private readonly Button _refreshButton = new();
    private readonly Button _startButton = new();
    private readonly Button _stopButton = new();
    private readonly ToolTip _toolTip = new();

    private IReadOnlyList<AudioOutputDevice> _devices = Array.Empty<AudioOutputDevice>();
    private bool _running;
    private bool _busy;
    private bool _updatingPickers;
    private bool _updatingSourceVolume;
    private bool _windowsOutputRerouted;

    public MainForm(IAudioDeviceCatalog deviceCatalog, IAudioRelay relay)
    {
        _deviceCatalog = deviceCatalog;
        _relay = relay;
        _windowIcon = TwoEarsLogo.CreateWindowIcon();

        Text = "TwoEars";
        Icon = _windowIcon;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(820, 570);
        ClientSize = new Size(1000, 660);
        Font = new Font("Segoe UI", 10F);
        BackColor = PageColor;

        BuildLayout();
        _relay.Faulted += OnRelayFaulted;
        Shown += async (_, _) => await RefreshDevicesAsync();
        FormClosed += (_, _) =>
        {
            try { _relay.Dispose(); }
            catch { }
            finally
            {
                _toolTip.Dispose();
                _windowIcon.Dispose();
            }
        };
    }

    private void BuildLayout()
    {
        var page = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            ColumnCount = 1,
            RowCount = 4,
            BackColor = PageColor
        };
        page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 116));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));

        page.Controls.Add(BuildHeader(), 0, 0);
        var devices = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(0, 22, 0, 20),
            BackColor = PageColor
        };
        devices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        devices.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 62));
        devices.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        devices.Controls.Add(BuildSourceCard(), 0, 0);
        devices.Controls.Add(new Label
        {
            Text = "→", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 22F), ForeColor = MutedColor
        }, 1, 0);
        devices.Controls.Add(BuildDestinationCard(), 2, 0);
        page.Controls.Add(devices, 0, 1);

        var actionRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(0, 8, 0, 8)
        };
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _startButton.Text = "Start audio";
        _startButton.Dock = DockStyle.Fill;
        _startButton.Margin = new Padding(0, 0, 10, 0);
        _startButton.BackColor = AccentColor;
        _startButton.ForeColor = Color.White;
        _startButton.FlatStyle = FlatStyle.Flat;
        _startButton.FlatAppearance.BorderColor = AccentColor;
        _startButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(34, 88, 148);
        _startButton.Click += async (_, _) => await StartAsync();

        _stopButton.Text = "Stop audio";
        _stopButton.Dock = DockStyle.Fill;
        _stopButton.Margin = new Padding(0, 0, 10, 0);
        _stopButton.FlatStyle = FlatStyle.Flat;
        _stopButton.FlatAppearance.BorderColor = BorderColor;
        _stopButton.Click += async (_, _) => await StopAsync();
        actionRow.Controls.Add(_startButton, 0, 0);
        actionRow.Controls.Add(_stopButton, 1, 0);
        page.Controls.Add(actionRow, 0, 2);

        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(0, 4, 0, 0)
        };
        bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.Padding = new Padding(12, 0, 8, 0);
        _status.BackColor = Color.White;
        _status.ForeColor = HeaderColor;
        _status.BorderStyle = BorderStyle.FixedSingle;
        _status.AutoEllipsis = true;
        _status.Text = "Ready. Choose a source and a different second device.";
        bottom.Controls.Add(_status, 0, 0);

        bottom.Controls.Add(new Label
        {
            Text = "Default switching uses an undocumented Windows interface. Test it on this laptop and another.",
            Dock = DockStyle.Fill,
            ForeColor = MutedColor,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(2, 1, 0, 0),
            Font = new Font("Segoe UI", 9.5F),
            AutoEllipsis = true
        }, 0, 1);
        page.Controls.Add(bottom, 0, 3);

        Controls.Add(page);
        UpdateButtons();
    }

    private Control BuildHeader()
    {
        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = PageColor,
            Padding = new Padding(0)
        };
        var brandMark = new TwoEarsLogo { Location = new Point(2, 24) };
        var eyebrow = new Label
        {
            Text = "AUDIO ROUTING", AutoSize = true, ForeColor = AccentColor,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold), Location = new Point(62, 8)
        };
        var title = new Label
        {
            Text = "TwoEars", AutoSize = true, ForeColor = HeaderColor,
            Font = new Font("Segoe UI", 21F, FontStyle.Bold), Location = new Point(60, 25)
        };
        var subtitle = new Label
        {
            Text = "Play audio on two devices with separate volume controls.",
            AutoSize = true, ForeColor = MutedColor, Location = new Point(62, 67)
        };

        _refreshButton.Text = "Refresh devices";
        _refreshButton.Size = new Size(142, 34);
        _refreshButton.Location = new Point(header.Width - 164, 38);
        _refreshButton.BackColor = Color.White;
        _refreshButton.ForeColor = AccentColor;
        _refreshButton.FlatStyle = FlatStyle.Flat;
        _refreshButton.FlatAppearance.BorderColor = Color.FromArgb(190, 202, 218);
        _refreshButton.Click += async (_, _) => await RefreshDevicesAsync();
        header.Resize += (_, _) => _refreshButton.Left = header.ClientSize.Width - _refreshButton.Width - 18;
        header.Controls.Add(brandMark);
        header.Controls.Add(eyebrow);
        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        header.Controls.Add(_refreshButton);
        return header;
    }

    private Control BuildSourceCard()
    {
        var card = CreateDeviceCard(AccentColor);
        var content = CreateCardContent(5);
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.Controls.Add(CreateSectionLabel("FIRST DEVICE  ·  SOURCE"), 0, 0);
        content.Controls.Add(new Label
        {
            Text = "Windows audio uses this output as its source.",
            Dock = DockStyle.Fill, ForeColor = MutedColor, AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 1);
        ConfigureDevicePicker(_sourcePicker);
        _sourcePicker.SelectedIndexChanged += (_, _) => OnSourceChanged();
        content.Controls.Add(_sourcePicker, 0, 2);
        content.Controls.Add(BuildSourceVolumePanel(), 0, 3);
        _sourceState.Text = "Connect an active output to continue.";
        _sourceState.Dock = DockStyle.Fill;
        _sourceState.TextAlign = ContentAlignment.MiddleLeft;
        _sourceState.AutoEllipsis = true;
        _sourceState.Padding = new Padding(9, 4, 9, 4);
        _sourceState.BackColor = Color.FromArgb(227, 252, 239);
        _sourceState.ForeColor = SuccessColor;
        _sourceState.Font = new Font(Font, FontStyle.Bold);
        content.Controls.Add(_sourceState, 0, 4);
        card.Controls.Add(content);
        return card;
    }

    private Control BuildSourceVolumePanel()
    {
        var panel = CreateVolumePanel("Source volume (Windows)", _sourceVolume, _sourceVolumeValue);
        _sourceVolume.TickStyle = TickStyle.None;
        _sourceVolume.AccessibleName = "Source device Windows volume";
        _sourceVolume.ValueChanged += (_, _) =>
        {
            _sourceVolumeValue.Text = $"{_sourceVolume.Value}%";
            if (!_updatingSourceVolume && _sourcePicker.SelectedItem is AudioOutputDevice device)
            {
                try { _deviceCatalog.SetOutputVolume(device.Id, _volumeLevels.SetSource(_sourceVolume.Value / 100f)); }
                catch (Exception exception) { OnRelayFaulted($"Could not change the source device Windows volume: {exception.Message}"); }
            }
        };
        return panel;
    }

    private Control BuildDestinationCard()
    {
        var card = CreateDeviceCard(AccentColor);
        var content = CreateCardContent(5);
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        content.Controls.Add(CreateSectionLabel("SECOND DEVICE  ·  COPY"), 0, 0);
        var hint = new Label
        {
            Text = "Choose an active output different from the source.",
            Dock = DockStyle.Fill,
            ForeColor = MutedColor,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };
        content.Controls.Add(hint, 0, 1);
        ConfigureDevicePicker(_destinationPicker);
        _destinationPicker.SelectedIndexChanged += (_, _) => UpdateDeviceStatus();
        content.Controls.Add(_destinationPicker, 0, 2);
        content.Controls.Add(BuildDestinationVolumePanel(), 0, 3);
        _destinationState.Text = "The copy slider changes only this stream, not Windows volume.";
        _destinationState.Dock = DockStyle.Fill;
        _destinationState.ForeColor = MutedColor;
        _destinationState.AutoEllipsis = true;
        _destinationState.TextAlign = ContentAlignment.MiddleLeft;
        _destinationState.Padding = new Padding(9, 4, 9, 4);
        _destinationState.BackColor = Color.FromArgb(240, 242, 248);
        content.Controls.Add(_destinationState, 0, 4);
        card.Controls.Add(content);
        return card;
    }

    private Control BuildDestinationVolumePanel()
    {
        var panel = CreateVolumePanel("Second-device volume", _destinationVolume, _destinationVolumeValue);
        _destinationVolume.AccessibleName = "Second device volume";
        _destinationVolume.ValueChanged += (_, _) =>
        {
            _destinationVolumeValue.Text = $"{_destinationVolume.Value}%";
            _relay.SetDestinationVolume(_volumeLevels.SetCopy(_destinationVolume.Value / 100f));
        };
        return panel;
    }

    private static TableLayoutPanel CreateVolumePanel(string label, TrackBar slider, Label valueLabel)
    {
        var volumePanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(0, 8, 0, 0),
            BackColor = Color.White
        };
        volumePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        volumePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54));
        volumePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        volumePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        volumePanel.Controls.Add(new Label
        {
            Text = label, Dock = DockStyle.Fill, ForeColor = HeaderColor,
            TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true
        }, 0, 0);
        valueLabel.Text = $"{slider.Value}%";
        valueLabel.Dock = DockStyle.Fill;
        valueLabel.ForeColor = MutedColor;
        valueLabel.TextAlign = ContentAlignment.MiddleRight;
        volumePanel.Controls.Add(valueLabel, 1, 0);
        slider.Dock = DockStyle.Fill;
        volumePanel.Controls.Add(slider, 0, 1);
        volumePanel.SetColumnSpan(slider, 2);
        return volumePanel;
    }

    private static TableLayoutPanel CreateCardContent(int rowCount) => new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 1,
        RowCount = rowCount,
        Padding = new Padding(14, 8, 10, 8),
        BackColor = Color.White
    };

    private static void ConfigureDevicePicker(ComboBox picker)
    {
        picker.Dock = DockStyle.Fill;
        picker.DropDownStyle = ComboBoxStyle.DropDownList;
        picker.FormattingEnabled = true;
        picker.DisplayMember = nameof(AudioOutputDevice.Name);
        picker.ValueMember = nameof(AudioOutputDevice.Id);
        picker.Font = new Font("Segoe UI", 11F);
        picker.Format += (_, args) =>
        {
            if (args.ListItem is AudioOutputDevice device)
                args.Value = device.Name;
        };
    }

    private static Panel CreateDeviceCard(Color accentColor)
    {
        var card = new RoundedPanel(12, BorderColor)
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(0)
        };
        var accent = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = accentColor };
        card.Controls.Add(accent);
        return card;
    }

    private static Label CreateSectionLabel(string text) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        ForeColor = AccentColor,
        Font = new Font("Segoe UI", 10F, FontStyle.Bold)
    };

    private async Task RefreshDevicesAsync()
    {
        if (_busy || _running)
            return;

        SetBusy(true);
        _status.Text = "Checking audio devices…";
        _status.ForeColor = HeaderColor;
        var previousSource = (_sourcePicker.SelectedItem as AudioOutputDevice)?.Id;
        var previousDestination = (_destinationPicker.SelectedItem as AudioOutputDevice)?.Id;
        try
        {
            _devices = await _deviceCatalog.GetActiveOutputsAsync();
            _updatingPickers = true;
            BindDeviceChoices(_sourcePicker, _devices);
            var sourceIndex = _devices.ToList().FindIndex(device => string.Equals(device.Id, previousSource, StringComparison.OrdinalIgnoreCase));
            if (sourceIndex < 0)
                sourceIndex = _devices.ToList().FindIndex(device => device.IsDefault);
            if (sourceIndex < 0 && _devices.Count > 0)
                sourceIndex = 0;
            _sourcePicker.SelectedIndex = sourceIndex;
            RebindDestinationChoices(previousDestination);
            _updatingPickers = false;

            var source = _sourcePicker.SelectedItem as AudioOutputDevice;
            if (_devices.Count == 0)
                SetStatus("No active outputs were found. Connect your devices and refresh.", error: true);
            else if (source is null)
                SetStatus("Choose the first output device.", error: true);
            else if (_devices.Count < 2)
                SetStatus("Two active audio outputs are required. Connect a second device and refresh.", error: true);
            else
                SetStatus($"Found {_devices.Count} active outputs. Choose a different second device.");
        }
        catch (Exception exception)
        {
            _devices = Array.Empty<AudioOutputDevice>();
            _updatingPickers = true;
            _sourcePicker.DataSource = null;
            _destinationPicker.DataSource = null;
            _updatingPickers = false;
            _sourceState.Text = "Could not read Windows audio devices";
            _sourceState.ForeColor = Color.Firebrick;
            SetStatus(FormatRefreshError(exception), error: true);
        }
        finally
        {
            _updatingPickers = false;
            SetBusy(false);
            UpdateDeviceStatus();
        }
    }

    private static void BindDeviceChoices(ComboBox picker, IReadOnlyList<AudioOutputDevice> devices)
    {
        picker.DataSource = null;
        picker.DisplayMember = nameof(AudioOutputDevice.Name);
        picker.ValueMember = nameof(AudioOutputDevice.Id);
        picker.DataSource = devices.ToList();
    }

    private void RebindDestinationChoices(string? preferred = null)
    {
        _updatingPickers = true;
        try
        {
            var source = _sourcePicker.SelectedItem as AudioOutputDevice;
            var oldId = preferred ?? (_destinationPicker.SelectedItem as AudioOutputDevice)?.Id;
            var choices = _devices.Where(device => source is null ||
                !string.Equals(device.Id, source.Id, StringComparison.OrdinalIgnoreCase)).ToList();
            BindDeviceChoices(_destinationPicker, choices);
            var index = choices.FindIndex(device => string.Equals(device.Id, oldId, StringComparison.OrdinalIgnoreCase));
            if (index < 0 && choices.Count > 0) index = 0;
            _destinationPicker.SelectedIndex = index;
        }
        finally { _updatingPickers = false; }
    }

    private void OnSourceChanged()
    {
        if (_updatingPickers)
            return;

        RebindDestinationChoices();
        UpdateDeviceStatus();
    }

    private async Task StartAsync()
    {
        if (_sourcePicker.SelectedItem is not AudioOutputDevice source ||
            _destinationPicker.SelectedItem is not AudioOutputDevice destination ||
            !AudioRoutingRules.IsValidDevicePair(source.Id, destination.Id))
        {
            SetStatus("Choose an active source and a different copy device before starting.", error: true);
            return;
        }

        SetBusy(true);
        SetStatus("Starting audio…");
        try
        {
            await _relay.StartAsync(source.Id, destination.Id);
            _relay.SetDestinationVolume(_volumeLevels.Copy);
            _running = true;
            _windowsOutputRerouted = true;
            UpdateDeviceStatus();
            SetStatus($"Playing on {source.Name} and {destination.Name}. Windows output is set to {source.Name} for this session.");
        }
        catch (Exception exception)
        {
            SetStatus($"Could not start audio: {exception.Message}", error: true);
        }
        finally
        {
            SetBusy(false);
            UpdateButtons();
        }
    }

    private async Task StopAsync()
    {
        if (!_running && !_relay.IsRunning)
            return;

        SetBusy(true);
        SetStatus("Stopping audio…");
        try
        {
            await _relay.StopAsync();
            _running = false;
            _windowsOutputRerouted = false;
            UpdateDeviceStatus();
            SetStatus("Stopped. The previous Windows output has been restored.");
        }
        catch (Exception exception)
        {
            SetStatus($"Could not stop cleanly: {exception.Message}", error: true);
        }
        finally
        {
            _running = _relay.IsRunning;
            SetBusy(false);
            UpdateButtons();
        }
    }

    private void UpdateDeviceStatus()
    {
        var source = _sourcePicker.SelectedItem as AudioOutputDevice;
        RefreshSourceVolume(source);
        _sourceState.Text = source is null
            ? "No source output selected. Refresh devices to check availability."
            : _windowsOutputRerouted ? "Connected · Windows output for this session"
            : source.IsDefault ? "Connected · Windows default"
            : "Windows output will switch here on Start";
        _sourceState.BackColor = source is null ? Color.FromArgb(255, 241, 238) : Color.FromArgb(227, 252, 239);
        _sourceState.ForeColor = source is null ? MutedColor : source.IsDefault || _windowsOutputRerouted ? SuccessColor : AccentColor;
        _toolTip.SetToolTip(_sourceState, _sourceState.Text);
        _destinationState.Text = _destinationPicker.SelectedItem is AudioOutputDevice
            ? "The copy slider changes only this stream, not Windows volume."
            : "Connect another active output to continue.";
        UpdateButtons();
    }

    private void RefreshSourceVolume(AudioOutputDevice? source)
    {
        _updatingSourceVolume = true;
        try
        {
            var value = source is null ? 100 : (int)Math.Round(_deviceCatalog.GetOutputVolume(source.Id) * 100f);
            _sourceVolume.Value = Math.Clamp(value, _sourceVolume.Minimum, _sourceVolume.Maximum);
            _volumeLevels.SetSource(_sourceVolume.Value / 100f);
            _sourceVolumeValue.Text = $"{_sourceVolume.Value}%";
        }
        catch (Exception exception)
        {
            _sourceVolumeValue.Text = "Unavailable";
            SetStatus($"Could not read the source device volume: {exception.Message}", error: true);
        }
        finally { _updatingSourceVolume = false; }
    }

    private void UpdateButtons()
    {
        _refreshButton.Enabled = !_busy && !_running;
        _sourcePicker.Enabled = !_busy && !_running;
        _sourceVolume.Enabled = !_busy && _sourcePicker.SelectedItem is AudioOutputDevice;
        _destinationPicker.Enabled = !_busy && !_running;
        _destinationVolume.Enabled = !_busy;
        var source = _sourcePicker.SelectedItem as AudioOutputDevice;
        var destination = _destinationPicker.SelectedItem as AudioOutputDevice;
        var validPair = AudioRoutingRules.IsValidDevicePair(source?.Id, destination?.Id);
        _startButton.Enabled = !_busy && !_running && validPair;
        _stopButton.Enabled = !_busy && (_running || _relay.IsRunning);
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        UpdateButtons();
    }

    private void SetStatus(string message, bool error = false, bool warning = false)
    {
        _status.Text = message;
        _toolTip.SetToolTip(_status, message);
        _status.ForeColor = error ? Color.Firebrick : warning ? Color.FromArgb(161, 91, 0) : HeaderColor;
    }

    private static string FormatRefreshError(Exception exception) => exception switch
    {
        UnauthorizedAccessException => "Windows denied access to the audio device list. Check Sound settings and try again.",
        COMException => "Windows could not read the audio device list. Disconnect and reconnect the devices, then refresh.",
        _ => $"Audio device refresh failed: {exception.Message}"
    };

    private void OnRelayFaulted(string message)
    {
        if (IsDisposed || !IsHandleCreated)
            return;

        BeginInvoke((Action)(async () =>
        {
            await StopAsync();
            SetStatus(message, error: true);
        }));
    }

    private sealed class RoundedPanel : Panel
    {
        private readonly int _cornerRadius;
        private readonly Color _borderColor;

        public RoundedPanel(int cornerRadius, Color borderColor)
        {
            _cornerRadius = cornerRadius;
            _borderColor = borderColor;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Width <= 0 || Height <= 0)
                return;

            using var path = CreateRoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), _cornerRadius);
            Region?.Dispose();
            Region = new Region(path);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = CreateRoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), _cornerRadius);
            using var pen = new Pen(_borderColor);
            e.Graphics.DrawPath(pen, path);
            base.OnPaint(e);
        }

        private static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
        {
            var diameter = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
