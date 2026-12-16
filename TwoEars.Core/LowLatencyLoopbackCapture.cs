using NAudio.CoreAudioApi;

namespace TwoEars.Core;

internal sealed class LowLatencyLoopbackCapture : WasapiCapture
{
    public LowLatencyLoopbackCapture(MMDevice renderDevice, int bufferMilliseconds)
        : base(renderDevice, useEventSync: true, audioBufferMillisecondsLength: bufferMilliseconds)
    {
    }

    protected override AudioClientStreamFlags GetAudioClientStreamFlags() =>
        AudioClientStreamFlags.Loopback | base.GetAudioClientStreamFlags();
}
