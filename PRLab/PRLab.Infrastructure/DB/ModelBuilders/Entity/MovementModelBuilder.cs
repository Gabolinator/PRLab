using Microsoft.EntityFrameworkCore;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Infrastructure.DB.ModelBuilders.Entity;

public static class MovementModelBuilder
{
    public static void AddMovementTableModels(this ModelBuilder modelBuilder)
    {
        modelBuilder.CreateMovementTableModel();
        modelBuilder.CreateMovementPatternTagTableModel();
        modelBuilder.CreateMovementMuscleTableModel();
        modelBuilder.CreateMovementEquipmentRequirementTableModel();
        modelBuilder.CreateMovementAllowedWorkTargetTableModel();
        modelBuilder.CreateMovementExecutionPositionTableModel();
    }

    private static void CreateMovementExecutionPositionTableModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MovementExecutionPosition>(position =>
        {
            position.ToTable("MovementExecutionPosition", table =>
                table.HasCheckConstraint("CK_MovementExecutionPosition_PositionType", "\"PositionType\" BETWEEN 0 AND 7"));
            position.HasKey(item => item.Id);
            position.HasAlternateKey(item => new { item.MovementId, item.Id });
            position.HasIndex(item => new { item.MovementId, item.NameKey }).IsUnique();
            position.Property(item => item.Id)
                .HasConversion(id => id.Value, value => MovementExecutionPositionId.FromGuid(value))
                .ValueGeneratedNever();
            position.Property(item => item.MovementId)
                .HasConversion(id => id.Value, value => MovementId.FromGuid(value));
            position.Property(item => item.Name).HasMaxLength(150).IsRequired();
            position.Property(item => item.NameKey).HasMaxLength(150).IsRequired();
            position.Property(item => item.PositionType).HasConversion<int>();
        });
    }

    public static void CreateMovementTableModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Movement>(movement =>
        {
            movement.ToTable("Movement");

            movement.HasKey(movement => movement.Id);

            movement.Ignore(item => item.DefaultPausePositionId);
            movement.Ignore(item => item.DefaultPausePosition);
            movement.Ignore(item => item.SupportsPause);
            movement.Ignore(item => item.SupportsIsometricHold);

            movement.HasMany(item => item.ExecutionPositions)
                .WithOne()
                .HasForeignKey(position => position.MovementId)
                .OnDelete(DeleteBehavior.Cascade);
            movement.Navigation(item => item.ExecutionPositions)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            movement.OwnsMany(item => item.DefaultExecutionPositions, defaults =>
            {
                defaults.ToTable("MovementDefaultExecutionPosition", table =>
                    table.HasCheckConstraint("CK_MovementDefaultExecutionPosition_Intent", "\"Intent\" IN ('Pause', 'IsometricHold')"));
                defaults.WithOwner().HasForeignKey("MovementId");
                defaults.HasKey("MovementId", nameof(MovementDefaultExecutionPosition.Intent));
                defaults.Property(item => item.Intent).HasConversion<string>().HasMaxLength(32).ValueGeneratedNever();
                defaults.Property(item => item.PositionId)
                    .HasConversion(id => id.Value, value => MovementExecutionPositionId.FromGuid(value));
                defaults.HasOne<MovementExecutionPosition>()
                    .WithMany()
                    .HasForeignKey("MovementId", nameof(MovementDefaultExecutionPosition.PositionId))
                    .HasPrincipalKey(position => new { position.MovementId, position.Id })
                    .OnDelete(DeleteBehavior.NoAction);
            });
            movement.Navigation(item => item.DefaultExecutionPositions).UsePropertyAccessMode(PropertyAccessMode.Field);

            movement.Property(movement => movement.Id)
                .HasConversion(
                    movementId => movementId.Value,
                    value => MovementId.FromGuid(value))
                .ValueGeneratedNever();

            movement.Property(movement => movement.Name)
                .HasMaxLength(150)
                .IsRequired();

            movement.Property(movement => movement.NameKey)
                .HasMaxLength(150)
                .IsRequired();

            movement.Ignore(movement => movement.AllowedLoadTargetTypes);
            movement.PrimitiveCollection<List<LoadTargetType>>("allowedLoadTargetTypes")
                .HasColumnName(nameof(Movement.AllowedLoadTargetTypes))
                .IsRequired();

            movement.Property(movement => movement.MovementCategoryId)
                .HasConversion(
                    movementCategoryId => movementCategoryId.Value,
                    value => MovementCategoryId.FromGuid(value))
                .IsRequired();

            movement.Property(movement => movement.Technique)
                .HasConversion<string>()
                .HasMaxLength(32);

            movement.Property(movement => movement.Laterality)
                .HasConversion<string>()
                .HasMaxLength(80)
                .IsRequired();

            movement.Property(movement => movement.VariantOfId)
                .HasConversion<Guid?>(
                    movementId => movementId.HasValue ? movementId.Value.Value : null,
                    value => value.HasValue ? MovementId.FromGuid(value.Value) : null);

            movement.Property(movement => movement.PrimaryPattern)
                .HasConversion<string>()
                .HasMaxLength(80);

            movement.Property(movement => movement.DefaultWorkTargetType)
                .HasConversion<string>()
                .HasMaxLength(80)
                .IsRequired();

            movement.HasOne(movement => movement.Description)
                .WithMany()
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            movement.HasOne(movement => movement.MovementCategory)
                .WithMany()
                .HasForeignKey(movement => movement.MovementCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            movement.HasOne(movement => movement.VariantOf)
                .WithMany(movement => movement.Variants)
                .HasForeignKey(movement => movement.VariantOfId)
                .OnDelete(DeleteBehavior.Restrict);

            movement.OwnsOne(movement => movement.Audit, audit =>
            {
                audit.Property(auditInfo => auditInfo.CreatedAt)
                    .IsRequired();

                audit.Property(auditInfo => auditInfo.CreatedBy)
                    .HasConversion<Guid>(
                        userId => userId.Value,
                        value => UserId.FromGuid(value))
                    .IsRequired();

                audit.Property(auditInfo => auditInfo.UpdatedAt);

                audit.Property(auditInfo => auditInfo.UpdatedBy)
                    .HasConversion<Guid?>(
                        userId => userId.HasValue ? userId.Value.Value : null,
                        value => value.HasValue ? UserId.FromGuid(value.Value) : null);

                audit.Property(auditInfo => auditInfo.IsDeleted)
                    .HasColumnName("IsDeleted")
                    .IsRequired();

                audit.HasIndex(auditInfo => auditInfo.IsDeleted);

                audit.Property(auditInfo => auditInfo.DeletedAt);

                audit.Property(auditInfo => auditInfo.DeletedBy)
                    .HasConversion<Guid?>(
                        userId => userId.HasValue ? userId.Value.Value : null,
                        value => value.HasValue ? UserId.FromGuid(value.Value) : null);
            });

            movement.OwnsOne(movement => movement.Ownership, ownership =>
            {
                ownership.Property(ownershipInfo => ownershipInfo.Origin)
                    .HasColumnName("DataOrigin")
                    .HasConversion<string>()
                    .HasMaxLength(50)
                    .IsRequired();

                ownership.Property(ownershipInfo => ownershipInfo.OwnerUserId)
                    .HasColumnName("OwnerUserId")
                    .HasConversion<Guid?>(
                        userId => userId.HasValue ? userId.Value.Value : null,
                        value => value.HasValue ? UserId.FromGuid(value.Value) : null);

                ownership.HasIndex(ownershipInfo => ownershipInfo.Origin)
                    .HasDatabaseName("IX_Movement_DataOrigin");

                ownership.HasIndex(ownershipInfo => ownershipInfo.OwnerUserId)
                    .HasDatabaseName("IX_Movement_OwnerUserId");
            });
            
            movement.OwnsOne(movement => movement.Visibility, visibility =>
            {
                visibility.Property(visibilityInfo => visibilityInfo.Scope)
                    .HasColumnName("VisibilityScope")
                    .HasConversion<string>()
                    .HasMaxLength(50)
                    .IsRequired();

                visibility.HasIndex(visibilityInfo => visibilityInfo.Scope)
                    .HasDatabaseName("IX_Movement_VisibilityScope");
            });

            movement.Navigation(movement => movement.Patterns)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            movement.Navigation(movement => movement.Muscles)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            movement.Navigation(movement => movement.EquipmentRequirements)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            movement.Navigation(movement => movement.Variants)
                .UsePropertyAccessMode(PropertyAccessMode.Field);

            movement.Navigation(movement => movement.AllowedWorkTargets)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }

    public static void CreateMovementAllowedWorkTargetTableModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MovementAllowedWorkTarget>(allowedWorkTarget =>
        {
            allowedWorkTarget.ToTable("MovementAllowedWorkTarget");

            allowedWorkTarget.HasKey(allowedWorkTarget => new
            {
                allowedWorkTarget.MovementId,
                allowedWorkTarget.TargetType
            });

            allowedWorkTarget.Property(allowedWorkTarget => allowedWorkTarget.MovementId)
                .HasConversion(
                    movementId => movementId.Value,
                    value => MovementId.FromGuid(value))
                .IsRequired();

            allowedWorkTarget.Property(allowedWorkTarget => allowedWorkTarget.TargetType)
                .HasConversion<string>()
                .HasMaxLength(80)
                .IsRequired();

            allowedWorkTarget.HasOne<Movement>()
                .WithMany(movement => movement.AllowedWorkTargets)
                .HasForeignKey(allowedWorkTarget => allowedWorkTarget.MovementId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    public static void CreateMovementPatternTagTableModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MovementPatternTag>(movementPatternTag =>
        {
            movementPatternTag.ToTable("MovementPatternTag");

            movementPatternTag.HasKey(movementPatternTag => new
            {
                movementPatternTag.MovementId,
                movementPatternTag.Pattern
            });

            movementPatternTag.Property(movementPatternTag => movementPatternTag.MovementId)
                .HasConversion(
                    movementId => movementId.Value,
                    value => MovementId.FromGuid(value))
                .IsRequired();

            movementPatternTag.Property(movementPatternTag => movementPatternTag.Pattern)
                .HasConversion<string>()
                .HasMaxLength(80)
                .IsRequired();

            movementPatternTag.HasOne<Movement>()
                .WithMany(movement => movement.Patterns)
                .HasForeignKey(movementPatternTag => movementPatternTag.MovementId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    public static void CreateMovementMuscleTableModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MovementMuscle>(movementMuscle =>
        {
            movementMuscle.ToTable("MovementMuscle");

            movementMuscle.HasKey(movementMuscle => new
            {
                movementMuscle.MovementId,
                movementMuscle.MuscleId
            });

            movementMuscle.Property(movementMuscle => movementMuscle.MovementId)
                .HasConversion(
                    movementId => movementId.Value,
                    value => MovementId.FromGuid(value))
                .IsRequired();

            movementMuscle.Property(movementMuscle => movementMuscle.MuscleId)
                .HasConversion(
                    muscleId => muscleId.Value,
                    value => MuscleId.FromGuid(value))
                .IsRequired();

            movementMuscle.Property(movementMuscle => movementMuscle.Role)
                .HasConversion<string>()
                .HasMaxLength(80)
                .IsRequired();

            movementMuscle.HasOne(movementMuscle => movementMuscle.Movement)
                .WithMany(movement => movement.Muscles)
                .HasForeignKey(movementMuscle => movementMuscle.MovementId)
                .OnDelete(DeleteBehavior.Cascade);

            movementMuscle.HasOne(movementMuscle => movementMuscle.Muscle)
                .WithMany()
                .HasForeignKey(movementMuscle => movementMuscle.MuscleId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    public static void CreateMovementEquipmentRequirementTableModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MovementEquipmentRequirement>(requirement =>
        {
            requirement.ToTable("MovementEquipmentRequirement");

            requirement.HasKey(requirement => new
            {
                requirement.MovementId,
                requirement.EquipmentId,
                requirement.GroupKey,
                requirement.Kind
            });

            requirement.Property(requirement => requirement.MovementId)
                .HasConversion(
                    movementId => movementId.Value,
                    value => MovementId.FromGuid(value))
                .IsRequired();

            requirement.Property(requirement => requirement.EquipmentId)
                .HasConversion(
                    equipmentId => equipmentId.Value,
                    value => EquipmentId.FromGuid(value))
                .IsRequired();

            requirement.Property(requirement => requirement.GroupKey)
                .HasMaxLength(100)
                .IsRequired();

            requirement.Property(requirement => requirement.Kind)
                .HasConversion<string>()
                .HasMaxLength(80)
                .IsRequired();

            requirement.HasOne<Movement>()
                .WithMany(movement => movement.EquipmentRequirements)
                .HasForeignKey(requirement => requirement.MovementId)
                .OnDelete(DeleteBehavior.Cascade);

            requirement.HasOne(requirement => requirement.Equipment)
                .WithMany()
                .HasForeignKey(requirement => requirement.EquipmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    public static void AddMovementIndexes(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Movement>(movement =>
        {
            movement.HasIndex(movement => movement.Name)
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");

            movement.HasIndex(movement => movement.NameKey)
                .IsUnique()
                .HasFilter("\"IsDeleted\" = false");

            movement.HasIndex(movement => movement.MovementCategoryId);

            movement.HasIndex(movement => movement.Laterality);

            movement.HasIndex(movement => movement.VariantOfId);

            movement.HasIndex(movement => movement.PrimaryPattern);

            movement.HasIndex("DescriptionId");

            movement.HasIndex(movement => movement.DefaultWorkTargetType);
        });

        modelBuilder.Entity<MovementPatternTag>(movementPatternTag =>
        {
            movementPatternTag.HasIndex(movementPatternTag => movementPatternTag.Pattern);
        });

        modelBuilder.Entity<MovementMuscle>(movementMuscle =>
        {
            movementMuscle.HasIndex(movementMuscle => movementMuscle.MuscleId);
            movementMuscle.HasIndex(movementMuscle => movementMuscle.Role);
        });

        modelBuilder.Entity<MovementEquipmentRequirement>(movementEquipment =>
        {
            movementEquipment.HasIndex(movementEquipment => movementEquipment.EquipmentId);
        });

        modelBuilder.Entity<MovementAllowedWorkTarget>(allowedWorkTarget =>
        {
            allowedWorkTarget.HasIndex(allowedWorkTarget => allowedWorkTarget.TargetType);
        });
    }
}
