namespace TwoEars.Core;

public sealed class AudioVolumeLevels
{
    public float Source { get; private set; } = 1f;
    public float Copy { get; private set; } = 1f;

    public float SetSource(float volume) => Source = Math.Clamp(volume, 0f, 1f);
    public float SetCopy(float volume) => Copy = Math.Clamp(volume, 0f, 1f);
}
