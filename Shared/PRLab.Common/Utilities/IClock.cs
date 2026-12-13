namespace PRLab.Common.Utilities;

public interface IClock
{
    public DateTimeOffset UtcNow { get; }
}