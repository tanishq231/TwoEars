using NAudio.CoreAudioApi;
using NAudio.Wave;
using System.Runtime.Versioning;

namespace TwoEars.Core;

[SupportedOSPlatform("windows")]
public sealed class WasapiLoopbackRelay : IAudioRelay
{
    private readonly object _gate = new();
    private readonly WindowsDefaultAudioRouter _defaultAudioRouter = new();
    private MMDevice? _source;
    private MMDevice? _destination;
    private WasapiCapture? _capture;
    private MediaFoundationResampler? _resampler;
    private WasapiOut? _playback;
    private bool _stopRequested;
    private float _destinationVolume = 1f;

    public bool IsRunning
    {
        get { lock (_gate) return _capture is not null; }
    }

    public event Action<string>? Faulted;

    public Task StartAsync(string sourceDeviceId, string destinationDeviceId, CancellationToken cancellationToken = default) =>
        Task.Run(() => Start(sourceDeviceId, destinationDeviceId), cancellationToken);

    public Task StopAsync() => Task.Run(Stop);

    public void SetDestinationVolume(float volume)
    {
        lock (_gate)
        {
            _destinationVolume = Math.Clamp(volume, 0f, 1f);
            if (_playback is not null)
                _playback.Volume = _destinationVolume;
        }
    }

    private void Start(string sourceDeviceId, string destinationDeviceId)
    {
        lock (_gate)
        {
            if (_capture is not null)
                throw new InvalidOperationException("Audio is already playing on the second device.");
            if (string.Equals(sourceDeviceId, destinationDeviceId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Choose a second device different from the source.");

            using var enumerator = new MMDeviceEnumerator();
            MMDevice? source = null;
            MMDevice? destination = null;
            WasapiCapture? capture = null;
            MediaFoundationResampler? resampler = null;
            WasapiOut? playback = null;
            try
            {
                source = enumerator.GetDevice(sourceDeviceId);
                destination = enumerator.GetDevice(destinationDeviceId);
                if (source.State != DeviceState.Active || destination.State != DeviceState.Active)
                    throw new InvalidOperationException("One of the selected audio devices is no longer connected.");

                _defaultAudioRouter.RouteTemporarily(sourceDeviceId);

                capture = new LowLatencyLoopbackCapture(source, bufferMilliseconds: 20);
                var buffer = new BufferedWaveProvider(capture.WaveFormat)
                {
                    BufferDuration = TimeSpan.FromSeconds(2),
                    DiscardOnBufferOverflow = true,
                    ReadFully = true
                };
                capture.DataAvailable += (_, args) =>
                {
                    try { buffer.AddSamples(args.Buffer, 0, args.BytesRecorded); }
                    catch (Exception exception) { ReportFault($"Audio buffer error: {exception.Message}"); }
                };
                capture.RecordingStopped += (_, args) =>
                {
                    if (args.Exception is not null && !Volatile.Read(ref _stopRequested))
                        ReportFault($"Loopback capture stopped: {args.Exception.Message}");
                };

                IWaveProvider playbackSource = buffer;
                var destinationFormat = destination.AudioClient.MixFormat;
                if (!buffer.WaveFormat.Equals(destinationFormat))
                {
                    resampler = new MediaFoundationResampler(buffer, destinationFormat);
                    playbackSource = resampler;
                }

                playback = new WasapiOut(destination, AudioClientShareMode.Shared, useEventSync: true, latency: 20);
                playback.Init(playbackSource);
                playback.Volume = _destinationVolume;
                playback.Play();
                capture.StartRecording();

                _source = source;
                _destination = destination;
                _capture = capture;
                _resampler = resampler;
                _playback = playback;
                _stopRequested = false;
            }
            catch
            {
                try { capture?.StopRecording(); } catch { }
                capture?.Dispose();
                resampler?.Dispose();
                try { playback?.Stop(); } catch { }
                playback?.Dispose();
                destination?.Dispose();
                source?.Dispose();
                try { _defaultAudioRouter.Restore(); } catch { }
                throw;
            }
        }
    }

    private void Stop()
    {
        lock (_gate)
        {
            _stopRequested = true;
            try { _capture?.StopRecording(); } catch { }
            _capture?.Dispose();
            _resampler?.Dispose();
            try { _playback?.Stop(); } catch { }
            _playback?.Dispose();
            _destination?.Dispose();
            _source?.Dispose();
            _capture = null;
            _resampler = null;
            _playback = null;
            _destination = null;
            _source = null;
            _stopRequested = false;
            _defaultAudioRouter.Restore();
        }
    }

    private void ReportFault(string message) => Faulted?.Invoke(message);

    public void Dispose() => Stop();
}
