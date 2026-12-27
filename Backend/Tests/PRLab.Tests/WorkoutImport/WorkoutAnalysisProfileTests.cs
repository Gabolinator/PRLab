using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using System.Security.Cryptography;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Options;
using PRLab.Application.WorkoutImport.Config;
using PRLab.Common.Logging;
using PRLab.Infrastructure.WorkoutImport.Profile;

namespace PRLab.Tests.WorkoutImport;

public sealed class WorkoutAnalysisProfileTests
{
    [Fact]
    public void LoadsCircuitConventionsFromUploadedProfile()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "WorkoutImport", "Profiles", "crossfit-coach.json");
        var loaded = JsonWorkoutImportProfileProvider.Parse(File.ReadAllBytes(path));
        loaded.Profile.Parsing.RoundPrescriptions["rfq"].Should().Be(PRLab.Domain.Model.Value.Enum.Prescription.Work.WorkIntent.ForQuality);
        loaded.Profile.Mappings.StandaloneBlockHeadings["metcon squat"].BlockType.Should().Be(PRLab.Domain.Model.Value.Enum.Workout.WorkoutBlockType.Metcon);
        loaded.Profile.Parsing.CircuitSeparators.Should().Contain("+");
        loaded.Profile.Parsing.MeasurementAliases["rpm"].Type.Should().Be(MeasurementType.CyclingCadence);
        loaded.Profile.Parsing.TrailingCircuitRestScope.Should().Be(PRLab.Application.WorkoutImport.Value.Enum.WorkoutCircuitRestScope.BetweenBlockRepeats);
    }

    [Fact]
    public async Task SharedLoaderFingerprintsOriginalBytesForServerAndUploadedProfiles()
    {
        var bytes = Encoding.UTF8.GetBytes("""
            {"Name":"Example","SourceProfiles":[{"Type":"Excel","Columns":[{"CellIndex":1,"Property":"Exercise"}]}]}
            """);
        var directory = Directory.CreateTempSubdirectory("prlab-profile-");
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(directory.FullName, "example.json"), bytes);
            var provider = new JsonWorkoutImportProfileProvider(Options.Create(new WorkoutImportOptions
            { ProfileDirectory = directory.FullName }), new PRLabLogger());
            var configured = await provider.LoadAsync("example", default);
            var uploaded = JsonWorkoutImportProfileProvider.Parse(bytes);
            configured.Fingerprint.Should().Be(uploaded.Fingerprint).And.Be(Convert.ToHexString(SHA256.HashData(bytes)));
            configured.Profile.Name.Should().Be(uploaded.Profile.Name);
        uploaded.Profile.Parsing.RoundPrescriptions.Should().BeEmpty();
        uploaded.Profile.Mappings.StandaloneBlockHeadings.Should().BeEmpty();
        uploaded.Profile.Parsing.MeasurementAliases.Should().BeEmpty();
        uploaded.Profile.Parsing.TrailingCircuitRestScope.Should().BeNull();
            configured.Identifier.Should().Be("example");
            uploaded.Identifier.Should().Be("Example");
        }
        finally { directory.Delete(true); }
    }

    [Theory]
    [InlineData("""{"Name":"Invalid","SourceProfiles":[{"Type":"Excel","Columns":[{"CellIndex":-1,"Property":"Exercise"}]}]}""")]
    [InlineData("""{"Name":"Invalid","SourceProfiles":[{"Type":"Csv","Columns":[]}]}""")]
    [InlineData("""{"Name":"Invalid","SourceProfiles":[{"Type":"Excel","Columns":[{"CellIndex":1,"Property":"Exercise"}]}],"Execution":{"PositionMappings":{"Squat":{"hold":"One","HOLD":"Two"}}}}""")]
    [InlineData("""{"Name":"Invalid","SourceProfiles":[{"Type":"Excel","Columns":[{"CellIndex":1,"Property":"Exercise"}]}],"Parsing":{"RoundPrescriptions":{"rfq":"ForQuality","RFQ":"Normal"}}}""")]
    [InlineData("""{"Name":"Invalid","SourceProfiles":[{"Type":"Excel","Columns":[{"CellIndex":1,"Property":"Exercise"}]}],"Mappings":{"StandaloneBlockHeadings":{"metcon":{"BlockType":999}}}}""")]
    [InlineData("""{"Name":"Invalid","SourceProfiles":[{"Type":"Excel","Columns":[{"CellIndex":1,"Property":"Exercise"}]}],"Parsing":{"TrailingCircuitRestScope":999}}""")]
    [InlineData("""{"Name":"Invalid","SourceProfiles":[{"Type":"Excel","Columns":[{"CellIndex":1,"Property":"Exercise"}]}],"Parsing":{"MeasurementAliases":{"rpm":{"Type":999}}}}""")]
    public void StructurallyInvalidProfilesAreRejected(string json) =>
        Assert.Throws<PRLab.Application.WorkoutImport.Exceptions.WorkoutImportInterpretationException>(() =>
            JsonWorkoutImportProfileProvider.Parse(Encoding.UTF8.GetBytes(json)));
}

