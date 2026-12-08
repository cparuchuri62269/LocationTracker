using LocationTracker.Models;

namespace LocationTracker.Services;

public interface ILocationStore
{
    Task SaveAsync(LocationRecord record);

    Task<IReadOnlyList<LocationRecord>> GetRecentAsync(TimeSpan period, int limit);

    Task<int> GetCountAsync();

    Task<int> GetCountSinceAsync(DateTime utcStart);
}
