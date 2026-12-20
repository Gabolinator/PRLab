using FluentAssertions;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;

namespace PRLab.Tests.DomainTests;

public sealed class EquipmentTests
{
    [Fact]
    public void UpdateVisibility_WhenScopeChanges_ShouldPreserveOwnershipAndOtherData()
    {
        var owner = User.New("Equipment owner");
        var equipment = Equipment.NewUserCreated("Barbell", "Description", owner);
        equipment.AddAlias("BB");
        var originalAudit = equipment.Audit;
        var ownership = equipment.Ownership;
        var description = equipment.Description;

        equipment.UpdateVisibility(VisibilityInfo.Public(), owner).Should().BeTrue();
        equipment.Visibility.Scope.Should().Be(VisibilityScope.Public);
        equipment.Ownership.Should().Be(ownership);
        equipment.Description.Should().Be(description);
        equipment.Name.Should().Be("Barbell");
        equipment.Aliases.Select(alias => alias.Alias.Value).Should().Equal("BB");
        equipment.Audit.CreatedAt.Should().Be(originalAudit.CreatedAt);
        equipment.Audit.CreatedBy.Should().Be(owner.Id);
        equipment.Audit.UpdatedBy.Should().Be(owner.Id);
        equipment.Audit.UpdatedAt.Should().NotBeNull();
        var updatedAudit = equipment.Audit;

        equipment.UpdateVisibility(VisibilityInfo.Public(), owner).Should().BeFalse();
        equipment.Audit.Should().Be(updatedAudit);
    }

    [Fact]
    public void UpdateVisibility_WhenBuiltInScopeIsInvalid_ShouldLeaveAggregateUnchanged()
    {
        var equipment = Equipment.NewBuiltIn("Barbell", "Description");
        var audit = equipment.Audit;
        var ownership = equipment.Ownership;
        var change = () => equipment.UpdateVisibility(VisibilityInfo.Private(), User.Admin());

        change.Should().Throw<ArgumentException>().WithParameterName("scope");
        equipment.Visibility.Scope.Should().Be(VisibilityScope.Public);
        equipment.Audit.Should().Be(audit);
        equipment.Ownership.Should().Be(ownership);
    }

    [Fact]
    public void NewBuiltIn_ShouldCreateEquipment_WithNormalizedName()
    {
        var descriptionText = "Used for pulling exercises.";
        var description = Description.New(descriptionText);
        var name = "  Pull-up bar  ";

        var equipment = Equipment.NewBuiltIn(
            name,
            description
        );

        equipment.Name.Should().Be(FormatingUtilities.NormalizeName(name));
        equipment.NameKey.Should().Be(FormatingUtilities.NormalizeNameKey(name));
        equipment.Description.Should().Be(description);
        equipment.Audit.Should().NotBeNull();
        equipment.Audit.IsDeleted.Should().BeFalse();
        equipment.Ownership.Should().NotBeNull();
        equipment.Ownership.Origin.Should().Be(DataOrigin.BuiltIn);
        equipment.Ownership.OwnerUserId.Should().BeNull();
    }

    [Fact]
    public void NewBuiltIn_ShouldThrow_WhenNameIsEmpty()
    {
        var description = Description.New("Test description.");

        var act = () => Equipment.NewBuiltIn(
            "   ",
            description
        );

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void NewUserCreated_ShouldCreateEquipment_WithOwner()
    {
        var owner = User.New("Test User");
        var description = Description.New("User-created equipment.");
        var name = "  Custom handle  ";

        var equipment = Equipment.NewUserCreated(
            name,
            description,
            owner
        );

        equipment.Name.Should().Be(FormatingUtilities.NormalizeName(name));
        equipment.NameKey.Should().Be(FormatingUtilities.NormalizeNameKey(name));
        equipment.Description.Should().Be(description);
        equipment.Audit.Should().NotBeNull();
        equipment.Audit.CreatedBy.Should().Be(owner.Id);
        equipment.Ownership.Should().NotBeNull();
        equipment.Ownership.Origin.Should().Be(DataOrigin.UserCreated);
        equipment.Ownership.OwnerUserId.Should().Be(owner.Id);
    }

    [Fact]
    public void Rename_ShouldChangeName_AndUpdateAudit()
    {
        var description = Description.New("Old description.");

        var equipment = Equipment.NewBuiltIn(
            "Barbell",
            description
        );

        var previousUpdatedAt = equipment.Audit.UpdatedAt;
        var name = "  Olympic barbell  ";

        equipment.Rename(name);

        equipment.Name.Should().Be(FormatingUtilities.NormalizeName(name));
        equipment.NameKey.Should().Be(FormatingUtilities.NormalizeNameKey(name));
        equipment.Audit.UpdatedAt.Should().NotBe(previousUpdatedAt);
    }

    [Fact]
    public void Rename_ShouldNotUpdateAudit_WhenNameIsSameAfterNormalization()
    {
        var description = Description.New("Old description.");

        var equipment = Equipment.NewBuiltIn(
            "Barbell",
            description
        );

        var previousUpdatedAt = equipment.Audit.UpdatedAt;

        equipment.Rename("  Barbell  ");

        equipment.Name.Should().Be(FormatingUtilities.NormalizeName("Barbell"));
        equipment.NameKey.Should().Be(FormatingUtilities.NormalizeNameKey("Barbell"));
        equipment.Audit.UpdatedAt.Should().Be(previousUpdatedAt);
    }

    [Fact]
    public void Rename_WhenOnlyCasingChanges_ShouldUpdateNameAndAudit_PreservingNameKey()
    {
        var equipment = Equipment.NewBuiltIn("Barbell", Description.None());
        var originalNameKey = equipment.NameKey;
        var originalAudit = equipment.Audit;

        equipment.Rename("  barbell  ");

        equipment.Name.Should().Be("barbell");
        equipment.NameKey.Should().Be(originalNameKey);
        equipment.Audit.UpdatedAt.Should().NotBe(originalAudit.UpdatedAt);
        equipment.Audit.CreatedAt.Should().Be(originalAudit.CreatedAt);
    }

    [Fact]
    public void ChangeDescription_ShouldReplaceDescriptionContent()
    {
        var description = Description.New("Old content.");

        var equipment = Equipment.NewBuiltIn(
            "Dumbbell",
            description
        );

        equipment.ChangeDescription("New content.", null);

        equipment.Description.GetContent().Should().Be("New content.");
    }

    [Fact]
    public void Update_WhenAliasesAreReplaced_ShouldPreserveMatchingLinksAndAuditActualChanges()
    {
        var owner = User.New("Owner");
        var equipment = Equipment.NewUserCreated("Kettlebell", "A cast iron weight", owner);
        equipment.UpdateAliases([" KB ", "Old alias"]).Should().BeTrue();
        var existing = equipment.Aliases.Single(alias => alias.Alias.Value == "KB");
        var creationAudit = equipment.Audit;

        equipment.Update(new EquipmentUpdate()).Should().BeFalse();
        equipment.Update(new EquipmentUpdate { Aliases = ["old-alias", "kb"] }).Should().BeFalse();
        equipment.Audit.Should().Be(creationAudit);

        equipment.Update(new EquipmentUpdate { Aliases = ["KB", " Cast iron weight "], UpdatedBy = owner }).Should().BeTrue();
        equipment.Aliases.Select(alias => alias.Alias.Value).Should().BeEquivalentTo(["KB", "Cast iron weight"]);
        equipment.Aliases.Single(alias => alias.Alias.Value == "KB").Should().BeSameAs(existing);
        equipment.Audit.UpdatedBy.Should().Be(owner.Id);
        equipment.Audit.UpdatedAt.Should().NotBeNull();
        var updatedAudit = equipment.Audit;
        equipment.Update(new EquipmentUpdate
        {
            Name = equipment.Name,
            DescriptionUpdate = DescriptionUpdate.New("A cast iron weight"),
            Aliases = ["Cast iron weight", "KB"]
        }).Should().BeFalse();
        equipment.Audit.Should().Be(updatedAudit);

        equipment.Update(new EquipmentUpdate { Aliases = [], UpdatedBy = owner }).Should().BeTrue();
        equipment.Aliases.Should().BeEmpty();
        equipment.Update(new EquipmentUpdate { Aliases = [] }).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" --- ")]
    [InlineData("k-b")]
    [InlineData(null)]
    public void Update_WhenAliasCollectionInvalid_ShouldLeaveEntireAggregateUnchanged(string? invalidAlias)
    {
        var equipment = Equipment.NewBuiltIn("Kettlebell", "Original description");
        equipment.AddAlias("Old alias");
        var audit = equipment.Audit;
        var action = () => equipment.Update(new EquipmentUpdate
        {
            Name = "Changed name",
            DescriptionUpdate = DescriptionUpdate.New("Changed description"),
            Aliases = ["KB", invalidAlias!]
        });

        action.Should().Throw<ArgumentException>().WithParameterName("aliases");
        equipment.Name.Should().Be("Kettlebell");
        equipment.Description.GetContent().Should().Be("Original description");
        equipment.Aliases.Select(alias => alias.Alias.Value).Should().Equal("Old alias");
        equipment.Audit.Should().Be(audit);
    }

    [Fact]
    public void UpdateAliases_WhenAliasExceedsMaximumLength_ShouldLeaveExistingAliasesUnchanged()
    {
        var equipment = Equipment.NewBuiltIn("Kettlebell", Description.None());
        equipment.AddAlias("KB");
        var action = () => equipment.UpdateAliases(["New", new string('x', Alias.MaxValueLength + 1)]);
        action.Should().Throw<ArgumentException>().WithParameterName("aliases");
        equipment.Aliases.Select(alias => alias.Alias.Value).Should().Equal("KB");
    }
}
