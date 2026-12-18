namespace TwoEars.Core;

public interface IAudioRelay : IDisposable
{
    bool IsRunning { get; }
    event Action<string>? Faulted;
    Task StartAsync(string sourceDeviceId, string destinationDeviceId, CancellationToken cancellationToken = default);
    void SetDestinationVolume(float volume);
    Task StopAsync();
}
