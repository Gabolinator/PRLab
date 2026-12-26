using PRLab.Application.Models.Import;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.DB.Seeding.Factory;
using PRLab.Application.Interface.DB.Seeding.Factory.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.Validation;

namespace PRLab.ImportExport.FromJson.Factory;

public sealed class JsonMovementCategoryImportFactory(
    ISystemUserProvider userService,
    ISeedJsonSource? source)
    : BaseJsonImportFactory<MovementCategory, MovementCategoryImportJsonDto>(userService, source),
        IMovementCategorySeedFactory
{
    protected override EntityType Entity =>
        EntityType.MovementCategory;

    public IReadOnlyList<EntityImportCandidate<MovementCategory>> CreateInitialData(
        SeedExecutionOptions options)
    {
        return CreateSeedItems(options);
    }

    public override EntityImportCandidate<MovementCategory> CreateImportCandidate(
        ImportExecutionOptions options,
        MovementCategoryImportJsonDto seedDto)
    {
        ArgumentNullException.ThrowIfNull(options);

        Validate(seedDto);

        var description = seedDto.Description is null
            ? Description.None()
            : seedDto.Description.ToDescription();

        var shouldUseSeedId =
            seedDto.Id.HasValue &&
            !options.IgnoreTopLevelIds;

        var movementCategory = shouldUseSeedId
            ? CreateMovementCategoryWithId(options, seedDto, description)
            : CreateMovementCategory(options, seedDto, description);

        return new EntityImportCandidate<MovementCategory>(
            SeedKeyGenerator.GenerateMovementCategoryKey(movementCategory),
            movementCategory,
            options.ResolveAction(seedDto.Action));
    }

    public override void Validate(MovementCategoryImportJsonDto seedDto)
        => MovementCategoryImportValidator.Validate(seedDto);

    private MovementCategory CreateMovementCategory(
        ImportExecutionOptions options,
        MovementCategoryImportJsonDto seedDto,
        Description description)
    {
        return seedDto.Origin switch
        {
            DataOrigin.BuiltIn => MovementCategory.NewBuiltIn(
                seedDto.Name,
                seedDto.BaseMovementCategory,
                description,
                GetActor(options),
                seedDto.VisibilityScope),

            DataOrigin.UserCreated => MovementCategory.NewUserCreated(
                seedDto.Name,
                seedDto.BaseMovementCategory,
                description,
                GetDestinationOwner(options, seedDto),
                seedDto.VisibilityScope, createdBy: GetActor(options)),

            DataOrigin.Imported => MovementCategory.NewImported(
                seedDto.Name,
                seedDto.BaseMovementCategory,
                description,
                GetDestinationOwner(options, seedDto),
                seedDto.VisibilityScope, createdBy: GetActor(options)),

            DataOrigin.CoachCreated => MovementCategory.NewCoachCreated(
                seedDto.Name,
                seedDto.BaseMovementCategory,
                description,
                GetDestinationOwner(options, seedDto),
                seedDto.VisibilityScope, createdBy: GetActor(options)),

            _ => throw new ArgumentOutOfRangeException(
                nameof(seedDto),
                seedDto.Origin,
                $"{Entity} seed '{seedDto.Name}' has unsupported data origin.")
        };
    }

    private MovementCategory CreateMovementCategoryWithId(
        ImportExecutionOptions options,
        MovementCategoryImportJsonDto seedDto,
        Description description)
    {
        var id = MovementCategoryId.FromGuid(seedDto.Id!.Value);

        return seedDto.Origin switch
        {
            DataOrigin.BuiltIn => MovementCategory.NewBuiltInWithId(
                id,
                seedDto.Name,
                seedDto.BaseMovementCategory,
                description,
                GetActor(options),
                seedDto.VisibilityScope),

            _ => throw new InvalidOperationException(
                $"{Entity} seed '{seedDto.Name}' has a fixed Id but is not BuiltIn. " +
                "Only built-in seed data should use stable seed ids for now.")
        };
    }

}
