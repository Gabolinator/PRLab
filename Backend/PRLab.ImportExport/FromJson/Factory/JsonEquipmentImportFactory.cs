using PRLab.Application.Models.Import;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.Validation;

namespace PRLab.ImportExport.FromJson.Factory;

public sealed class JsonEquipmentImportFactory(
    ISystemUserProvider userService,
    ISeedJsonSource? source)
    : BaseJsonImportFactory<Equipment, EquipmentImportJsonDto>(userService, source),
        IEquipmentSeedFactory
{
    protected override EntityType Entity =>
        EntityType.Equipment;

    public IReadOnlyList<EntityImportCandidate<Equipment>> CreateInitialData(SeedExecutionOptions options)
    {
        return CreateSeedItems(options);
    }

    public override EntityImportCandidate<Equipment> CreateImportCandidate(ImportExecutionOptions options, EquipmentImportJsonDto seedDto)
    {
        Validate(seedDto);
        
        var description = seedDto.Description is null
            ? Description.None()
            : seedDto.Description.ToDescription();

        var shouldUseSeedId =
            seedDto.Id.HasValue &&
            !options.IgnoreTopLevelIds;

        var equipment = shouldUseSeedId
            ? CreateEquipmentWithId(options, seedDto, description)
            : CreateEquipment(options, seedDto, description);

        foreach (var alias in seedDto.Aliases ?? [])
        {
            equipment.AddAlias(alias);
        }

        return new EntityImportCandidate<Equipment>(
            SeedKeyGenerator.GenerateEquipmentKey(equipment),
            equipment,
            options.ResolveAction(seedDto.Action));
    }

    public override void Validate(EquipmentImportJsonDto seedDto)
        => EquipmentImportValidator.Validate(seedDto);

    private Equipment CreateEquipment(
        ImportExecutionOptions options,
        EquipmentImportJsonDto seedDto,
        Description description)
    {
        return seedDto.Origin switch
        {
            DataOrigin.BuiltIn => Equipment.NewBuiltIn(
                seedDto.Name,
                description,
                GetActor(options),
                seedDto.VisibilityScope,
                seedDto.SupportedConfigurationTypes),

            DataOrigin.UserCreated => Equipment.NewUserCreated(
                seedDto.Name,
                description,
                GetDestinationOwner(options, seedDto),
                seedDto.VisibilityScope,
                seedDto.SupportedConfigurationTypes, createdBy: GetActor(options)),

            DataOrigin.Imported => Equipment.NewImported(
                seedDto.Name,
                description,
                GetDestinationOwner(options, seedDto),
                seedDto.VisibilityScope,
                seedDto.SupportedConfigurationTypes, createdBy: GetActor(options)),

            DataOrigin.CoachCreated => Equipment.NewCoachCreated(
                seedDto.Name,
                description,
                GetDestinationOwner(options, seedDto),
                seedDto.VisibilityScope,
                seedDto.SupportedConfigurationTypes, createdBy: GetActor(options)),

            _ => throw new ArgumentOutOfRangeException(
                nameof(seedDto),
                seedDto.Origin,
                $"{Entity} seed '{seedDto.Name}' has unsupported data origin.")
        };
    }

    private Equipment CreateEquipmentWithId(
        ImportExecutionOptions options,
        EquipmentImportJsonDto seedDto,
        Description description)
    {
        var id = EquipmentId.FromGuid(seedDto.Id!.Value);

        return seedDto.Origin switch
        {
            DataOrigin.BuiltIn => Equipment.NewBuiltInWithId(
                id,
                seedDto.Name,
                description,
                GetActor(options),
                seedDto.VisibilityScope,
                seedDto.SupportedConfigurationTypes),

            _ => throw new InvalidOperationException(
                $"{Entity} seed '{seedDto.Name}' has a fixed Id but is not BuiltIn. " +
                "Only built-in seed data should use stable seed ids for now.")
        };
    }

}
