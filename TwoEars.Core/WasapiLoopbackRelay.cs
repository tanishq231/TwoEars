using NAudio.CoreAudioApi;
using NAudio.Wave;
using System.Runtime.Versioning;

namespace TwoEars.Core;

[SupportedOSPlatform("windows")]
public sealed class WasapiLoopbackRelay : IAudioRelay
{
    // Larger requests trade some extra copy latency for more tolerance to device scheduling jitter.
    private const int CaptureBufferMilliseconds = 50;
    private const int PlaybackBufferMilliseconds = 80;
    private static readonly TimeSpan AudioQueueCapacity = TimeSpan.FromMilliseconds(500);

    private readonly object _gate = new();
    private readonly WindowsDefaultAudioRouter _router = new();
    private MMDevice? _source;
    private MMDevice? _destination;
    private WasapiCapture? _capture;
    private RealtimeAudioBuffer? _buffer;
    private MediaFoundationResampler? _resampler;
    private WasapiOut? _playback;
    private volatile bool _stopRequested;
    private int _faultReported;
    private float _destinationVolume = 1f;

    public bool IsRunning { get { lock (_gate) return _capture is not null; } }
    public event Action<string>? Faulted;

    public Task StartAsync(string sourceDeviceId, string destinationDeviceId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_capture is not null)
                throw new InvalidOperationException("Audio is already running.");
            if (string.IsNullOrWhiteSpace(sourceDeviceId) || string.IsNullOrWhiteSpace(destinationDeviceId) ||
                string.Equals(sourceDeviceId, destinationDeviceId, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Choose a copy device that is different from the source device.");

            using var enumerator = new MMDeviceEnumerator();
            MMDevice? source = null;
            MMDevice? destination = null;
            WasapiCapture? capture = null;
            RealtimeAudioBuffer? buffer = null;
            MediaFoundationResampler? resampler = null;
            WasapiOut? playback = null;
            var routed = false;
            try
            {
                Interlocked.Exchange(ref _faultReported, 0);
                source = enumerator.GetDevice(sourceDeviceId);
                destination = enumerator.GetDevice(destinationDeviceId);
                if (source.State != DeviceState.Active)
                    throw new InvalidOperationException("The selected source device is no longer connected.");
                if (destination.State != DeviceState.Active)
                    throw new InvalidOperationException("The selected copy device is no longer connected.");

                _router.RouteTemporarily(sourceDeviceId);
                routed = true;
                capture = new LowLatencyLoopbackCapture(source, bufferMilliseconds: CaptureBufferMilliseconds);
                buffer = new RealtimeAudioBuffer(capture.WaveFormat, AudioQueueCapacity);
                if (!destination.AudioClient.MixFormat.Equals(capture.WaveFormat))
                {
                    resampler = new MediaFoundationResampler(buffer, destination.AudioClient.MixFormat)
                    {
                        ResamplerQuality = 60
                    };
                }

                playback = new WasapiOut(destination, AudioClientShareMode.Shared, true, PlaybackBufferMilliseconds);
                playback.Init(resampler ?? (IWaveProvider)buffer);
                playback.Volume = _destinationVolume;
                playback.PlaybackStopped += (_, args) =>
                {
                    if (_stopRequested) return;
                    var reason = args.Exception?.Message ?? "Playback stopped unexpectedly.";
                    string name;
                    try { name = destination.FriendlyName; }
                    catch { name = "The selected copy device"; }
                    ReportFault($"{name} stopped: {reason}");
                };

                capture.DataAvailable += (_, args) =>
                {
                    try
                    {
                        lock (_gate)
                        {
                            if (!_stopRequested)
                                _buffer?.AddSamples(args.Buffer, 0, args.BytesRecorded);
                        }
                    }
                    catch (Exception exception) { ReportFault($"Audio buffer error: {exception.Message}"); }
                };
                capture.RecordingStopped += (_, args) =>
                {
                    if (_stopRequested) return;
                    ReportFault(args.Exception is null
                        ? "Loopback capture stopped unexpectedly."
                        : $"Loopback capture stopped: {args.Exception.Message}");
                };

                _source = source;
                _destination = destination;
                _capture = capture;
                _buffer = buffer;
                _resampler = resampler;
                _playback = playback;
                _stopRequested = false;
                playback.Play();
                capture.StartRecording();
                return Task.CompletedTask;
            }
            catch
            {
                _stopRequested = true;
                _capture = null;
                _source = null;
                _destination = null;
                _buffer = null;
                _resampler = null;
                _playback = null;
                try { capture?.StopRecording(); } catch { }
                try { capture?.Dispose(); } catch { }
                try { playback?.Stop(); } catch { }
                try { playback?.Dispose(); } catch { }
                try { resampler?.Dispose(); } catch { }
                try { destination?.Dispose(); } catch { }
                try { source?.Dispose(); } catch { }
                if (routed) { try { _router.Restore(); } catch { } }
                throw;
            }
        }
    }

    public void SetDestinationVolume(float volume)
    {
        volume = Math.Clamp(volume, 0f, 1f);
        lock (_gate)
        {
            _destinationVolume = volume;
            if (_playback is not null)
            {
                try { _playback.Volume = volume; }
                catch (Exception exception) { ReportFault($"Could not change the copy volume: {exception.Message}"); }
            }
        }
    }

    public Task StopAsync()
    {
        WasapiCapture? capture;
        MMDevice? source;
        MMDevice? destination;
        RealtimeAudioBuffer? buffer;
        MediaFoundationResampler? resampler;
        WasapiOut? playback;
        lock (_gate)
        {
            _stopRequested = true;
            capture = _capture;
            _capture = null;
            source = _source;
            _source = null;
            destination = _destination;
            _destination = null;
            buffer = _buffer;
            _buffer = null;
            resampler = _resampler;
            _resampler = null;
            playback = _playback;
            _playback = null;
        }
        try { capture?.StopRecording(); } catch { }
        try { capture?.Dispose(); } catch { }
        try { playback?.Stop(); } catch { }
        try { playback?.Dispose(); } catch { }
        try { resampler?.Dispose(); } catch { }
        try { source?.Dispose(); } catch { }
        try { destination?.Dispose(); } catch { }
        GC.KeepAlive(buffer);
        _router.Restore();
        return Task.CompletedTask;
    }

    public void Dispose() => StopAsync().GetAwaiter().GetResult();

    private void ReportFault(string message)
    {
        if (Interlocked.Exchange(ref _faultReported, 1) == 0)
            Faulted?.Invoke(message);
    }
}
