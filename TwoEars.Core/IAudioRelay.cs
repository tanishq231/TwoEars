namespace TwoEars.Core;

public interface IAudioRelay : IDisposable
{
    bool IsRunning { get; }
    event Action<string>? Faulted;
    Task StartAsync(string sourceDeviceId, IReadOnlyList<string> destinationDeviceIds, CancellationToken cancellationToken = default);
    void SetDestinationVolume(string destinationDeviceId, float volume);
    Task StopAsync();
}
