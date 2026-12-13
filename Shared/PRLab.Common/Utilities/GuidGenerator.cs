namespace PRLab.Common.Utilities;

public class GuidGenerator
{
    public Guid New() => Guid.NewGuid();
    
    public Guid Empty => Guid.Empty;
}