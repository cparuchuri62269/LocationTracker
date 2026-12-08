using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;

namespace LocationTracker.Services;

public sealed class LocationCaptureService : ILocationCaptureService
{
    public async Task<Location?> GetCurrentLocationAsync(CancellationToken cancellationToken = default)
    {
        var permission = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (permission != PermissionStatus.Granted)
        {
            permission = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        }

        if (permission != PermissionStatus.Granted)
        {
            throw new UnauthorizedAccessException(
                "Location access is required. Allow location permission in your device settings and try again.");
        }

        var request = new GeolocationRequest(
            GeolocationAccuracy.Medium,
            TimeSpan.FromSeconds(10));

        return await Geolocation.Default.GetLocationAsync(request, cancellationToken);
    }
}
