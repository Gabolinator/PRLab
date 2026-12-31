namespace PRLab.UI.Models.Sliders;

public sealed record SliderDragOptions
{
    /// <summary>Inertial deceleration in rem per second squared.</summary>
    public double InertiaDeceleration { get; init; } = 70;

    /// <summary>Minimum forward release speed in rem per second required to start inertia.</summary>
    public double MinimumInertiaVelocity { get; init; } = 8;

    /// <summary>Time window in milliseconds used to estimate release velocity.</summary>
    public int VelocitySampleWindowMilliseconds { get; init; } = 100;
}
