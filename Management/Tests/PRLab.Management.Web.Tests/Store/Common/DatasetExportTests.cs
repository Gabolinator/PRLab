using FluentAssertions;
using PRLab.Management.Web.Models.Export;

namespace PRLab.Management.Web.Tests.Store.Common;

public sealed class DatasetExportTests
{
    [Theory]
    [InlineData("equipment", "equipment.import.json")]
    [InlineData("equipment.import.json", "equipment.import.json")]
    [InlineData("equipment.IMPORT.JSON", "equipment.IMPORT.JSON")]
    [InlineData("../equipment", null)]
    [InlineData("CON", null)]
    [InlineData("", null)]
    [InlineData("file.", null)]
    public void FilenamesAreValidatedAndUseFormatExtension(string name, string? expected) =>
        ExportFilename.Normalize(name, ".import.json").Should().Be(expected);

    [Fact]
    public void CollisionsAreDetectedAfterExtensionNormalization() =>
        ExportFilename.AreUniqueAndValid(["equipment", "EQUIPMENT.import.json"], ".import.json").Should().BeFalse();

    [Fact]
    public async Task DownloadArchiveContainsSeparateFiles()
    {
        byte[] content = await ExportArchive.CreateAsync(
            [("equipment.import.json", [1, 2]), ("muscles.import.json", [3, 4])], default);
        using var stream = new MemoryStream(content);
        using var archive = new System.IO.Compression.ZipArchive(stream);
        archive.Entries.Select(entry => entry.FullName).Should().Equal("equipment.import.json", "muscles.import.json");
        using var entryStream = archive.Entries[1].Open();
        using var file = new MemoryStream();
        await entryStream.CopyToAsync(file);
        file.ToArray().Should().Equal(3, 4);
    }
}

