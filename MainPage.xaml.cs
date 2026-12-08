using LocationTracker.Services;
using LocationTracker.Models;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.Maps;

namespace LocationTracker;

public partial class MainPage : ContentPage
{
    private static readonly Location DefaultMapCenter = new(36.7342, -84.1597);
    private readonly ILocationCaptureService _locationCapture;
    private readonly ILocationStore _locationStore;
    private CancellationTokenSource? _trackingCancellation;

    public MainPage(ILocationCaptureService locationCapture, ILocationStore locationStore)
    {
        InitializeComponent();
        _locationCapture = locationCapture;
        _locationStore = locationStore;
        HeatMap.MoveToRegion(MapSpan.FromCenterAndRadius(
            DefaultMapCenter,
            Distance.FromKilometers(1.5)));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            await RefreshMapAndCountsAsync();
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync("Unable to load locations", exception.Message, "OK");
        }
    }

    protected override void OnDisappearing()
    {
        StopTracking();
        base.OnDisappearing();
    }

    private async void OnSaveLocationClicked(object? sender, EventArgs e)
    {
        await CaptureAndSaveLocationAsync();
    }

    private async void OnLocateClicked(object? sender, EventArgs e)
    {
        try
        {
            var location = await _locationCapture.GetCurrentLocationAsync();
            if (location is null)
            {
                await DisplayAlertAsync("Location unavailable", "Your device could not determine a location. Try again outdoors.", "OK");
                return;
            }

            HeatMap.IsShowingUser = true;
            HeatMap.MoveToRegion(MapSpan.FromCenterAndRadius(location, Distance.FromKilometers(0.8)));
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync("Unable to get location", exception.Message, "OK");
        }
    }

    private async void OnTrackClicked(object? sender, EventArgs e)
    {
        if (_trackingCancellation is not null)
        {
            StopTracking();
            return;
        }

        _trackingCancellation = new CancellationTokenSource();
        TrackButton.Text = "Stop tracking";
        TrackButton.BackgroundColor = Color.FromArgb("#C55252");
        TrackingStatusLabel.Text = "TRACKING";
        TrackingStatusLabel.TextColor = Color.FromArgb("#C55252");

        try
        {
            await CaptureAndSaveLocationAsync(_trackingCancellation.Token);
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
            while (await timer.WaitForNextTickAsync(_trackingCancellation.Token))
            {
                await CaptureAndSaveLocationAsync(_trackingCancellation.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // Stopping tracking is an expected cancellation.
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync("Tracking stopped", exception.Message, "OK");
        }
        finally
        {
            StopTracking();
        }
    }

    private async Task CaptureAndSaveLocationAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var location = await _locationCapture.GetCurrentLocationAsync(cancellationToken);
            if (location is null)
            {
                if (_trackingCancellation is null)
                {
                    await DisplayAlertAsync("Location unavailable", "Your device could not determine a location. Try again outdoors.", "OK");
                }

                return;
            }

            var record = new LocationRecord
            {
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                AccuracyMeters = location.Accuracy ?? 0,
                RecordedAtUtc = DateTime.UtcNow
            };

            await _locationStore.SaveAsync(record);
            HeatMap.IsShowingUser = true;
            HeatMap.MoveToRegion(MapSpan.FromCenterAndRadius(location, Distance.FromKilometers(0.8)));
            await RefreshMapAndCountsAsync();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            if (_trackingCancellation is not null)
            {
                throw;
            }

            await DisplayAlertAsync("Unable to save location", exception.Message, "OK");
        }
    }

    private async Task RefreshMapAndCountsAsync()
    {
        var records = await _locationStore.GetRecentAsync(TimeSpan.FromDays(30), 500);
        var totalCount = await _locationStore.GetCountAsync();
        var todayCount = await _locationStore.GetCountSinceAsync(DateTime.Today.ToUniversalTime());

        TodayCountLabel.Text = $"{todayCount} saved";
#if GOOGLE_MAPS_API_KEY_MISSING
        MapStatusLabel.Text = "MAPS API KEY REQUIRED";
#else
        var pointLabel = records.Count == 1 ? "POINT" : "POINTS";
        MapStatusLabel.Text = $"HEATMAP · LAST 30 DAYS · {records.Count} {pointLabel}";
#endif
        var mostRecent = records.FirstOrDefault();
        LastLocationLabel.Text = mostRecent is null
            ? $"{totalCount} total · No locations saved yet"
            : $"{totalCount} total · Last saved {mostRecent.RecordedAtUtc.ToLocalTime():h:mm tt}";

        RenderHeatmap(records);
    }

    private void RenderHeatmap(IReadOnlyList<LocationRecord> records)
    {
        HeatMap.MapElements.Clear();
        if (records.Count == 0)
        {
            return;
        }

        var clusters = records
            .GroupBy(record => (
                Latitude: Math.Round(record.Latitude, 3),
                Longitude: Math.Round(record.Longitude, 3)))
            .ToArray();

        var maxCount = clusters.Max(cluster => cluster.Count());
        foreach (var cluster in clusters)
        {
            var intensity = (double)cluster.Count() / maxCount;
            var center = new Location(
                cluster.Average(record => record.Latitude),
                cluster.Average(record => record.Longitude));

            AddHeatCircle(center, 240 + 120 * intensity, "#20F97316");
            AddHeatCircle(center, 150 + 70 * intensity, "#35EF4444");
            AddHeatCircle(center, 70 + 40 * intensity, "#50DC2626");
        }
    }

    private void AddHeatCircle(Location center, double radiusMeters, string fillColor)
    {
        HeatMap.MapElements.Add(new Circle
        {
            Center = center,
            Radius = new Distance(radiusMeters),
            FillColor = Color.FromArgb(fillColor),
            StrokeColor = Colors.Transparent,
            StrokeWidth = 0
        });
    }

    private void StopTracking()
    {
        if (_trackingCancellation is null)
        {
            return;
        }

        _trackingCancellation.Cancel();
        _trackingCancellation.Dispose();
        _trackingCancellation = null;
        TrackButton.Text = "Start tracking";
        TrackButton.BackgroundColor = Color.FromArgb("#168C83");
        TrackingStatusLabel.Text = "PAUSED";
        TrackingStatusLabel.TextColor = Color.FromArgb("#75868A");
    }
}
