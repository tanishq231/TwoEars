using NAudio.CoreAudioApi;
using NAudio.Wave;
using System.Runtime.Versioning;

namespace TwoEars.Core;

[SupportedOSPlatform("windows")]
public sealed class WasapiLoopbackRelay : IAudioRelay
{
    private readonly object _gate = new();
    private readonly WindowsDefaultAudioRouter _router = new();
    private readonly Dictionary<string, float> _volumes = new(StringComparer.OrdinalIgnoreCase);
    private MMDevice? _source;
    private WasapiCapture? _capture;
    private List<PlaybackDestination> _destinations = [];
    private volatile bool _stopRequested;
    private int _faultReported;

    public bool IsRunning { get { lock (_gate) return _capture is not null; } }
    public event Action<string>? Faulted;

    public Task StartAsync(string sourceDeviceId, IReadOnlyList<string> destinationDeviceIds,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_capture is not null)
                throw new InvalidOperationException("Audio is already running.");
            if (destinationDeviceIds.Count is < 1 or > 9)
                throw new ArgumentOutOfRangeException(nameof(destinationDeviceIds), "Choose 1 to 9 copy devices (10 devices total including the source). ");
            var ids = destinationDeviceIds.ToArray();
            if (ids.Any(string.IsNullOrWhiteSpace) || ids.Append(sourceDeviceId).Distinct(StringComparer.OrdinalIgnoreCase).Count() != ids.Length + 1)
                throw new ArgumentException("The source and each copy must be different audio devices.", nameof(destinationDeviceIds));

            using var enumerator = new MMDeviceEnumerator();
            MMDevice? source = null;
            WasapiCapture? capture = null;
            var destinations = new List<PlaybackDestination>();
            var routed = false;
            try
            {
                Interlocked.Exchange(ref _faultReported, 0);
                source = enumerator.GetDevice(sourceDeviceId);
                if (source.State != DeviceState.Active)
                    throw new InvalidOperationException("The selected source device is no longer connected.");
                _router.RouteTemporarily(sourceDeviceId);
                routed = true;
                capture = new LowLatencyLoopbackCapture(source, bufferMilliseconds: 40);
                capture.DataAvailable += (_, args) =>
                {
                    try { OnDataAvailable(args); }
                    catch (Exception exception) { ReportFault($"Audio buffer error: {exception.Message}"); }
                };
                capture.RecordingStopped += (_, args) =>
                {
                    if (_stopRequested) return;
                    ReportFault(args.Exception is null
                        ? "Loopback capture stopped unexpectedly."
                        : $"Loopback capture stopped: {args.Exception.Message}");
                };

                foreach (var id in ids)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var destination = new PlaybackDestination(enumerator.GetDevice(id));
                    destinations.Add(destination);
                    if (destination.Device.State != DeviceState.Active)
                        throw new InvalidOperationException("One of the selected copy devices is no longer connected.");
                    var buffer = new BufferedWaveProvider(capture.WaveFormat)
                    {
                        DiscardOnBufferOverflow = true,
                        BufferDuration = TimeSpan.FromSeconds(2),
                        ReadFully = true
                    };
                    destination.Buffer = buffer;
                    if (!destination.Device.AudioClient.MixFormat.Equals(capture.WaveFormat))
                    {
                        destination.Resampler = new MediaFoundationResampler(buffer, destination.Device.AudioClient.MixFormat)
                        {
                            ResamplerQuality = 60
                        };
                        destination.Playback = new WasapiOut(destination.Device, AudioClientShareMode.Shared, true, 40);
                        destination.Playback.Init(destination.Resampler);
                    }
                    else
                    {
                        destination.Playback = new WasapiOut(destination.Device, AudioClientShareMode.Shared, true, 40);
                        destination.Playback.Init(buffer);
                    }
                    destination.Playback.Volume = _volumes.TryGetValue(id, out var volume) ? volume : 1f;
                    destination.Playback.PlaybackStopped += (_, args) =>
                    {
                        if (_stopRequested) return;
                        var reason = args.Exception?.Message ?? "Playback stopped unexpectedly.";
                        string name;
                        try { name = destination.Device.FriendlyName; }
                        catch { name = "A selected output"; }
                        ReportFault($"{name} stopped: {reason}");
                    };
                }

                _stopRequested = false;
                foreach (var destination in destinations)
                    destination.Playback!.Play();
                _source = source;
                _destinations = destinations;
                _capture = capture;
                capture.StartRecording();
                return Task.CompletedTask;
            }
            catch
            {
                _stopRequested = true;
                _capture = null;
                _destinations = [];
                _source = null;
                try { capture?.StopRecording(); } catch { }
                try { capture?.Dispose(); } catch { }
                foreach (var destination in destinations)
                {
                    try { destination.Dispose(); } catch { }
                }
                try { source?.Dispose(); } catch { }
                if (routed) { try { _router.Restore(); } catch { } }
                throw;
            }
        }
    }

    public void SetDestinationVolume(string destinationDeviceId, float volume)
    {
        volume = Math.Clamp(volume, 0f, 1f);
        lock (_gate)
        {
            _volumes[destinationDeviceId] = volume;
            var destination = _destinations.FirstOrDefault(item => string.Equals(item.Device.ID, destinationDeviceId, StringComparison.OrdinalIgnoreCase));
            if (destination?.Playback is not null)
            {
                try { destination.Playback.Volume = volume; }
                catch (Exception exception) { ReportFault($"Could not change the volume for this output: {exception.Message}"); }
            }
        }
    }

    public Task StopAsync()
    {
        WasapiCapture? capture;
        List<PlaybackDestination> destinations;
        MMDevice? source;
        lock (_gate)
        {
            _stopRequested = true;
            capture = _capture;
            _capture = null;
            destinations = _destinations;
            _destinations.Clear();
            source = _source;
            _source = null;
        }
        try { capture?.StopRecording(); } catch { }
        try { capture?.Dispose(); } catch { }
        foreach (var destination in destinations)
        {
            try { destination.Dispose(); } catch { }
        }
        try { source?.Dispose(); } catch { }
        _router.Restore();
        return Task.CompletedTask;
    }

    public void Dispose() => StopAsync().GetAwaiter().GetResult();

    private void OnDataAvailable(WaveInEventArgs args)
    {
        lock (_gate)
        {
            if (_stopRequested) return;
            foreach (var destination in _destinations)
                destination.Buffer?.AddSamples(args.Buffer, 0, args.BytesRecorded);
        }
    }

    private void ReportFault(string message)
    {
        if (Interlocked.Exchange(ref _faultReported, 1) == 0)
            Faulted?.Invoke(message);
    }

    private sealed class PlaybackDestination : IDisposable
    {
        public PlaybackDestination(MMDevice device) => Device = device;
        public MMDevice Device { get; }
        public BufferedWaveProvider? Buffer { get; set; }
        public MediaFoundationResampler? Resampler { get; set; }
        public WasapiOut? Playback { get; set; }

        public void Dispose()
        {
            try { Playback?.Stop(); } catch { }
            try { Playback?.Dispose(); } catch { }
            try { Resampler?.Dispose(); } catch { }
            Buffer = null;
            try { Device.Dispose(); } catch { }
        }
    }
}
