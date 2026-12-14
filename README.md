# Location Tracker

A .NET MAUI app that records device locations in a local SQLite database and visualizes the last 30 days as overlapping heat circles on a native map.

## Features

- Save a location on demand or start foreground tracking (one sample every 30 seconds).
- Persist coordinates, accuracy, and UTC timestamps in `location-tracker.db3` in the app's private data directory.
- Display daily and lifetime sample counts and a heat overlay clustered to approximately 100-meter cells.
- Request location access only when the user asks to locate, save, or start tracking.
- Stop the foreground tracking loop when the page is left.

## Build and run

The project targets .NET 11 MAUI for Android, iOS, Mac Catalyst, and Windows.

```sh
dotnet workload install maui
dotnet build LocationTracker.csproj -f net11.0-android
```

## Security scans

The Checkmarx workflow runs on pushes and pull requests to `main`. Configure these repository Actions secrets before enabling an actual scan:

- `CX_CLIENT_ID`
- `CX_CLIENT_SECRET`
- `CX_TENANT`
- `CX_BASE_URI` (optional; defaults to `https://ast.checkmarx.net`)

The CodeQL workflow provides SAST analysis and requires no third-party secrets.

Android's native Maps SDK requires a Google Maps API key. Create one in Google Cloud and enable the Maps SDK for Android. Store the key in an untracked `Directory.Build.user.props` file at the project root:

```xml
<Project>
  <PropertyGroup>
    <GoogleMapsApiKey>YOUR_KEY</GoogleMapsApiKey>
  </PropertyGroup>
</Project>
```

Build normally after adding the file. Configure billing and restrict the key to the app's package name and signing certificate before distributing the app. Do not distribute an Android screenshot as a completed map result until real map tiles load with your configured key. iOS and Mac Catalyst use their native map provider.

Location access must be allowed by the user. On Android, the app declares coarse and fine location permissions; on Apple platforms, the permission prompt explains that location is used for the personal heatmap. Windows declares its location capability.

## Implementation

- `MainPage.xaml` and `MainPage.xaml.cs`: map-focused tracker, capture controls, and native heatmap rendering.
- `Services/LocationCaptureService.cs`: permission checks and device geolocation.
- `Services/SqliteLocationStore.cs`: asynchronous SQLite persistence and summary queries.
- `Models/LocationRecord.cs`: persisted location record.
- `Platforms/*`: platform permissions and manifest configuration.
- `Deliverables/LocationTracker-Screenshot.png`: capture the final Android map after configuring a valid Google Maps API key.

Location records are stored locally and are not uploaded to a server. Tracking is foreground-only; it is not a background-location service.
