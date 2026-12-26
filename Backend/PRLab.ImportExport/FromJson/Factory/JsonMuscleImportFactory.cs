using PRLab.Application.Models.Import;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity.Muscle;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos.Muscle;
using PRLab.ImportExport.FromJson.Relations.Interface;
using PRLab.ImportExport.Validation;

namespace PRLab.ImportExport.FromJson.Factory;

public sealed class JsonMuscleImportFactory(
    ISystemUserProvider userService,
    ISeedJsonSource? source,
    IMuscleAntagonistImportRelationResolver antagonistRelationResolver)
    : BaseJsonImportFactory<Muscle, MuscleImportJsonDto>(userService, source),
        IMuscleSeedFactory,
        IMuscleAntagonistSeedFactory
{
    protected override EntityType Entity => EntityType.Muscle;

    public IReadOnlyList<EntityImportCandidate<Muscle>> CreateInitialData(
        SeedExecutionOptions options)
    {
        return CreateSeedItems(options);
    }

    public override EntityImportCandidate<Muscle> CreateImportCandidate(
        ImportExecutionOptions options,
        MuscleImportJsonDto seedDto)
    {
        ArgumentNullException.ThrowIfNull(options);

        Validate(seedDto);

        var description = seedDto.Description is null
            ? Description.None()
            : seedDto.Description.ToDescription();

        var shouldUseSeedId =
            seedDto.Id.HasValue &&
            !options.IgnoreTopLevelIds;

        var muscle = shouldUseSeedId
            ? Muscle.NewWithId(
                MuscleId.FromGuid(seedDto.Id!.Value),
                seedDto.Name,
                seedDto.LatinName,
                seedDto.BodySection,
                description,
                GetActor(options))
            : Muscle.New(
                seedDto.Name,
                seedDto.LatinName,
                seedDto.BodySection,
                description,
                GetActor(options));

        ApplyFunctions(muscle, seedDto.Functions);
        
        foreach (var alias in seedDto.Aliases ?? [])
        {
            muscle.AddAlias(alias);
        }

        return new EntityImportCandidate<Muscle>(
            SeedKeyGenerator.GenerateMuscleKey(muscle),
            muscle,
            options.ResolveAction(seedDto.Action));
    }
    
    public override void Validate(MuscleImportJsonDto seedDto)
        => MuscleImportValidator.Validate(seedDto);

    public IReadOnlyList<SeedRelationItem<MuscleId>> CreateInitialData(
        SeedExecutionOptions options,
        MuscleSeedCatalog muscleCatalog)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(muscleCatalog);

        var seedDtos = LoadSeedDtos();

        return antagonistRelationResolver.Resolve(
            options,
            seedDtos,
            muscleCatalog);
    }
    
    private static void ApplyFunctions(
        Muscle muscle,
        IReadOnlyCollection<MuscleFunctionImportJsonDto> functions)
    {
        ArgumentNullException.ThrowIfNull(muscle);
        ArgumentNullException.ThrowIfNull(functions);
        
        foreach (var functionDto in functions)
        {
            muscle.AddFunction(
                functionDto.Function,
                functionDto.Role);
        }
    }
}