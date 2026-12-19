using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Equipment;

namespace PRLab.Management.Web.Tests.Models.Forms;

public sealed class EquipmentFormModelTests
{
    [Fact]
    public void Create_WhenEmpty_ShouldUseDefaultsAndOmitOptionalDescription()
    {
        var model = EquipmentFormModel.Create();
        model.Mode.Should().Be(EntityFormMode.Create);
        model.Name.Should().BeEmpty();
        model.Visibility.Should().Be(VisibilityScope.Private);
        model.Aliases.Should().BeEmpty();
        EquipmentFormMapper.ToCreateDto(model).Descriptor.Should().BeNull();
        model.Name = " Barbell ";
        model.Description = "   ";
        EquipmentFormMapper.ToCreateDto(model).Name.Should().Be("Barbell");
        EquipmentFormMapper.ToCreateDto(model).Descriptor.Should().BeNull();
        model.Description = " Steel bar ";
        model.Visibility = VisibilityScope.Public;
        var dto = EquipmentFormMapper.ToCreateDto(model);
        dto.Descriptor!.Content.Should().Be("Steel bar");
        dto.Descriptor!.Language.Should().BeNull();
        dto.VisibilityScope.Should().Be(VisibilityScope.Public);
        model.Visibility = null;
        EquipmentFormMapper.ToCreateDto(model).VisibilityScope.Should().BeNull();
    }

    [Fact]
    public void Copy_WhenEditing_ShouldKeepSourceAndSnapshotIndependent()
    {
        var source = new EquipmentGetDTO
        {
            Name = "Barbell",
            Descriptor = new DescriptionGetDTO { Content = "Steel bar", ResolvedLanguage = Language.FR },
            Visibility = VisibilityScope.Public,
            Aliases = ["Olympic bar"]
        };
        var original = EquipmentFormMapper.FromEquipment(source);
        original.Mode.Should().Be(EntityFormMode.Edit);
        var working = original.Copy();
        working.Name = " Updated ";
        working.Description = " Updated description ";
        working.Aliases.Clear();
        working.Aliases.Add("Alias");

        original.Name.Should().Be("Barbell");
        original.Aliases.Should().Equal("Olympic bar");
        source.Aliases.Should().Equal("Olympic bar");
        source.Descriptor.Content.Should().Be("Steel bar");
        var update = EquipmentFormMapper.ToUpdateDto(working);
        update.Name.Should().Be("Updated");
        update.Description!.Content.Should().Be("Updated description");
        update.Description.Language.Should().BeNull();
        var reset = original.Copy();
        reset.Description.Should().Be("Steel bar");
        reset.Aliases.Should().Equal("Olympic bar");
        reset.Visibility.Should().Be(VisibilityScope.Public);
    }

    [Fact]
    public void Validate_WhenDescriptionCleared_ShouldRespectCreateAndUpdateContracts()
    {
        var create = EquipmentFormModel.Create();
        create.Name = "Barbell";
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(create, new ValidationContext(create), errors, true).Should().BeTrue();
        var edit = EquipmentFormMapper.FromEquipment(new EquipmentGetDTO { Name = "Barbell", Descriptor = new() { Content = "Steel bar" } });
        edit.Description = null;
        Validator.TryValidateObject(edit, new ValidationContext(edit), errors, true).Should().BeFalse();
        errors.Should().Contain(error => error.MemberNames.Contains(nameof(EquipmentFormModel.Description)));
        EquipmentFormMapper.ToUpdateDto(edit).Description.Should().BeNull();
    }

    [Fact]
    public void Map_WhenOptionalResponseValuesAreMissing_ShouldCreateIndependentEmptyWorkingValues()
    {
        var dto = new EquipmentGetDTO { Name = "Barbell", Visibility = VisibilityScope.Shared };
        var model = EquipmentFormMapper.FromEquipment(dto);
        model.Description.Should().BeNull();
        model.Aliases.Should().BeEmpty();
        model.Visibility.Should().Be(VisibilityScope.Shared);
    }

    [Fact]
    public void Map_WhenAliasesEdited_ShouldCopyCollectionsAndSendEmptyArrayForClear()
    {
        var model = EquipmentFormModel.Create();
        model.Name = "Kettlebell";
        model.AddAlias(" KB ").Should().BeNull();
        model.AddAlias("Kettle bell").Should().BeNull();
        model.AddAlias(" k-b ").Should().Contain("already exists");
        model.AddAlias("---").Should().NotBeNull();
        var create = EquipmentFormMapper.ToCreateDto(model);
        create.Aliases.Should().Equal("KB", "Kettle bell");
        var update = EquipmentFormMapper.ToUpdateDto(model);
        update.Aliases.Should().Equal("KB", "Kettle bell");
        model.Aliases.Clear();
        create.Aliases.Should().HaveCount(2);
        update.Aliases.Should().HaveCount(2);
        EquipmentFormMapper.ToUpdateDto(model).Aliases.Should().BeEmpty();
        EquipmentFormMapper.ToCreateDto(model).Aliases.Should().BeEmpty();
    }
}
