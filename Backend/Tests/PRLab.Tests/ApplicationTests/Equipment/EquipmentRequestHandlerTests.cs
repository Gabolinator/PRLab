using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Features.Visibility;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Results;
using PRLab.Application.Services.Visibility;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;
using EquipmentEntity = PRLab.Domain.Model.Entity.Equipment;

namespace PRLab.Tests.ApplicationTests.Equipment;

public sealed class EquipmentRequestHandlerTests
{
    [Fact]
    public async Task Queries_WhenRequestedThroughMediator_ShouldReturnEquipmentAndMissingResult()
    {
        var equipment = EquipmentEntity.NewBuiltIn("Barbell", Description.None());
        var repository = new RepositoryProbe(equipment);
        var user = new CurrentUserProbe(null);
        using var services = EquipmentTestServices.Create(repository, user);
        var sender = services.GetRequiredService<ISender>();
        using var cancellation = new CancellationTokenSource();

        (await sender.Send(new GetEquipmentQuery(equipment.Id), cancellation.Token)).Should().BeSameAs(equipment);
        (await sender.Send(new GetEquipmentQuery(EquipmentId.New()), cancellation.Token)).Should().BeNull();
        (await sender.Send(new ListEquipmentQuery(), cancellation.Token)).Should().Equal(equipment);

        repository.Tokens.Should().Equal(cancellation.Token, cancellation.Token, cancellation.Token);
        user.Tokens.Should().BeEmpty();
    }

    [Fact]
    public async Task Create_WhenValid_ShouldInvokeDomainFactoryAndPersistWithCurrentOwner()
    {
        var owner = User.New("Owner", UserRole.User);
        var repository = new RepositoryProbe();
        var user = new CurrentUserProbe(owner);
        using var services = EquipmentTestServices.Create(repository, user);
        var sender = services.GetRequiredService<ISender>();
        using var cancellation = new CancellationTokenSource();

        var result = await sender.Send(new CreateEquipmentCommand(
            " Kettlebell ", " A description ", LocalizationHelper.Language.FR, VisibilityScope.Shared, [" KB ", "Kettle bell"]), cancellation.Token);

        result.Success.Should().BeTrue();
        var equipment = result.Value!;
        repository.Entries.Should().ContainSingle().Which.Should().BeSameAs(equipment);
        equipment.Name.Should().Be("Kettlebell");
        equipment.Description.GetContent(LocalizationHelper.Language.FR).Should().Be("A description");
        equipment.Aliases.Select(relation => relation.Alias.Value).Should().BeEquivalentTo(["KB", "Kettle bell"]);
        equipment.Ownership.IsOwnedBy(owner).Should().BeTrue();
        equipment.Visibility.Scope.Should().Be(VisibilityScope.Shared);
        equipment.Audit.CreatedBy.Should().Be(owner.Id);
        equipment.Audit.UpdatedAt.Should().BeNull();
        repository.Tokens.Should().Equal(cancellation.Token, cancellation.Token);
        user.Tokens.Should().Equal(cancellation.Token);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Create_WhenAliasesOmittedOrEmpty_ShouldCreateWithoutAliases(bool explicitEmpty)
    {
        var repository = new RepositoryProbe();
        using var services = EquipmentTestServices.Create(repository, new CurrentUserProbe(User.Admin()));
        var sender = services.GetRequiredService<ISender>();

        var result = await sender.Send(new CreateEquipmentCommand("Kettlebell", Aliases: explicitEmpty ? [] : null));

        result.Success.Should().BeTrue();
        result.Value!.Aliases.Should().BeEmpty();
        result.Value.Audit.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public async Task Create_WhenNameConflicts_ShouldFailBeforeResolvingUserOrPersisting()
    {
        var existing = EquipmentEntity.NewBuiltIn("Kettlebell", Description.None());
        var repository = new RepositoryProbe(existing);
        var user = new CurrentUserProbe(null);
        using var services = EquipmentTestServices.Create(repository, user);

        var result = await services.GetRequiredService<ISender>().Send(new CreateEquipmentCommand("kettle bell"));

        result.Success.Should().BeFalse();
        result.Error!.Kind.Should().Be(ApplicationErrorKind.Conflict);
        result.Error.Message.Should().Be("An equipment with this name already exists.");
        repository.CreateCount.Should().Be(0);
        user.Tokens.Should().BeEmpty();
    }

    [Fact]
    public async Task Create_WhenNoCurrentUser_ShouldReturnUnauthorizedWithoutPersisting()
    {
        var repository = new RepositoryProbe();
        using var services = EquipmentTestServices.Create(repository);

        var result = await services.GetRequiredService<ISender>().Send(new CreateEquipmentCommand("Kettlebell"));

        result.Success.Should().BeFalse();
        result.Error!.Kind.Should().Be(ApplicationErrorKind.Unauthorized);
        result.Value.Should().BeNull();
        repository.CreateCount.Should().Be(0);
    }

    [Fact]
    public async Task Create_WhenAliasesAreInvalid_ShouldReturnFieldErrorsWithoutPersisting()
    {
        var repository = new RepositoryProbe();
        using var services = EquipmentTestServices.Create(repository, new CurrentUserProbe(User.Admin()));

        var result = await services.GetRequiredService<ISender>().Send(new CreateEquipmentCommand("Kettlebell", Aliases: ["KB", "k-b"]));

        result.Success.Should().BeFalse();
        result.Error!.Kind.Should().Be(ApplicationErrorKind.Validation);
        result.Error.ValidationErrors["aliases"].Should().ContainSingle().Which.Should().Contain("occurs more than once");
        repository.CreateCount.Should().Be(0);
    }

    [Fact]
    public async Task Update_WhenValid_ShouldPreserveOwnershipAndResolveAuditUserInApplication()
    {
        var owner = User.New("Owner", UserRole.User);
        var current = User.New("Updater", UserRole.User);
        var equipment = EquipmentEntity.NewUserCreated("Kettlebell", "Original description", owner, VisibilityScope.Private);
        equipment.AddAlias("KB");
        var repository = new RepositoryProbe(equipment);
        var user = new CurrentUserProbe(current);
        using var services = EquipmentTestServices.Create(repository, user);
        using var cancellation = new CancellationTokenSource();
        var command = new UpdateEquipmentCommand(equipment.Id, new EquipmentUpdate
        {
            Name = equipment.Name,
            Aliases = ["Cast iron bell"],
            UpdatedBy = owner
        });

        var result = await services.GetRequiredService<ISender>().Send(command, cancellation.Token);

        result.Success.Should().BeTrue();
        result.Value.Should().BeSameAs(equipment);
        equipment.Aliases.Select(relation => relation.Alias.Value).Should().Equal("Cast iron bell");
        equipment.Description.GetContent().Should().Be("Original description");
        equipment.Ownership.IsOwnedBy(owner).Should().BeTrue();
        equipment.Visibility.Scope.Should().Be(VisibilityScope.Private);
        equipment.Audit.UpdatedBy.Should().Be(current.Id);
        repository.UpdateCount.Should().Be(1);
        repository.Tokens.Should().Equal(cancellation.Token, cancellation.Token, cancellation.Token);
        user.Tokens.Should().Equal(cancellation.Token);
    }

    [Fact]
    public async Task Update_WhenCurrentUserMissing_ShouldPreserveExistingSystemAuditPolicy()
    {
        var equipment = EquipmentEntity.NewBuiltIn("Barbell", Description.None());
        var repository = new RepositoryProbe(equipment);
        using var services = EquipmentTestServices.Create(repository);

        var result = await services.GetRequiredService<ISender>().Send(new UpdateEquipmentCommand(equipment.Id,
            new EquipmentUpdate { Aliases = ["BB"] }));

        result.Success.Should().BeTrue();
        equipment.Audit.UpdatedBy.Should().Be(PredefinedUsers.System.Id);
        repository.UpdateCount.Should().Be(1);
    }

    [Fact]
    public async Task Update_WhenNameAndDescriptionChange_ShouldPreserveOmittedAliases()
    {
        var equipment = EquipmentEntity.NewBuiltIn("Barbell", "Original description");
        equipment.AddAlias("BB");
        var repository = new RepositoryProbe(equipment);
        using var services = EquipmentTestServices.Create(repository, new CurrentUserProbe(User.Admin()));

        var result = await services.GetRequiredService<ISender>().Send(new UpdateEquipmentCommand(equipment.Id,
            new EquipmentUpdate { Name = "Olympic barbell", DescriptionUpdate = DescriptionUpdate.New("Updated description") }));

        result.Success.Should().BeTrue();
        equipment.Name.Should().Be("Olympic barbell");
        equipment.Description.GetContent().Should().Be("Updated description");
        equipment.Aliases.Select(relation => relation.Alias.Value).Should().Equal("BB");
        repository.UpdateCount.Should().Be(1);
    }

    [Fact]
    public async Task Update_WhenMissingOrNameConflicts_ShouldNotPersist()
    {
        var existing = EquipmentEntity.NewBuiltIn("Barbell", Description.None());
        var other = EquipmentEntity.NewBuiltIn("Dumbbell", Description.None());
        var repository = new RepositoryProbe(existing, other);
        var user = new CurrentUserProbe(User.Admin());
        using var services = EquipmentTestServices.Create(repository, user);
        var sender = services.GetRequiredService<ISender>();

        var missing = await sender.Send(new UpdateEquipmentCommand(EquipmentId.New(), new EquipmentUpdate()));
        missing.Error!.Kind.Should().Be(ApplicationErrorKind.NotFound);
        var duplicate = await sender.Send(new UpdateEquipmentCommand(existing.Id, new EquipmentUpdate { Name = "Dumbbell" }));
        duplicate.Error!.Kind.Should().Be(ApplicationErrorKind.Conflict);
        duplicate.Error.Message.Should().Be("Another equipment with this name already exists.");
        repository.UpdateCount.Should().Be(0);
        user.Tokens.Should().BeEmpty();
    }

    [Fact]
    public async Task Update_WhenAliasValidationFails_ShouldPreserveAggregateAndReturnFieldError()
    {
        var equipment = EquipmentEntity.NewBuiltIn("Barbell", "Original description");
        equipment.AddAlias("BB");
        var originalAudit = equipment.Audit;
        var repository = new RepositoryProbe(equipment);
        using var services = EquipmentTestServices.Create(repository, new CurrentUserProbe(User.Admin()));

        var result = await services.GetRequiredService<ISender>().Send(new UpdateEquipmentCommand(equipment.Id,
            new EquipmentUpdate { Name = "Changed name", Aliases = ["BB", "---"] }));

        result.Error!.Kind.Should().Be(ApplicationErrorKind.Validation);
        result.Error.ValidationErrors.Should().ContainKey("aliases");
        equipment.Name.Should().Be("Barbell");
        equipment.Aliases.Select(relation => relation.Alias.Value).Should().Equal("BB");
        equipment.Audit.Should().Be(originalAudit);
        repository.UpdateCount.Should().Be(0);
    }

    [Fact]
    public async Task Create_WhenCancelled_ShouldPropagateCancellationWithoutConvertingItToAResult()
    {
        var repository = new RepositoryProbe();
        using var services = EquipmentTestServices.Create(repository, new CurrentUserProbe(User.Admin()));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var action = () => services.GetRequiredService<ISender>().Send(new CreateEquipmentCommand("Barbell"), cancellation.Token);
        await action.Should().ThrowAsync<OperationCanceledException>();
        repository.CreateCount.Should().Be(0);
    }

    [Fact]
    public async Task ChangeVisibility_WhenAuthorized_ShouldPersistOnlyMeaningfulChangesAndPropagateCancellation()
    {
        var owner = User.New("Owner");
        var equipment = EquipmentEntity.NewUserCreated("Barbell", "Description", owner);
        equipment.AddAlias("BB");
        var repository = new RepositoryProbe(equipment);
        var currentUser = new CurrentUserProbe(owner);
        var handler = new ChangeEntityVisibilityCommandHandler(new EntityVisibilityService(repository, null!, null!, null!, null!, currentUser));
        var command = new ChangeEntityVisibilityCommand(EntityType.Equipment, equipment.Id.Value, VisibilityScope.Public);
        using var cancellation = new CancellationTokenSource();
        var originalOwnership = equipment.Ownership;
        var originalAudit = equipment.Audit;

        var result = await handler.Handle(command, cancellation.Token);
        result.Success.Should().BeTrue();
        result.Value.Should().BeTrue();
        equipment.Visibility.Scope.Should().Be(VisibilityScope.Public);
        equipment.Ownership.Should().Be(originalOwnership);
        equipment.Audit.CreatedBy.Should().Be(originalAudit.CreatedBy);
        equipment.Audit.UpdatedBy.Should().Be(owner.Id);
        equipment.Audit.UpdatedAt.Should().NotBeNull();
        equipment.Name.Should().Be("Barbell");
        equipment.Aliases.Select(relation => relation.Alias.Value).Should().Equal("BB");
        var updatedAudit = equipment.Audit;

        var repeated = await handler.Handle(command, cancellation.Token);
        repeated.Success.Should().BeTrue();
        repeated.Value.Should().BeFalse();
        equipment.Audit.Should().Be(updatedAudit);
        repository.UpdateCount.Should().Be(1);
        repository.Tokens.Should().OnlyContain(token => token == cancellation.Token);
        currentUser.Tokens.Should().OnlyContain(token => token == cancellation.Token);
    }

    [Fact]
    public async Task ChangeVisibility_WhenForbiddenOrInvalid_ShouldNotMutateOrPersist()
    {
        var owner = User.New("Owner");
        var equipment = EquipmentEntity.NewUserCreated("Barbell", "Description", owner);
        var builtIn = EquipmentEntity.NewBuiltIn("Built-in", "Description");
        var repository = new RepositoryProbe(equipment, builtIn);
        var otherUser = new CurrentUserProbe(User.New("Other"));
        var handler = new ChangeEntityVisibilityCommandHandler(new EntityVisibilityService(repository, null!, null!, null!, null!, otherUser));
        var command = new ChangeEntityVisibilityCommand(EntityType.Equipment, equipment.Id.Value, VisibilityScope.Public);
        (await handler.Handle(command, default)).Error!.Kind.Should().Be(ApplicationErrorKind.NotFound);
        (await handler.Handle(command with { EntityId = builtIn.Id.Value }, default)).Error!.Kind.Should().Be(ApplicationErrorKind.Forbidden);
        (await handler.Handle(command with { EntityType = EntityType.User }, default)).Error!.Kind.Should().Be(ApplicationErrorKind.Validation);
        (await handler.Handle(command with { VisibilityScope = (VisibilityScope)999 }, default)).Error!.Kind.Should().Be(ApplicationErrorKind.Validation);

        var adminHandler = new ChangeEntityVisibilityCommandHandler(new EntityVisibilityService(repository, null!, null!, null!, null!, new CurrentUserProbe(User.Admin())));
        var invalid = await adminHandler.Handle(command with { EntityId = builtIn.Id.Value, VisibilityScope = VisibilityScope.Private }, default);
        invalid.Error!.ValidationErrors.Should().ContainKey("visibilityScope");
        var anonymousHandler = new ChangeEntityVisibilityCommandHandler(new EntityVisibilityService(repository, null!, null!, null!, null!, new CurrentUserProbe(null)));
        (await anonymousHandler.Handle(command, default)).Error!.Kind.Should().Be(ApplicationErrorKind.Unauthorized);
        repository.UpdateCount.Should().Be(0);
        equipment.Visibility.Scope.Should().Be(VisibilityScope.Private);
        builtIn.Visibility.Scope.Should().Be(VisibilityScope.Public);
    }

    [Fact]
    public async Task DeleteEquipment_WhenAuthorizedAndUnreferenced_ShouldSoftDelete()
    {
        var owner = User.New("Owner");
        var equipment = EquipmentEntity.NewUserCreated("Barbell", "Description", owner);
        var repository = new RepositoryProbe(equipment);
        using var services = EquipmentTestServices.Create(repository, new CurrentUserProbe(owner));
        var sender = services.GetRequiredService<ISender>();
        repository.HasDependencies = true;
        (await sender.Send(new DeleteEquipmentCommand(equipment.Id))).Error!.Kind.Should().Be(ApplicationErrorKind.Conflict);
        equipment.Audit.IsDeleted.Should().BeFalse();
        repository.UpdateCount.Should().Be(0);
        repository.HasDependencies = false;
        (await sender.Send(new DeleteEquipmentCommand(equipment.Id))).Success.Should().BeTrue();
        equipment.Audit.IsDeleted.Should().BeTrue();
        equipment.Audit.DeletedBy.Should().Be(owner.Id);
        repository.UpdateCount.Should().Be(1);
    }

    [Fact]
    public async Task DeleteEquipment_WhenUnauthorized_ShouldPreserveEquipment()
    {
        var equipment = EquipmentEntity.NewBuiltIn("Barbell", "Description");
        var repository = new RepositoryProbe(equipment);
        using var services = EquipmentTestServices.Create(repository, new CurrentUserProbe(User.New("Other")));
        var result = await services.GetRequiredService<ISender>().Send(new DeleteEquipmentCommand(equipment.Id));
        result.Error!.Kind.Should().Be(ApplicationErrorKind.Forbidden);
        equipment.Audit.IsDeleted.Should().BeFalse();
        repository.UpdateCount.Should().Be(0);
    }

    private sealed class RepositoryProbe(params EquipmentEntity[] equipments) : IEquipmentRepository
    {
        public bool HasDependencies { get; set; }
        public Task<bool> HasDependenciesAsync(EquipmentId id, CancellationToken ct) => Task.FromResult(HasDependencies);
        public List<EquipmentEntity> Entries { get; } = [..equipments];
        public List<CancellationToken> Tokens { get; } = [];
        public int CreateCount { get; private set; }
        public int UpdateCount { get; private set; }

        public Task<EquipmentEntity?> GetByIdAsync(EquipmentId id, CancellationToken ct) =>
            Complete<EquipmentEntity?>(Entries.SingleOrDefault(equipment => equipment.Id == id), ct);

        public Task<IReadOnlyCollection<EquipmentEntity>> ListAsync(CancellationToken ct) => Complete<IReadOnlyCollection<EquipmentEntity>>(Entries, ct);

        public Task<EquipmentEntity?> GetTrackedByIdAsync(EquipmentId id, CancellationToken ct) => GetByIdAsync(id, ct);

        public Task<bool> NameExistsAsync(string name, EquipmentId? excludedEquipmentId, CancellationToken ct) =>
            Complete(Entries.Any(equipment => equipment.Id != excludedEquipmentId && equipment.NameKey == FormatingUtilities.NormalizeNameKey(name)), ct);

        public Task<EquipmentEntity> CreateAsync(EquipmentEntity equipment, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            CreateCount++;
            Entries.Add(equipment);
            return Complete(equipment, ct);
        }

        public Task<EquipmentEntity> UpdateAsync(EquipmentEntity equipment, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            UpdateCount++;
            return Complete(equipment, ct);
        }

        public Task<EquipmentEntity?> GetByNameAsync(string name, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyCollection<EquipmentEntity>> ListWithAliasesAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<int> CountAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> ExistsAsync(EquipmentId id, CancellationToken ct) => throw new NotSupportedException();

        private Task<T> Complete<T>(T value, CancellationToken ct)
        {
            Tokens.Add(ct);
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(value);
        }
    }
}
