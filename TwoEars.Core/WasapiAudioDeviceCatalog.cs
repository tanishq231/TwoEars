using NAudio.CoreAudioApi;

namespace TwoEars.Core;

public sealed class WasapiAudioDeviceCatalog : IAudioDeviceCatalog
{
    public float GetOutputVolume(string deviceId)
    {
        using var enumerator = new MMDeviceEnumerator();
        using var endpoint = enumerator.GetDevice(deviceId);
        return endpoint.AudioEndpointVolume.MasterVolumeLevelScalar;
    }

    public void SetOutputVolume(string deviceId, float volume)
    {
        using var enumerator = new MMDeviceEnumerator();
        using var endpoint = enumerator.GetDevice(deviceId);
        endpoint.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(volume, 0f, 1f);
    }

    public Task<IReadOnlyList<AudioOutputDevice>> GetActiveOutputsAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run<IReadOnlyList<AudioOutputDevice>>(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var enumerator = new MMDeviceEnumerator();
            using var defaultDevice = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var endpoints = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
            var devices = new List<AudioOutputDevice>(endpoints.Count);
            foreach (var endpoint in endpoints)
            {
                using (endpoint)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    devices.Add(new AudioOutputDevice(
                        endpoint.ID,
                        endpoint.FriendlyName,
                        string.Equals(endpoint.ID, defaultDevice.ID, StringComparison.OrdinalIgnoreCase)));
                }
            }

            return devices;
        }, cancellationToken);
    }
}
