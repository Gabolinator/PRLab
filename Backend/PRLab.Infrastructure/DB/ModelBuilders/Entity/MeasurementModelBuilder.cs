using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.Infrastructure.DB.ModelBuilders.Entity;

internal static class MeasurementModelBuilder
{
    public static void ConfigureTarget<TOwner>(OwnedNavigationBuilder<TOwner, MeasurementTarget> target) where TOwner : class
    {
        target.Property(value => value.Type).HasConversion<string>();
        target.Property(value => value.Aggregation).HasConversion<string>();
        target.Property(value => value.Level).HasConversion<string>();
        target.Property(value => value.Value).HasPrecision(18, 4);
        target.OwnsOne(value => value.Range, range =>
        {
            range.Property(value => value.MinValue).HasPrecision(18, 4);
            range.Property(value => value.MaxValue).HasPrecision(18, 4);
        });
        target.OwnsOne(value => value.PaceTarget, pace => pace.Property(value => value.Unit).HasConversion<string>());
    }

    public static void ConfigureOverride<TOwner>(OwnedNavigationBuilder<TOwner, MeasurementOverride> item) where TOwner : class
    {
        item.Property(value => value.Type).HasConversion<string>();
        item.Property(value => value.Aggregation).HasConversion<string>();
        item.Property(value => value.ExerciseStepId).HasConversion(
            id => id!.Value.Value, value => ExerciseStepsId.FromGuid(value));
        item.OwnsOne(value => value.Target, ConfigureTarget);
    }
}
