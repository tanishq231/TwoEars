using NAudio.CoreAudioApi;
using NAudio.Wave;

Console.WriteLine("TwoEars G1 — WASAPI loopback to a second output\n");

using var enumerator = new MMDeviceEnumerator();
MMDevice? source = null;
MMDeviceCollection? outputs = null;
WasapiLoopbackCapture? capture = null;
WasapiOut? playback = null;
MediaFoundationResampler? resampler = null;
try
{
    try
    {
        outputs = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
        source = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Could not enumerate audio outputs: {ex.Message}");
        return 1;
    }

    if (outputs.Count < 2)
    {
        Console.Error.WriteLine("At least two active audio output devices are required.");
        return 1;
    }

    Console.WriteLine($"Source (default output): {source.FriendlyName}");
    Console.WriteLine("\nAvailable outputs:");
    for (var i = 0; i < outputs.Count; i++)
    {
        var device = outputs[i];
        var marker = SameDevice(device, source) ? " [SOURCE — cannot select]" : string.Empty;
        Console.WriteLine($"  {i + 1}. {device.FriendlyName}{marker}");
    }

    Console.Write("\nChoose the second output by number: ");
    if (!int.TryParse(Console.ReadLine(), out var choice) || choice < 1 || choice > outputs.Count)
    {
        Console.Error.WriteLine("Invalid device number.");
        return 1;
    }

    var target = outputs[choice - 1];
    if (SameDevice(target, source))
    {
        Console.Error.WriteLine("Selection refused: playback on the captured source device is not allowed.");
        return 1;
    }

    var buffer = new BufferedWaveProvider(source.AudioClient.MixFormat)
    {
        BufferDuration = TimeSpan.FromSeconds(2),
        DiscardOnBufferOverflow = true,
        ReadFully = true
    };

    capture = new WasapiLoopbackCapture(source);
    capture.DataAvailable += (_, e) =>
    {
        try
        {
            buffer.AddSamples(e.Buffer, 0, e.BytesRecorded);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Audio buffer error: {ex.Message}");
        }
    };
    capture.RecordingStopped += (_, e) =>
    {
        if (e.Exception is not null)
            Console.Error.WriteLine($"Loopback capture stopped: {e.Exception.Message}");
    };

    IWaveProvider playbackSource = buffer;
    var targetFormat = target.AudioClient.MixFormat;
    if (!buffer.WaveFormat.Equals(targetFormat))
    {
        resampler = new MediaFoundationResampler(buffer, targetFormat);
        playbackSource = resampler;
    }

    playback = new WasapiOut(target, AudioClientShareMode.Shared, useEventSync: true, latency: 100);
    playback.Init(playbackSource);
    playback.Play();
    capture.StartRecording();

    Console.WriteLine($"\nCapturing '{source.FriendlyName}' and playing on '{target.FriendlyName}'.");
    Console.WriteLine("Play audio on the laptop. Press Enter here to stop.");
    Console.ReadLine();
}
catch (Exception ex)
{
    Console.Error.WriteLine($"G1 failed: {ex.Message}");
    return 1;
}
finally
{
    if (capture is not null)
    {
        try { capture.StopRecording(); } catch { /* Device may already have stopped. */ }
        capture.Dispose();
    }
    resampler?.Dispose();
    playback?.Stop();
    playback?.Dispose();
    if (outputs is not null)
        foreach (var device in outputs)
            device.Dispose();
    source?.Dispose();
}

return 0;

static bool SameDevice(MMDevice left, MMDevice right) =>
    string.Equals(left.ID, right.ID, StringComparison.OrdinalIgnoreCase);
