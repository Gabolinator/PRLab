using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Infrastructure.DB.ModelBuilders.Entity;

internal static class AssistanceModelBuilder
{
    public static void MapConfigurations<TOwner>(
        OwnedNavigationBuilder<TOwner, AssistanceConfiguration> configuration,
        string tableName,
        params string[] ownerKey)
        where TOwner : class
    {
        configuration.ToTable(tableName, table =>
        {
            table.HasCheckConstraint($"CK_{tableName}_Effect", "\"Effect\" BETWEEN 0 AND 3");
            table.HasCheckConstraint($"CK_{tableName}_Mechanism",
                "\"Mechanism\" = 'SelfSupport' OR (\"Mechanism\" = 'Equipment' AND \"EquipmentId\" IS NOT NULL) " +
                "OR (\"Mechanism\" = 'Partner' AND \"EquipmentId\" IS NULL)");
        });
        configuration.WithOwner().HasForeignKey(ownerKey);
        configuration.Property<Guid>("Id").ValueGeneratedOnAdd();
        configuration.HasKey("Id");
        configuration.Property(item => item.Mechanism).HasConversion<string>().HasMaxLength(24);
        configuration.Property(item => item.Effect).HasConversion<int>();
        configuration.Property(item => item.EquipmentId).HasConversion(
            id => id!.Value.Value, value => EquipmentId.FromGuid(value));
        configuration.Property(item => item.Instructions).HasMaxLength(AssistanceConfiguration.MaxInstructionsLength);
        configuration.HasOne<Equipment>().WithMany()
            .HasForeignKey(item => item.EquipmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
