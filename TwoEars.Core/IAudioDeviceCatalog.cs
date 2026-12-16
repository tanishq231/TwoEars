namespace TwoEars.Core;

public interface IAudioDeviceCatalog
{
    Task<IReadOnlyList<AudioOutputDevice>> GetActiveOutputsAsync(CancellationToken cancellationToken = default);
}
