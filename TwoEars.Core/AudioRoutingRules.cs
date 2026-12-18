namespace TwoEars.Core;

public static class AudioRoutingRules
{
    public static bool IsValidDevicePair(string? sourceDeviceId, string? copyDeviceId) =>
        !string.IsNullOrWhiteSpace(sourceDeviceId) &&
        !string.IsNullOrWhiteSpace(copyDeviceId) &&
        !string.Equals(sourceDeviceId, copyDeviceId, StringComparison.OrdinalIgnoreCase);

    public static void ValidateDevicePair(string? sourceDeviceId, string? copyDeviceId)
    {
        if (!IsValidDevicePair(sourceDeviceId, copyDeviceId))
            throw new ArgumentException("Choose a copy device that is different from the source device.");
    }
}
