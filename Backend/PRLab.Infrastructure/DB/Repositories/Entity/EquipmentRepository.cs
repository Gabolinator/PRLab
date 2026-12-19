using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.Infrastructure.DB.Repositories.Entity;

public sealed class EquipmentRepository(
    PRLabPgDBContext db) : IEquipmentRepository
{
    public async Task<Equipment?> GetByIdAsync(
        EquipmentId id,
        CancellationToken ct)
    {
        ValidateId(id);

        return await BaseEquipmentReadQuery()
            .FirstOrDefaultAsync(
                equipment => equipment.Id == id,
                ct);
    }

    public async Task<Equipment?> GetTrackedByIdAsync(
        EquipmentId id,
        CancellationToken ct)
    {
        ValidateId(id);

        return await BaseEquipmentWriteQuery()
            .WithAliases()
            .FirstOrDefaultAsync(
                equipment => equipment.Id == id,
                ct);
    }

    public async Task<Equipment?> GetByNameAsync(
        string name,
        CancellationToken ct)
    {
        DomainGuard.NotEmptyName(name, nameof(name));
        var nameKey = FormatingUtilities.NormalizeNameKey(name);
        var query = BaseEquipmentReadQuery();
        var canonical = await query.FirstOrDefaultAsync(equipment => equipment.NameKey == nameKey, ct);
        if (canonical is not null)
        {
            return canonical;
        }

        var aliasMatches = await query
            .Where(equipment => equipment.Aliases.Any(relation => relation.AliasValueKey == nameKey))
            .Take(2)
            .ToListAsync(ct);

        return aliasMatches.Count == 1 ? aliasMatches[0] : null;
    }

    public async Task<IReadOnlyCollection<Equipment>> ListAsync(
        CancellationToken ct)
    {
        return await BaseEquipmentReadQuery()
            .OrderBy(equipment => equipment.Name)
            .ToListAsync(ct);
    }

    public Task<IReadOnlyCollection<Equipment>> ListWithAliasesAsync(CancellationToken ct) =>
        ListAsync(ct);

    public async Task<int> CountAsync(
        CancellationToken ct)
    {
        return await BaseEquipmentLookupQuery()
            .CountAsync(ct);
    }

    public async Task<Equipment> CreateAsync(
        Equipment equipment,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(equipment);

        await db.Equipments.AddAsync(equipment, ct);
        await db.SaveChangesAsync(ct);

        return equipment;
    }

    public async Task<Equipment> UpdateAsync(
        Equipment equipment,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        ValidateId(equipment.Id);

        if (db.Entry(equipment).State == EntityState.Detached)
        {
            throw new InvalidOperationException(
                "Equipment must be loaded with GetByIdForUpdateAsync " +
                "before it can be updated.");
        }

        await db.SaveChangesAsync(ct);

        return equipment;
    }

    public async Task<bool> ExistsAsync(
        EquipmentId id,
        CancellationToken ct)
    {
        ValidateId(id);

        return await BaseEquipmentLookupQuery()
            .AnyAsync(
                equipment => equipment.Id == id,
                ct);
    }

    public async Task<bool> HasDependenciesAsync(EquipmentId id, CancellationToken ct)
    {
        ValidateId(id);
        if (await db.Movements.AnyAsync(movement => movement.EquipmentRequirements.Any(requirement => requirement.EquipmentId == id), ct))
        {
            return true;
        }

        var exerciseSteps = await db.Set<ExerciseSteps>().AsNoTracking().ToListAsync(ct);
        if (exerciseSteps.Any(step =>
                step.EquipmentConfigurations.Any(configuration => configuration.EquipmentId == id) ||
                step.AssistanceConfigurations.Any(configuration => configuration.EquipmentId == id)))
        {
            return true;
        }

        var steps = await db.WorkoutBlockSegmentSteps.AsNoTracking().Where(step => step.Prescription != null).ToListAsync(ct);
        return steps.Any(step =>
            step.Prescription!.EquipmentConfigurationOverrides.Any(item => item.Configuration.EquipmentId == id) ||
            step.Prescription.AssistanceOverrides.Any(item => item.Configurations.Any(configuration => configuration.EquipmentId == id)));
    }

    public async Task<bool> NameExistsAsync(
        string name,
        EquipmentId? excludedEquipmentId,
        CancellationToken ct)
    {
        ValidateName(name);

        if (excludedEquipmentId.HasValue)
        {
            ValidateId(excludedEquipmentId.Value);
        }

        var nameKey = FormatingUtilities.NormalizeNameKey(name);

        return await BaseEquipmentLookupQuery()
            .AnyAsync(
                equipment =>
                    equipment.NameKey == nameKey &&
                    (!excludedEquipmentId.HasValue ||
                     equipment.Id != excludedEquipmentId.Value),
                ct);
    }

    private IQueryable<Equipment> BaseEquipmentReadQuery()
    {
        return db.Equipments
            .ForFullRead()
            .WithAliases()
            .AsSplitQuery();
    }

    private IQueryable<Equipment> BaseEquipmentWriteQuery()
    {
        return db.Equipments
            .ForFullWrite();
    }

    private IQueryable<Equipment> BaseEquipmentLookupQuery()
    {
        return db.Equipments
            .ActiveOnly()
            .AsNoTracking();
    }

    private static void ValidateId(EquipmentId id)
        => DomainGuard.ValidRequiredId(id, nameof(id));
    

    private static void ValidateName(string name)
        => DomainGuard.NotEmptyName(name, nameof(name));
}
