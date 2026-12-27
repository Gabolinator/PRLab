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
            configured.Identifier.Should().Be("example");
            uploaded.Identifier.Should().Be("Example");
        }
        finally { directory.Delete(true); }
    }

    [Theory]
    [InlineData("""{"Name":"Invalid","SourceProfiles":[{"Type":"Excel","Columns":[{"CellIndex":-1,"Property":"Exercise"}]}]}""")]
    [InlineData("""{"Name":"Invalid","SourceProfiles":[{"Type":"Csv","Columns":[]}]}""")]
    [InlineData("""{"Name":"Invalid","SourceProfiles":[{"Type":"Excel","Columns":[{"CellIndex":1,"Property":"Exercise"}]}],"Execution":{"PositionMappings":{"Squat":{"hold":"One","HOLD":"Two"}}}}""")]
    public void StructurallyInvalidProfilesAreRejected(string json) =>
        Assert.Throws<PRLab.Application.WorkoutImport.Exceptions.WorkoutImportInterpretationException>(() =>
            JsonWorkoutImportProfileProvider.Parse(Encoding.UTF8.GetBytes(json)));
}

