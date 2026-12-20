namespace PRLab.ApiClient.Management;

// Match the flags in the API contract, including combined position classifications.
[Flags]
public enum MovementPositionType
{
    None = 0,
    Start = 1,
    Intermediate = 2,
    End = 4
}
