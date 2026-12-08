using SQLite;

namespace LocationTracker.Models;

public sealed class LocationRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public double AccuracyMeters { get; set; }

    public DateTime RecordedAtUtc { get; set; }
}
