using Microsoft.Maui.Devices.Sensors;

namespace LocationTracker.Services;

public interface ILocationCaptureService
{
    Task<Location?> GetCurrentLocationAsync(CancellationToken cancellationToken = default);
}
