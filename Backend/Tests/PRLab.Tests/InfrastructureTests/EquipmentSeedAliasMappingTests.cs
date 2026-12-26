using PRLab.ImportExport.FromJson;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.UserService;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Infrastructure.DB.Context;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Factory;

namespace PRLab.Tests.InfrastructureTests;

public sealed class EquipmentSeedAliasMappingTests
{
    [Fact]
    public void ShippedAliasesMapToTheirOwningEquipmentAndExportAsNestedValues()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "SeedData");
        var json = File.ReadAllText(Path.Combine(directory, "equipment.seed.json"));
        var serializerOptions = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var seedEntries = PRLab.ImportExport.FromJson.Factory.JsonEquipmentImportFactory.Deserialize(json).ToArray();
        var factory = new JsonEquipmentImportFactory(new TestUserProvider(), new DirectorySeedJsonSource(new TestSeedConfig(directory)));
        (string Name, string[] Aliases)[] expectedEntries =
        [
            ("Assault Bike", ["Air Bike", "AssaultBike"]),
            ("Barbell", ["BB", "Bar"]),
            ("C2 Bike", ["BikeErg", "Bike Erg", "Concept2 BikeErg", "Concept2 Bike Erg"]),
            ("Dumbbell", ["DB", "Dumb Bell"]),
            ("Flat Bench", ["Flat Weight Bench"]),
            ("Floor Line", []),
            ("Glute Ham Developer", ["GHD", "Glute-Ham Developer"]),
            ("Gymnastic Rings", ["Gym Rings", "Rings"]),
            ("Jump Rope", ["Skipping Rope", "Speed Rope"]),
            ("Kettlebell", ["KB", "Kettle Bell"]),
            ("Parallel Bars", ["P-Bars", "Parallel Bar"]),
            ("Plyometric Box", ["Plyo Box", "Box"]),
            ("Pull-up Bar", ["Pull Up Bar", "Chin-up Bar", "Chin Up Bar"]),
            ("Resistance Band", ["Band", "Exercise Band"]),
            ("Row Erg", ["RowErg", "Rower", "C2 Rower", "Concept2 Rower"]),
            ("Sandbag", ["Sand Bag"]),
            ("Ski Erg", ["SkiErg", "C2 SkiErg", "Concept2 SkiErg"]),
            ("Squat Rack", ["Squat Stand"]),
            ("Wall", []),
            ("Wall Ball", ["Wallball"]),
            ("Medicine Ball", ["Med Ball", "Medball", "Medicineball"]),
            ("Stick", ["Dowel", "PVC Pipe"]),
            ("Weightlifting Belt", ["Lifting Belt"]),
            ("Weightlifting Shoes", ["Oly Shoes", "Lifting Shoes"])
        ];

        Assert.Equal(expectedEntries.Length, seedEntries.Length);
        foreach (var expectedEntry in expectedEntries)
        {
            var seedDto = Assert.Single(seedEntries, entry => entry.Name == expectedEntry.Name);
            var expectedAliases =
                expectedEntry.Aliases
                    .DistinctBy(Alias.GetValueKey)
                    .OrderBy(Alias.GetValueKey, StringComparer.Ordinal)
                    .ToArray();
            var seedAliasesInKeyOrder = seedDto.Aliases.OrderBy(Alias.GetValueKey, StringComparer.Ordinal);
            Assert.Equal(expectedAliases, seedAliasesInKeyOrder);

            var seedItem = factory.CreateImportCandidate(SeedExecutionOptions.Default, seedDto);
            var equipment = seedItem.Entity;
            Assert.Equal(seedDto.Action, seedItem.Action);
            Assert.Equal(seedDto.Id, equipment.Id.Value);
            EquipmentConfigurationType[] expectedConfigurationTypes = expectedEntry.Name switch
            {
                "Plyometric Box" => [EquipmentConfigurationType.Height],
                "Jump Rope" => [EquipmentConfigurationType.Length],
                "Resistance Band" => [EquipmentConfigurationType.Resistance],
                _ => []
            };
            Assert.Equal(expectedConfigurationTypes, equipment.SupportedConfigurationTypes);
            Assert.Equal(seedDto.Aliases, equipment.Aliases.Select(relation => relation.Alias.Value));
            Assert.All(equipment.Aliases, relation => Assert.Equal(equipment.Id, relation.EquipmentId));

            var exported = EquipmentImportJsonDto.FromEquipment(equipment);
            var exportedJson = JsonSerializer.SerializeToElement(exported, serializerOptions);
            var exportedConfigurationTypes =
                exportedJson.GetProperty(nameof(EquipmentImportJsonDto.SupportedConfigurationTypes))
                    .Deserialize<EquipmentConfigurationType[]>(serializerOptions);
            Assert.Equal(expectedConfigurationTypes, exportedConfigurationTypes);
            var exportedAliases = exportedJson.GetProperty(nameof(EquipmentImportJsonDto.Aliases));
            Assert.Equal(expectedAliases, exportedAliases.EnumerateArray().Select(alias => alias.GetString()));
        }
    }

    [Fact]
    public void ConfigurationMigrationPreservesHeightAndMatchesThePostgresModel()
    {
        var options = new DbContextOptionsBuilder<PRLabPgDBContext>().UseNpgsql().Options;
        using var db = new PRLabPgDBContext(options);

        var migrator = db.GetService<IMigrator>();
        var script = migrator.GenerateScript(
            "20261128102212_AddEquipmentHeightConfiguration",
            "20261128103117_AddEquipmentConfigurationTypes");
        var rollback = migrator.GenerateScript(
            "20261128103117_AddEquipmentConfigurationTypes",
            "20261128102212_AddEquipmentHeightConfiguration");

        Assert.False(db.Database.HasPendingModelChanges());
        var loadCapabilityScript = migrator.GenerateScript(
            "20261128103117_AddEquipmentConfigurationTypes",
            "20261128161629_AddMovementLoadTargetTypes");
        Assert.Contains("ADD \"AllowedLoadTargetTypes\" integer[] NOT NULL", loadCapabilityScript);
        Assert.Contains("'squat', ARRAY[2, 3, 4]", loadCapabilityScript);
        Assert.Contains("'benchpress', ARRAY[3]", loadCapabilityScript);
        Assert.Contains("'standingbentoverhamstringstretch', ARRAY[2, 3]", loadCapabilityScript);
        Assert.Contains("ADD \"SupportedConfigurationTypes\" integer[] NOT NULL", script);
        Assert.Contains("SET \"SupportedConfigurationTypes\" = ARRAY[1]", script);
        Assert.Contains("WHERE \"SupportsHeightConfiguration\"", script);
        Assert.Contains("DROP COLUMN \"SupportsHeightConfiguration\"", script);
        Assert.Contains("array_append(\"SupportedConfigurationTypes\", 2)", script);
        Assert.Contains("array_append(\"SupportedConfigurationTypes\", 4)", script);
        Assert.Contains("WHERE 1 = ANY(\"SupportedConfigurationTypes\")", rollback);
    }

    [Fact]
    public void EquipmentConfigurationTypesAreDistinctAndCanBeReplacedOrCleared()
    {
        var equipment = Equipment.NewBuiltIn(
            "Adjustable platform",
            Description.None(),
            supportedConfigurationTypes:
            [EquipmentConfigurationType.Height, EquipmentConfigurationType.Angle, EquipmentConfigurationType.Height]);
        var sameConfiguration = new EquipmentUpdate
        {
            SupportedConfigurationTypes = [EquipmentConfigurationType.Angle, EquipmentConfigurationType.Height]
        };
        var newConfiguration = new EquipmentUpdate { SupportedConfigurationTypes = [EquipmentConfigurationType.Length] };

        Assert.Equal([EquipmentConfigurationType.Height, EquipmentConfigurationType.Angle], equipment.SupportedConfigurationTypes);
        Assert.False(equipment.Update(sameConfiguration));
        Assert.True(equipment.Update(newConfiguration));
        Assert.Equal(EquipmentConfigurationType.Length, Assert.Single(equipment.SupportedConfigurationTypes));
        Assert.True(equipment.Update(new EquipmentUpdate { SupportedConfigurationTypes = [] }));
        Assert.Empty(equipment.SupportedConfigurationTypes);
    }

    [Fact]
    public void EquipmentSeedRejectsDuplicateAndUndefinedConfigurationTypes()
    {
        var factory = new JsonEquipmentImportFactory(new TestUserProvider(), new DirectorySeedJsonSource(new TestSeedConfig(string.Empty)));
        var duplicate = new EquipmentImportJsonDto
        {
            Name = "Adjustable platform",
            SupportedConfigurationTypes = [EquipmentConfigurationType.Height, EquipmentConfigurationType.Height]
        };
        var undefined = duplicate with { SupportedConfigurationTypes = [(EquipmentConfigurationType)99] };

        var duplicateError = Assert.Throws<InvalidOperationException>(() => factory.Validate(duplicate));
        var undefinedError = Assert.Throws<InvalidOperationException>(() => factory.Validate(undefined));

        Assert.Contains("duplicate configuration types", duplicateError.Message);
        Assert.Contains("unknown configuration type", undefinedError.Message);
    }

    [Fact]
    public void RejectsDuplicateNormalizedAliasesWithinOneEquipmentEntry()
    {
        var factory = new JsonEquipmentImportFactory(new TestUserProvider(), new DirectorySeedJsonSource(new TestSeedConfig(string.Empty)));
        var seedDto = new EquipmentImportJsonDto { Name = "Wall Ball", Aliases = ["Med Ball", " medball "] };

        var exception = Assert.Throws<InvalidOperationException>(() => factory.Validate(seedDto));

        Assert.Contains("duplicate alias", exception.Message);
    }

    [Fact]
    public void RejectsInvalidAliasValues()
    {
        var factory = new JsonEquipmentImportFactory(new TestUserProvider(), new DirectorySeedJsonSource(new TestSeedConfig(string.Empty)));
        string[] invalidAliases = [null!, string.Empty, " ", "--", new string('x', Alias.MaxValueLength + 1)];

        foreach (var invalidAlias in invalidAliases)
        {
            var seedDto = new EquipmentImportJsonDto { Name = "Dumbbell", Aliases = [invalidAlias] };
            var exception = Assert.Throws<InvalidOperationException>(() => factory.Validate(seedDto));

            Assert.Contains("invalid alias", exception.Message);
        }
    }

    [Fact]
    public void AllowsOmittedAliasesAndTheSameAliasOnDifferentEquipmentEntries()
    {
        var factory = new JsonEquipmentImportFactory(new TestUserProvider(), new DirectorySeedJsonSource(new TestSeedConfig(string.Empty)));
        var bench = JsonSerializer.Deserialize<EquipmentImportJsonDto>("""{"Name":"Bench"}""")!;
        var dumbbell = new EquipmentImportJsonDto { Name = "Dumbbell", Aliases = ["Weight"] };
        var barbell = new EquipmentImportJsonDto { Name = "Barbell", Aliases = ["Weight"] };

        var benchItem = factory.CreateImportCandidate(SeedExecutionOptions.Default, bench);
        var dumbbellItem = factory.CreateImportCandidate(SeedExecutionOptions.Default, dumbbell);
        var barbellItem = factory.CreateImportCandidate(SeedExecutionOptions.Default, barbell);

        Assert.Empty(bench.Aliases);
        Assert.Empty(benchItem.Entity.Aliases);
        Assert.Equal("Weight", Assert.Single(dumbbellItem.Entity.Aliases).Alias.Value);
        Assert.Equal("Weight", Assert.Single(barbellItem.Entity.Aliases).Alias.Value);
    }

    private sealed record TestSeedConfig(string SeedFileDirectory) : ISeedingConfig
    {
        public SeedingSource Source => SeedingSource.JsonFiles;
    }

    private sealed class TestUserProvider : ISystemUserProvider
    {
        private readonly User user = User.Existing(UserId.New(), "Seed mapping tests", UserRole.Admin);

        public User GetSystemAdminUser(string? name = null) => user;
    }
}
