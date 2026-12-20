namespace CommerceAPI.Application.Constants;

public static class CacheDurations
{
    public static readonly TimeSpan Product =
        TimeSpan.FromMinutes(5);

    public static readonly TimeSpan ProductNotFound =
        TimeSpan.FromSeconds(30);

    public static TimeSpan WithJitter(TimeSpan duration)

    {
        return duration.Add(
            TimeSpan.FromSeconds(Random.Shared.Next(0, 61)));
    }
}