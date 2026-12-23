namespace PRLab.ApiClient.Management;

// Match the API contract, including combined assistance effects.
[Flags]
public enum AssistanceEffect
{
    None = 0,
    Stability = 1,
    ForceReduction = 2
}
