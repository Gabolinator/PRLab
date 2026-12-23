using FluentAssertions;
using PRLab.Domain;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription;
using PRLab.Domain.Model.Value.Prescription.Load;

namespace PRLab.Tests.DomainTests.Exercices;

public sealed class LoadTargetTests
{
    [Fact]
    public void None_ShouldCreateEmptyLoadTarget()
    {
        var loadTarget = LoadTarget.None();

        loadTarget.Value.Should().BeNull();
        loadTarget.Type.Should().Be(LoadTargetType.None);
        loadTarget.Unit.Should().BeNull();
    }

    [Fact]
    public void BodyWeight_ShouldCreateBodyWeightLoadTarget()
    {
        var loadTarget = LoadTarget.BodyWeight();

        loadTarget.Value.Should().BeNull();
        loadTarget.Type.Should().Be(LoadTargetType.BodyWeight);
        loadTarget.Unit.Should().BeNull();
    }

    [Fact]
    public void ExternalLoad_ShouldCreateExternalLoadTarget()
    {
        var value = 100m;
        var unit = LoadUnit.Kilogram;

        var loadTarget = LoadTarget.ExternalLoad(
            value,
            unit
        );

        loadTarget.Value.Should().Be(value);
        loadTarget.Type.Should().Be(LoadTargetType.ExternalLoad);
        loadTarget.Unit.Should().Be(unit);
    }

    [Fact]
    public void AddedBodyWeightLoad_ShouldCreateAddedBodyWeightLoadTarget()
    {
        var value = 20m;
        var unit = LoadUnit.Kilogram;

        var loadTarget = LoadTarget.AddedBodyWeightLoad(
            value,
            unit
        );

        loadTarget.Value.Should().Be(value);
        loadTarget.Type.Should().Be(LoadTargetType.AddedBodyWeightLoad);
        loadTarget.Unit.Should().Be(unit);
    }

    [Fact]
    public void AssistedBodyWeight_ShouldCreateAssistedBodyWeightLoadTarget()
    {
        var value = 15m;
        var unit = LoadUnit.Kilogram;

        var loadTarget = LoadTarget.AssistedBodyWeight(
            value,
            unit
        );

        loadTarget.Value.Should().Be(value);
        loadTarget.Type.Should().Be(LoadTargetType.AssistedBodyWeight);
        loadTarget.Unit.Should().Be(unit);
    }

    [Fact]
    public void ExternalLoad_ShouldPreserveAnExplicitZero()
    {
        var target = LoadTarget.ExternalLoad(0, LoadUnit.Kilogram);
        target.Type.Should().Be(LoadTargetType.ExternalLoad);
        target.Value.Should().Be(0);
        target.Unit.Should().Be(LoadUnit.Kilogram);
    }

    [Theory]
    [InlineData(-1)]
    public void ExternalLoad_ShouldThrow_WhenValueIsNegative(decimal value)
    {
        var unit = LoadUnit.Kilogram;

        var act = () => LoadTarget.ExternalLoad(
            value,
            unit
        );

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AddedBodyWeightLoad_ShouldThrow_WhenValueIsNotGreaterThanZero(decimal value)
    {
        var unit = LoadUnit.Kilogram;

        var act = () => LoadTarget.AddedBodyWeightLoad(
            value,
            unit
        );

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AssistedBodyWeight_ShouldThrow_WhenValueIsNotGreaterThanZero(decimal value)
    {
        var unit = LoadUnit.Kilogram;

        var act = () => LoadTarget.AssistedBodyWeight(
            value,
            unit
        );

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(LoadTargetType.ResistanceBand, 2, LoadUnit.Level)]
    [InlineData(LoadTargetType.ResistanceBand, 5.5, LoadUnit.Kilogram)]
    [InlineData(LoadTargetType.ResistanceBand, 10, LoadUnit.Pound)]
    [InlineData(LoadTargetType.MachineSetting, 0, LoadUnit.Level)]
    [InlineData(LoadTargetType.MachineSetting, 7, LoadUnit.Level)]
    [InlineData(LoadTargetType.RateOfPerceivedExertion, 0, null)]
    [InlineData(LoadTargetType.RateOfPerceivedExertion, 7.5, null)]
    [InlineData(LoadTargetType.RateOfPerceivedExertion, 10, null)]
    [InlineData(LoadTargetType.RepsInReserve, 0, null)]
    [InlineData(LoadTargetType.RepsInReserve, 3, null)]
    public void New_WhenAdditionalPrescriptionIsValid_ShouldPreserveValueAndUnit(LoadTargetType type, decimal value, LoadUnit? unit)
    {
        var target = LoadTarget.New(value, type, unit);

        target.Type.Should().Be(type);
        target.Value.Should().Be(value);
        target.Unit.Should().Be(unit);
        target.ReferenceRepMax.Should().BeNull();
        target.LoadReference.Should().BeNull();
    }

    [Theory]
    [InlineData(LoadTargetType.ResistanceBand, 0, LoadUnit.Level)]
    [InlineData(LoadTargetType.ResistanceBand, -1, LoadUnit.Kilogram)]
    [InlineData(LoadTargetType.ResistanceBand, 2, LoadUnit.Percent)]
    [InlineData(LoadTargetType.ResistanceBand, 2, null)]
    [InlineData(LoadTargetType.MachineSetting, -1, LoadUnit.Level)]
    [InlineData(LoadTargetType.MachineSetting, 1.5, LoadUnit.Level)]
    [InlineData(LoadTargetType.MachineSetting, 1, LoadUnit.Kilogram)]
    [InlineData(LoadTargetType.RateOfPerceivedExertion, -1, null)]
    [InlineData(LoadTargetType.RateOfPerceivedExertion, 10.1, null)]
    [InlineData(LoadTargetType.RateOfPerceivedExertion, 7, LoadUnit.Level)]
    [InlineData(LoadTargetType.RepsInReserve, -1, null)]
    [InlineData(LoadTargetType.RepsInReserve, 1.5, null)]
    [InlineData(LoadTargetType.RepsInReserve, 1, LoadUnit.Percent)]
    public void New_WhenAdditionalPrescriptionIsInvalid_ShouldRejectIt(LoadTargetType type, decimal value, LoadUnit? unit)
    {
        var act = () => LoadTarget.New(value, type, unit);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(LoadTargetType.ResistanceBand, LoadUnit.Level)]
    [InlineData(LoadTargetType.MachineSetting, LoadUnit.Level)]
    [InlineData(LoadTargetType.RateOfPerceivedExertion, null)]
    [InlineData(LoadTargetType.RepsInReserve, null)]
    public void New_WhenAdditionalPrescriptionHasMissingValueOrReference_ShouldRejectIt(LoadTargetType type, LoadUnit? unit)
    {
        var missing = () => LoadTarget.New(null, type, unit);
        var reference = () => LoadTarget.New(5, type, unit, LoadReference.Named("Squat"));

        missing.Should().Throw<ArgumentException>();
        reference.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void PercentageOfOneRepMax_ShouldUseOneRepReferenceAndPreserveOptionalLoadReference()
    {
        var reference = LoadReference.Named("Back squat");
        var target = LoadTarget.PercentageOfOneRepMax(75, reference);

        target.Type.Should().Be(LoadTargetType.PercentageOfOneRepMax);
        target.Value.Should().Be(75);
        target.Unit.Should().Be(LoadUnit.Percent);
        target.ReferenceRepMax.Should().Be(1);
        target.LoadReference.Should().Be(reference);

        var explicitReference = LoadTarget.New(75, LoadTargetType.PercentageOfOneRepMax, LoadUnit.Percent, reference, 1);
        explicitReference.Should().Be(target);
    }

    [Theory]
    [InlineData(0, LoadUnit.Percent, 1)]
    [InlineData(101, LoadUnit.Percent, 1)]
    [InlineData(75, LoadUnit.Kilogram, 1)]
    [InlineData(75, LoadUnit.Percent, 2)]
    public void PercentageOfOneRepMax_WhenValueUnitOrReferenceIsInvalid_ShouldRejectIt(decimal value, LoadUnit unit, int referenceRepMax)
    {
        var act = () => LoadTarget.New(value, LoadTargetType.PercentageOfOneRepMax, unit, referenceRepMax: referenceRepMax);

        act.Should().Throw<ArgumentException>();
    }
}