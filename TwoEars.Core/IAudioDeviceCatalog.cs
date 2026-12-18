namespace TwoEars.Core;

public interface IAudioDeviceCatalog
{
    Task<IReadOnlyList<AudioOutputDevice>> GetActiveOutputsAsync(CancellationToken cancellationToken = default);
    float GetOutputVolume(string deviceId);
    void SetOutputVolume(string deviceId, float volume);
}
