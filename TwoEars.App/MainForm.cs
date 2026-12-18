using TwoEars.Core;
using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;

namespace TwoEars.App;

internal sealed class MainForm : Form
{
    private static readonly Color PageColor = Color.FromArgb(247, 248, 250);
    private static readonly Color HeaderColor = Color.FromArgb(23, 43, 77);
    private static readonly Color AccentColor = Color.FromArgb(12, 102, 228);
    private static readonly Color PurpleColor = Color.FromArgb(101, 84, 192);
    private static readonly Color MutedColor = Color.FromArgb(80, 95, 121);
    private static readonly Color BorderColor = Color.FromArgb(223, 225, 230);
    private static readonly Color SuccessColor = Color.FromArgb(0, 102, 68);

    private readonly IAudioDeviceCatalog _deviceCatalog;
    private readonly IAudioRelay _relay;
    private readonly Icon _windowIcon;
    private readonly ComboBox _sourcePicker = new();
    private readonly Label _sourceState = new();
    private readonly NumericUpDown _deviceCountPicker = new() { Minimum = 2, Maximum = 10, Value = 2, Width = 72 };
    private readonly Label _availabilityTag = new();
    private readonly FlowLayoutPanel _destinationRowsPanel = new();
    private readonly List<DestinationRow> _destinationRows = [];
    private readonly Label _status = new();
    private readonly Button _refreshButton = new();
    private readonly Button _startButton = new();
    private readonly Button _stopButton = new();

    private IReadOnlyList<AudioOutputDevice> _devices = Array.Empty<AudioOutputDevice>();
    private bool _running;
    private bool _busy;
    private bool _updatingPickers;
    private bool _windowsOutputRerouted;

    public MainForm(IAudioDeviceCatalog deviceCatalog, IAudioRelay relay)
    {
        _deviceCatalog = deviceCatalog;
        _relay = relay;
        _windowIcon = TwoEarsLogo.CreateWindowIcon();

        Text = "TwoEars";
        Icon = _windowIcon;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 670);
        ClientSize = new Size(1120, 680);
        Font = new Font("Segoe UI", 10F);
        BackColor = PageColor;

        BuildLayout();
        _relay.Faulted += OnRelayFaulted;
        Shown += async (_, _) => await RefreshDevicesAsync();
        FormClosed += (_, _) =>
        {
            _relay.Dispose();
            _windowIcon.Dispose();
        };
    }

    private void BuildLayout()
    {
        var page = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 1,
            RowCount = 5,
            BackColor = PageColor
        };
        page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));

        var header = BuildHeader();
        page.Controls.Add(header, 0, 0);
        page.Controls.Add(BuildSourceCard(), 0, 1);
        page.Controls.Add(BuildDestinationCard(), 0, 2);

        var actionRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(0, 5, 0, 5)
        };
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
        actionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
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
        _stopButton.FlatStyle = FlatStyle.Flat;
        _stopButton.FlatAppearance.BorderColor = BorderColor;
        _stopButton.Click += async (_, _) => await StopAsync();
        actionRow.Controls.Add(_startButton, 0, 0);
        actionRow.Controls.Add(_stopButton, 1, 0);
        page.Controls.Add(actionRow, 0, 3);

        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(0, 4, 0, 0)
        };
        bottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        bottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.Padding = new Padding(12, 0, 8, 0);
        _status.BackColor = Color.White;
        _status.ForeColor = HeaderColor;
        _status.BorderStyle = BorderStyle.FixedSingle;
        _status.Text = "Ready · Select your outputs, then start audio.";
        bottom.Controls.Add(_status, 0, 0);

        bottom.Controls.Add(new Label
        {
            Text = "Start audio, then play it normally. Audio stays on this PC and is not saved.",
            Dock = DockStyle.Fill,
            ForeColor = MutedColor,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(2, 1, 0, 0),
            Font = new Font("Segoe UI", 9.5F)
        }, 0, 1);
        page.Controls.Add(bottom, 0, 4);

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
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1,
            Padding = new Padding(2, 0, 0, 0), BackColor = PageColor
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        var brandMark = new TwoEarsLogo { Anchor = AnchorStyles.Left, Margin = new Padding(0) };
        layout.Controls.Add(brandMark, 0, 0);

        var titleStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
            Margin = new Padding(0), Padding = new Padding(0), BackColor = PageColor
        };
        titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        titleStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        titleStack.Controls.Add(new Label
        {
            Text = "Audio routing", Dock = DockStyle.Fill, ForeColor = AccentColor,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0)
        }, 0, 0);
        titleStack.Controls.Add(new Label
        {
            Text = "TwoEars", Dock = DockStyle.Fill, ForeColor = HeaderColor,
            Font = new Font("Segoe UI", 21F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0)
        }, 0, 1);
        titleStack.Controls.Add(new Label
        {
            Text = "Play laptop audio on more than one device.", Dock = DockStyle.Fill,
            ForeColor = MutedColor, Font = new Font("Segoe UI", 10F),
            TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0)
        }, 0, 2);
        layout.Controls.Add(titleStack, 1, 0);

        _refreshButton.Text = "Refresh devices";
        _refreshButton.Size = new Size(144, 36);
        _refreshButton.Anchor = AnchorStyles.Right;
        _refreshButton.Margin = new Padding(0, 0, 8, 0);
        _refreshButton.BackColor = Color.White;
        _refreshButton.ForeColor = AccentColor;
        _refreshButton.FlatStyle = FlatStyle.Flat;
        _refreshButton.FlatAppearance.BorderColor = Color.FromArgb(190, 202, 218);
        _refreshButton.Click += async (_, _) => await RefreshDevicesAsync();
        layout.Controls.Add(_refreshButton, 2, 0);
        header.Controls.Add(layout);
        return header;
    }

    private Control BuildSourceCard()
    {
        var card = CreateDeviceCard(AccentColor);
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(14, 8, 12, 8),
            BackColor = Color.White
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        content.Controls.Add(CreateSectionLabel("First device  ·  Source"), 0, 0);

        ConfigureDevicePicker(_sourcePicker);
        _sourcePicker.SelectedIndexChanged += (_, _) => OnSourceChanged();
        _sourcePicker.Margin = new Padding(0, 8, 16, 8);
        content.Controls.Add(_sourcePicker, 1, 0);

        _sourceState.Text = "Choose where Windows audio should play first.";
        _sourceState.Dock = DockStyle.Fill;
        _sourceState.TextAlign = ContentAlignment.MiddleLeft;
        _sourceState.AutoEllipsis = true;
        _sourceState.Padding = new Padding(8, 0, 0, 0);
        _sourceState.BackColor = Color.White;
        _sourceState.ForeColor = SuccessColor;
        _sourceState.Font = new Font(Font, FontStyle.Regular);
        content.Controls.Add(_sourceState, 2, 0);
        card.Controls.Add(content);
        return card;
    }

    private Control BuildDestinationCard()
    {
        var card = CreateDeviceCard(PurpleColor);
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            Padding = new Padding(14, 8, 12, 8), BackColor = Color.White
        };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var countPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(0, 0, 0, 4) };
        countPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185));
        countPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        countPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        countPanel.Controls.Add(CreateSectionLabel("Additional devices"), 0, 0);
        countPanel.Controls.Add(new Label { Text = "Includes the source. Choose a separate output for each copy.", Dock = DockStyle.Fill, ForeColor = MutedColor, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true }, 1, 0);
        var totalPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 3, 0, 0) };
        totalPanel.Controls.Add(new Label { Text = "Total devices", AutoSize = true, ForeColor = MutedColor, Font = new Font("Segoe UI", 9F), Margin = new Padding(0, 6, 7, 0) });
        _deviceCountPicker.Font = new Font("Segoe UI", 10F);
        _deviceCountPicker.AccessibleName = "Total number of audio devices, including the source";
        _deviceCountPicker.Width = 62;
        _deviceCountPicker.Margin = new Padding(0, 0, 8, 0);
        _deviceCountPicker.ValueChanged += (_, _) => OnDeviceCountChanged();
        totalPanel.Controls.Add(_deviceCountPicker);
        _availabilityTag.Text = "No outputs found";
        _availabilityTag.Size = new Size(138, 27);
        _availabilityTag.TextAlign = ContentAlignment.MiddleCenter;
        _availabilityTag.AutoEllipsis = true;
        _availabilityTag.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _availabilityTag.Margin = new Padding(0, 2, 0, 0);
        totalPanel.Controls.Add(_availabilityTag);
        countPanel.Controls.Add(totalPanel, 2, 0);
        content.Controls.Add(countPanel, 0, 0);
        _destinationRowsPanel.Dock = DockStyle.Fill;
        _destinationRowsPanel.AutoScroll = false;
        _destinationRowsPanel.FlowDirection = FlowDirection.LeftToRight;
        _destinationRowsPanel.WrapContents = true;
        _destinationRowsPanel.Padding = new Padding(0, 2, 0, 0);
        _destinationRowsPanel.Resize += (_, _) => LayoutDestinationRows();
        content.Controls.Add(_destinationRowsPanel, 0, 1);
        RebuildDestinationRows();
        card.Controls.Add(content);
        return card;
    }

    private DestinationRow CreateDestinationRow(int number)
    {
        var row = new DestinationRow(number);
        var layout = new TableLayoutPanel { Width = 300, Height = 100, ColumnCount = 3, RowCount = 3, Margin = new Padding(3), Padding = new Padding(8, 2, 8, 2), BackColor = Color.FromArgb(248, 249, 252) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 66));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 46));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label { Text = $"Copy {number - 1}", Dock = DockStyle.Fill, ForeColor = HeaderColor, Font = new Font("Segoe UI", 9F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        layout.SetColumnSpan(layout.GetControlFromPosition(0, 0)!, 2);
        row.VolumeLabel.Text = "100%";
        row.VolumeLabel.Dock = DockStyle.Fill;
        row.VolumeLabel.ForeColor = MutedColor;
        row.VolumeLabel.TextAlign = ContentAlignment.MiddleRight;
        layout.Controls.Add(row.VolumeLabel, 2, 0);
        ConfigureDevicePicker(row.Picker);
        row.Picker.SelectedIndexChanged += (_, _) => UpdateDeviceStatus();
        layout.Controls.Add(row.Picker, 0, 1);
        layout.SetColumnSpan(row.Picker, 3);
        row.Volume.Dock = DockStyle.Fill;
        row.Volume.TickStyle = TickStyle.None;
        row.Volume.Margin = new Padding(0, 0, 0, 0);
        row.Volume.AccessibleName = $"Copy {number - 1} volume";
        row.Volume.ValueChanged += (_, _) =>
        {
            row.VolumeLabel.Text = $"{row.Volume.Value}%";
            if (row.Picker.SelectedItem is AudioOutputDevice device)
                _relay.SetDestinationVolume(device.Id, row.Volume.Value / 100f);
        };
        layout.Controls.Add(new Label { Text = "Volume", Dock = DockStyle.Fill, ForeColor = MutedColor, Font = new Font("Segoe UI", 8.5F), TextAlign = ContentAlignment.MiddleLeft }, 0, 2);
        layout.Controls.Add(row.Volume, 1, 2);
        layout.SetColumnSpan(row.Volume, 2);
        row.Container = layout;
        return row;
    }

    private void LayoutDestinationRows()
    {
        var availableWidth = Math.Max(240, _destinationRowsPanel.ClientSize.Width - 8);
        var columns = Math.Max(1, Math.Min(3, _destinationRows.Count));
        var tileWidth = Math.Max(220, (availableWidth - columns * 8) / columns);
        var rowCount = Math.Max(1, (int)Math.Ceiling(_destinationRows.Count / (double)columns));
        var tileHeight = Math.Clamp((_destinationRowsPanel.ClientSize.Height - rowCount * 6) / rowCount, 82, 116);
        foreach (var row in _destinationRows)
        {
            row.Container.Width = tileWidth;
            row.Container.Height = tileHeight;
        }
    }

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
        var previousDestinations = _destinationRows.Select(row => (row.Picker.SelectedItem as AudioOutputDevice)?.Id).ToArray();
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
            RebindDestinationChoices(previousDestinations);
            _updatingPickers = false;

            var source = _sourcePicker.SelectedItem as AudioOutputDevice;
            var destinationCount = _destinationRows.Count;
            if (_devices.Count == 0)
                SetStatus("No active outputs were found. Connect your devices and refresh.", error: true);
            else if (source is null)
                SetStatus("Choose the first output device.", error: true);
            else if (_devices.Count > 10)
                SetStatus($"{_devices.Count} active outputs found. TwoEars allows up to 10 total devices.", warning: true);
            else if (_devices.Count < _deviceCountPicker.Value)
                SetStatus($"Selected {_deviceCountPicker.Value} total devices but found only {_devices.Count} active output(s). Connect more and refresh.", error: true);
            else
                SetStatus($"Found {_devices.Count} active output devices.");
        }
        catch (Exception exception)
        {
            _devices = Array.Empty<AudioOutputDevice>();
            _updatingPickers = true;
            _sourcePicker.DataSource = null;
            foreach (var row in _destinationRows) row.Picker.DataSource = null;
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

    private void RebuildDestinationRows()
    {
        var preferred = _destinationRows.Select(row => (row.Picker.SelectedItem as AudioOutputDevice)?.Id).ToArray();
        _destinationRowsPanel.SuspendLayout();
        _destinationRowsPanel.Controls.Clear();
        _destinationRows.Clear();
        for (var index = 0; index < (int)_deviceCountPicker.Value - 1; index++)
        {
            var row = CreateDestinationRow(index + 2);
            _destinationRows.Add(row);
            _destinationRowsPanel.Controls.Add(row.Container);
        }
        if (_devices.Count > 0) RebindDestinationChoices(preferred);
        _destinationRowsPanel.ResumeLayout();
        UpdateButtons();
    }

    private void RebindDestinationChoices(IReadOnlyList<string?>? preferred = null)
    {
        _updatingPickers = true;
        try
        {
            var source = _sourcePicker.SelectedItem as AudioOutputDevice;
            var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in _destinationRows)
            {
                var oldId = preferred is not null && row.Number - 2 < preferred.Count
                    ? preferred[row.Number - 2]
                    : (row.Picker.SelectedItem as AudioOutputDevice)?.Id;
                var choices = _devices.Where(device =>
                    (source is null || !string.Equals(device.Id, source.Id, StringComparison.OrdinalIgnoreCase)) && !selected.Contains(device.Id)).ToList();
                BindDeviceChoices(row.Picker, choices);
                var index = choices.FindIndex(device => string.Equals(device.Id, oldId, StringComparison.OrdinalIgnoreCase));
                if (index < 0 && choices.Count > 0) index = 0;
                row.Picker.SelectedIndex = index;
                if (row.Picker.SelectedItem is AudioOutputDevice chosen) selected.Add(chosen.Id);
            }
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
        if (_sourcePicker.SelectedItem is not AudioOutputDevice source || _destinationRows.Any(row => row.Picker.SelectedItem is not AudioOutputDevice))
            return;

        SetBusy(true);
        SetStatus("Starting audio…");
        try
        {
            var destinations = _destinationRows.Select(row => (AudioOutputDevice)row.Picker.SelectedItem!).ToArray();
            await _relay.StartAsync(source.Id, destinations.Select(device => device.Id).ToArray());
            foreach (var row in _destinationRows)
                if (row.Picker.SelectedItem is AudioOutputDevice device)
                    _relay.SetDestinationVolume(device.Id, row.Volume.Value / 100f);
            _running = true;
            _windowsOutputRerouted = true;
            UpdateDeviceStatus();
            SetStatus($"Playing copies on {destinations.Length} devices. Windows output is set to {source.Name} for this session.");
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
        _sourceState.Text = source is null
            ? "Choose a first output device."
            : _windowsOutputRerouted ? "Connected · Windows output for this session"
            : source.IsDefault ? "Connected · Windows default"
            : "Windows output will switch here on Start";
        _sourceState.ForeColor = source is null ? MutedColor : source.IsDefault || _windowsOutputRerouted ? SuccessColor : AccentColor;
        UpdateAvailabilityTag();
        UpdateButtons();
    }

    private void OnDeviceCountChanged()
    {
        RebuildDestinationRows();
        UpdateAvailabilityTag();
        if (_devices.Count > 10)
            SetStatus($"{_devices.Count} active outputs found. TwoEars allows up to 10 total devices.", warning: true);
        else if (_devices.Count > 0 && _devices.Count < _deviceCountPicker.Value)
            SetStatus($"Only {_devices.Count} active outputs are available. Connect more or choose a lower total.", warning: true);
        else if (_devices.Count > 0)
            SetStatus($"Set to {_deviceCountPicker.Value} total devices ({_deviceCountPicker.Value - 1} copies).");
    }

    private void UpdateAvailabilityTag()
    {
        var count = _devices.Count;
        if (count > 10)
        {
            _availabilityTag.Text = $"{count} found · 10 max";
            _availabilityTag.ForeColor = Color.FromArgb(151, 90, 0);
            _availabilityTag.BackColor = Color.FromArgb(255, 244, 224);
        }
        else if (count == 0)
        {
            _availabilityTag.Text = "No outputs found";
            _availabilityTag.ForeColor = MutedColor;
            _availabilityTag.BackColor = Color.FromArgb(240, 242, 245);
        }
        else
        {
            _availabilityTag.Text = $"{count} available";
            _availabilityTag.ForeColor = SuccessColor;
            _availabilityTag.BackColor = Color.FromArgb(227, 252, 239);
        }
    }

    private void UpdateButtons()
    {
        _refreshButton.Enabled = !_busy && !_running;
        _sourcePicker.Enabled = !_busy && !_running;
        _deviceCountPicker.Enabled = !_busy && !_running;
        foreach (var row in _destinationRows)
        {
            row.Picker.Enabled = !_busy && !_running;
            row.Volume.Enabled = !_busy;
        }
        var source = _sourcePicker.SelectedItem as AudioOutputDevice;
        var destinations = _destinationRows.Select(row => row.Picker.SelectedItem as AudioOutputDevice).ToArray();
        var distinct = destinations.All(device => device is not null) &&
            destinations.Select(device => device!.Id).Append(source?.Id ?? "").Distinct(StringComparer.OrdinalIgnoreCase).Count() == destinations.Length + 1;
        _startButton.Enabled = !_busy && !_running && source is not null && distinct && _devices.Count >= _deviceCountPicker.Value;
        _stopButton.Enabled = !_busy && (_running || _relay.IsRunning);
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        UpdateButtons();
    }

    private sealed class DestinationRow(int number)
    {
        public int Number { get; } = number;
        public ComboBox Picker { get; } = new();
        public TrackBar Volume { get; } = new() { Minimum = 0, Maximum = 100, Value = 100, TickFrequency = 25, SmallChange = 5, LargeChange = 10 };
        public Label VolumeLabel { get; } = new();
        public Control Container { get; set; } = new Panel();
    }

    private void SetStatus(string message, bool error = false, bool warning = false)
    {
        _status.Text = message;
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
