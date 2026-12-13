using System.Text.Json;
using ExcelDataReader.Exceptions;
using Microsoft.Extensions.Options;
using PRLab.Application.WorkoutImport.Config;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Infrastructure.Utilities;
using PRLab.Infrastructure.WorkoutImport.Extraction;
using PRLab.Infrastructure.WorkoutImport.Extraction.Excel;
using PRLab.Infrastructure.WorkoutImport.Extraction.Excel.Model;
using PRLab.Infrastructure.WorkoutImport.Interpretation;
using PRLab.Infrastructure.WorkoutImport.Interpretation.CoachExcel;
using PRLab.Infrastructure.WorkoutImport.Profile;
using PRLab.Infrastructure.WorkoutImport.Profile.Excel;

namespace PRLab.Tests.WorkoutImport;

public sealed class WorkoutImportExceptionTests
{
    [Fact]
    public async Task ReportsMissingFileAndPreservesTheFileException()
    {
        var coordinator = new WorkoutImportExtractorCoordinator([], new PRLabLogger());
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");

        var exception = await Assert.ThrowsAsync<WorkoutImportExtractionException>(
            () => coordinator.ExtractAsync(path));

        Assert.Contains(path, exception.Message);
        Assert.IsType<FileNotFoundException>(exception.InnerException);
    }

    [Fact]
    public async Task ReportsMissingCompatibleExtractor()
    {
        var path = Path.GetTempFileName();
        var coordinator = new WorkoutImportExtractorCoordinator([], new PRLabLogger());

        try
        {
            await File.WriteAllBytesAsync(path, [1]);
            var exception = await Assert.ThrowsAsync<WorkoutImportExtractionException>(
                () => coordinator.ExtractAsync(path));

            Assert.Contains("No workout source extractor", exception.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ReportsInvalidExcelWorkbookAndPreservesTheReaderException()
    {
        var extractor = new ExcelWorkoutSourceExtractor(new PRLabLogger());
        var source = WorkoutImportSource.FromFile("invalid.xlsx", new byte[32]);

        var exception = await Assert.ThrowsAsync<WorkoutImportExtractionException>(
            () => extractor.ExtractAsync(source));

        Assert.Contains("invalid.xlsx", exception.Message);
        Assert.IsAssignableFrom<ExcelReaderException>(exception.InnerException);
    }

    [Fact]
    public async Task ReportsIncompatibleInterpreterSourceAndMissingInterpreter()
    {
        IWorkoutImportInterpreter interpreter = new CoachExcelWorkoutImportInterpreter(new PRLabLogger());
        var source = new TextSource();
        var context = CreateContext();
        var coordinator = new WorkoutImportInterpreterCoordinator([interpreter]);

        Assert.False(interpreter.CanHandle(source));
        var incompatible = await Assert.ThrowsAsync<WorkoutImportInterpretationException>(
            () => interpreter.InterpretAsync(source, context));
        var unsupported = await Assert.ThrowsAsync<WorkoutImportInterpretationException>(
            () => coordinator.InterpretAsync(source, context));

        Assert.Contains(nameof(ExtractedExcelWorkoutSource), incompatible.Message);
        Assert.Contains(nameof(TextSource), incompatible.Message);
        Assert.Contains("No workout import interpreter", unsupported.Message);
    }

    [Fact]
    public async Task ReportsMissingRequiredExcelColumn()
    {
        IWorkoutImportInterpreter interpreter = new CoachExcelWorkoutImportInterpreter(new PRLabLogger());
        var context = CreateContext();
        var workbook = new ExtractedExcelWorkoutSource
        {
            SourceType = ImportSourceType.File,
            NormalizedText = string.Empty
        };

        var exception = await Assert.ThrowsAsync<WorkoutImportInterpretationException>(
            () => interpreter.InterpretAsync(workbook, context));

        Assert.Contains("'Exercise'", exception.Message);
    }

    [Fact]
    public async Task ReportsInvalidProfileJsonAndPreservesTheJsonException()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, "{");

        try
        {
            var provider = new JsonWorkoutImportProfileProvider(
                Options.Create(new WorkoutImportOptions { ProfileDirectory = Path.GetTempPath() }),
                new PRLabLogger());

            var exception = await Assert.ThrowsAsync<WorkoutImportInterpretationException>(
                () => provider.GetAsync(Path.GetFileNameWithoutExtension(path)));

            Assert.IsAssignableFrom<JsonException>(exception.InnerException);
            Assert.Contains(Path.GetFileNameWithoutExtension(path), exception.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task CancellationPropagatesBeforeReadingOrSelectingAnInterpreter()
    {
        var token = new CancellationToken(canceled: true);
        var extractor = new WorkoutImportExtractorCoordinator([], new PRLabLogger());
        var interpreter = new WorkoutImportInterpreterCoordinator([]);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => extractor.ExtractAsync("missing.xlsx", token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => interpreter.InterpretAsync(new TextSource(), CreateContext(), token));
    }

    private static WorkoutImportContext CreateContext() =>
        new()
        {
            UserId = UserId.New(),
            Catalogs = WorkoutImportTestCatalogs.CreateEmpty(),
            Profile = new WorkoutImportProfile
            {
                Name = "Test profile",
                SourceProfiles = [new ExcelWorkoutImportSourceProfile()]
            }
        };

    private sealed class TextSource : IExtractedWorkoutSource
    {
        public ImportSourceType SourceType => ImportSourceType.Text;
        public string? SourceName => null;
        public string NormalizedText => string.Empty;
    }
}
