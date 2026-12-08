using LocationTracker.Models;
using SQLite;

namespace LocationTracker.Services;

public sealed class SqliteLocationStore : ILocationStore
{
    private readonly Lazy<Task<SQLiteAsyncConnection>> _database;

    public SqliteLocationStore()
    {
        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "location-tracker.db3");
        _database = new Lazy<Task<SQLiteAsyncConnection>>(
            () => InitializeDatabaseAsync(databasePath));
    }

    public async Task SaveAsync(LocationRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var database = await _database.Value;
        await database.InsertAsync(record);
    }

    public async Task<IReadOnlyList<LocationRecord>> GetRecentAsync(TimeSpan period, int limit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        var database = await _database.Value;
        var cutoffUtc = DateTime.UtcNow.Subtract(period);

        return await database.Table<LocationRecord>()
            .Where(record => record.RecordedAtUtc >= cutoffUtc)
            .OrderByDescending(record => record.RecordedAtUtc)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<int> GetCountAsync()
    {
        var database = await _database.Value;
        return await database.Table<LocationRecord>().CountAsync();
    }

    public async Task<int> GetCountSinceAsync(DateTime utcStart)
    {
        var database = await _database.Value;
        return await database.Table<LocationRecord>()
            .Where(record => record.RecordedAtUtc >= utcStart)
            .CountAsync();
    }

    private static async Task<SQLiteAsyncConnection> InitializeDatabaseAsync(string databasePath)
    {
        var database = new SQLiteAsyncConnection(databasePath);
        await database.CreateTableAsync<LocationRecord>();
        return database;
    }
}
