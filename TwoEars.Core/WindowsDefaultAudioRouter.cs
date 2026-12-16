using NAudio.CoreAudioApi;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace TwoEars.Core;

[SupportedOSPlatform("windows")]
internal sealed class WindowsDefaultAudioRouter
{
    private static readonly Role[] Roles = [Role.Console, Role.Multimedia, Role.Communications];
    private readonly object _gate = new();
    private Dictionary<Role, string>? _previousDefaults;
    private string? _routedDeviceId;

    public void RouteTemporarily(string deviceId)
    {
        lock (_gate)
        {
            if (_previousDefaults is not null)
            {
                if (string.Equals(_routedDeviceId, deviceId, StringComparison.OrdinalIgnoreCase))
                    return;
                throw new InvalidOperationException("Stop audio before changing the first device.");
            }

            var previous = new Dictionary<Role, string>();
            using (var enumerator = new MMDeviceEnumerator())
            {
                foreach (var role in Roles)
                {
                    try
                    {
                        using var endpoint = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, role);
                        previous[role] = endpoint.ID;
                    }
                    catch (COMException)
                    {
                        // Some Windows configurations may not define a default for every role.
                    }
                }
            }

            if (previous.Count == 0)
                throw new InvalidOperationException("Windows did not report a default audio output to restore.");

            var policy = (IPolicyConfig)new PolicyConfigClient();
            var changedRoles = new List<Role>();
            try
            {
                foreach (var role in Roles)
                {
                    if (!previous.TryGetValue(role, out var currentId) ||
                        string.Equals(currentId, deviceId, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var result = policy.SetDefaultEndpoint(deviceId, role);
                    Marshal.ThrowExceptionForHR(result);
                    changedRoles.Add(role);
                }

                _previousDefaults = previous;
                _routedDeviceId = deviceId;
            }
            catch
            {
                RestoreRoles(policy, changedRoles, previous, deviceId);
                throw;
            }
            finally
            {
                Marshal.FinalReleaseComObject(policy);
            }
        }
    }

    public void Restore()
    {
        lock (_gate)
        {
            if (_previousDefaults is null || _routedDeviceId is null)
                return;

            var previous = _previousDefaults;
            var routedDeviceId = _routedDeviceId;
            var policy = (IPolicyConfig)new PolicyConfigClient();
            try
            {
                RestoreRoles(policy, Roles, previous, routedDeviceId);
                _previousDefaults = null;
                _routedDeviceId = null;
            }
            finally
            {
                Marshal.FinalReleaseComObject(policy);
            }
        }
    }

    private static void RestoreRoles(IPolicyConfig policy, IEnumerable<Role> roles,
        IReadOnlyDictionary<Role, string> previous, string routedDeviceId)
    {
        using var enumerator = new MMDeviceEnumerator();
        foreach (var role in roles)
        {
            if (!previous.TryGetValue(role, out var previousId) ||
                string.Equals(previousId, routedDeviceId, StringComparison.OrdinalIgnoreCase))
                continue;

            try
            {
                using var current = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, role);
                if (!string.Equals(current.ID, routedDeviceId, StringComparison.OrdinalIgnoreCase))
                    continue;

                using var previousDevice = enumerator.GetDevice(previousId);
                if (previousDevice.State != DeviceState.Active)
                    continue;

                var result = policy.SetDefaultEndpoint(previousId, role);
                Marshal.ThrowExceptionForHR(result);
            }
            catch (COMException)
            {
                // Leave the current Windows output alone if the saved endpoint is gone.
            }
        }
    }

    [ComImport]
    [Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
    private class PolicyConfigClient
    {
    }

    [ComImport]
    [Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, out IntPtr format);
        [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int defaultFormat, out IntPtr format);
        [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId);
        [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr format, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int defaultPeriod, out long defaultValue, out long minimumValue);
        [PreserveSig] int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string deviceId, ref long period);
        [PreserveSig] int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr shareMode);
        [PreserveSig] int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr shareMode);
        [PreserveSig] int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr propertyKey, IntPtr value);
        [PreserveSig] int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr propertyKey, IntPtr value);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, Role role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int visible);
    }
}
