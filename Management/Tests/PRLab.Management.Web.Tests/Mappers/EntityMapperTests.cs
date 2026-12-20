using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms.MovementCategory;
using PRLab.Management.Web.Models.Forms.Muscle;

namespace PRLab.Management.Web.Tests.Mappers;

public sealed class EntityMapperTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData(" \t ", null)]
    [InlineData("  Mixed  Case text  ", "Mixed  Case text")]
    public void FormMappings_ShouldPreserveResponseTextAndNormalizeRequestText(string? text, string? normalizedText)
    {
        const string name = "  Mixed  Case name  ";
        // Generated response properties are non-nullable, although the API can omit descriptions.
        var description = text is null ? null : new DescriptionGetDTO { Content = text, ResolvedLanguage = Language.FR };

        var equipment = EquipmentFormMapper.FromEquipment(new EquipmentGetDTO
        {
            Name = name,
            Descriptor = description!,
            Visibility = VisibilityScope.Private
        });
        var category = MovementCategoryMapper.FromCategory(new MovementCategoryGetDTO
        {
            Name = name,
            Description = description!,
            BaseCategory = BaseMovementCategory.Resistance,
            Visibility = VisibilityScope.Private
        });
        var muscle = MuscleMapper.FromMuscle(new MuscleGetDTO
        {
            Name = name,
            LatinName = text,
            Description = description!,
            BodySection = BodySection.UpperBody
        });

        equipment.Name.Should().Be(name);
        category.Name.Should().Be(name);
        muscle.Name.Should().Be(name);
        equipment.Description.Should().Be(text);
        category.Description.Should().Be(text);
        muscle.Description.Should().Be(text);
        muscle.LatinName.Should().Be(text);
        equipment.RequiresDescription.Should().Be(normalizedText is not null);
        category.RequiresDescription.Should().Be(normalizedText is not null);
        muscle.RequiresDescription.Should().Be(normalizedText is not null);

        var equipmentCreate = EquipmentFormMapper.ToCreateDto(equipment);
        var equipmentUpdate = EquipmentFormMapper.ToUpdateDto(equipment);
        var categoryCreate = MovementCategoryMapper.ToCreateDto(category);
        var categoryUpdate = MovementCategoryMapper.ToUpdateDto(category);
        var muscleCreate = MuscleMapper.ToCreateDto(muscle);
        var muscleUpdate = MuscleMapper.ToUpdateDto(muscle);

        new[] { equipmentCreate.Name, equipmentUpdate.Name, categoryCreate.Name, categoryUpdate.Name, muscleCreate.Name, muscleUpdate.Name }
            .Should().OnlyContain(value => value == "Mixed  Case name");
        muscleCreate.LatinName.Should().Be(normalizedText);
        muscleUpdate.LatinName.Should().Be(normalizedText);
        categoryCreate.BaseCategory.Should().Be(BaseMovementCategory.Resistance);
        categoryCreate.Visibility.Should().Be(VisibilityScope.Private);
        categoryUpdate.BaseMovementCategory.Should().Be(BaseMovementCategory.Resistance);
        muscleCreate.BodySection.Should().Be(BodySection.UpperBody);
        muscleUpdate.BodySection.Should().Be(BodySection.UpperBody);

        foreach (var dto in new[] { equipmentCreate.Descriptor, categoryCreate.Description, muscleCreate.Descriptor })
        {
            if (normalizedText is null)
            {
                dto.Should().BeNull();
            }
            else
            {
                dto!.Content.Should().Be(normalizedText);
                dto.Language.Should().BeNull();
            }
        }

        foreach (var dto in new[] { equipmentUpdate.Description, categoryUpdate.Description, muscleUpdate.Description })
        {
            if (normalizedText is null)
            {
                dto.Should().BeNull();
            }
            else
            {
                dto!.Content.Should().Be(normalizedText);
                dto.Language.Should().BeNull();
            }
        }
    }

    [Fact]
    public void CategoryCreate_WhenRequiredValuesAreMissing_ShouldRetainValidationAndGuardMessages()
    {
        var model = new MovementCategoryFormModel { Name = "Category" };
        var errors = new List<ValidationResult>();

        Validator.TryValidateObject(model, new ValidationContext(model), errors, true).Should().BeFalse();
        errors.Should().Contain(error => error.MemberNames.Contains(nameof(MovementCategoryFormModel.BaseCategory)));
        var create = () => MovementCategoryMapper.ToCreateDto(model);
        create.Should().ThrowExactly<InvalidOperationException>().WithMessage("Base category is required.");
        MovementCategoryMapper.ToUpdateDto(model).BaseMovementCategory.Should().BeNull();

        model.BaseCategory = BaseMovementCategory.Resistance;
        model.Visibility = null;
        errors.Clear();
        Validator.TryValidateObject(model, new ValidationContext(model), errors, true).Should().BeFalse();
        errors.Should().Contain(error => error.MemberNames.Contains(nameof(MovementCategoryFormModel.Visibility)));
        create.Should().ThrowExactly<InvalidOperationException>().WithMessage("Visibility is required.");
    }

    [Fact]
    public void MuscleCreate_WhenBodySectionIsMissing_ShouldRetainValidationAndGuardMessage()
    {
        var model = new MuscleFormModel { Name = "Muscle" };
        var errors = new List<ValidationResult>();

        Validator.TryValidateObject(model, new ValidationContext(model), errors, true).Should().BeFalse();
        errors.Should().Contain(error => error.MemberNames.Contains(nameof(MuscleFormModel.BodySection)));
        var create = () => MuscleMapper.ToCreateDto(model);
        create.Should().ThrowExactly<InvalidOperationException>().WithMessage("Body section is required.");
        MuscleMapper.ToUpdateDto(model).BodySection.Should().BeNull();
    }
}
