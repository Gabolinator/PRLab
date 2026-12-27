using FluentAssertions;
using Npgsql;
using PRLab.Infrastructure.DB.Migrations;

namespace PRLab.Tests.InfrastructureTests;

public sealed class MeasurementMigrationTests
{
    private const string ConnectionVariable = "PRLAB_TEST_POSTGRESQL";

    [PostgreSqlFact]
    public async Task ConvertsSegmentExerciseAndRepeatTargetsWithTheirValuesIntact()
    {
        await using var connection = await OpenConnection();
        await using var transaction = await connection.BeginTransactionAsync();
        await CreateLegacyTables(connection, transaction);
        await using var seed = new NpgsqlCommand("""
            INSERT INTO "ExerciseBlock" VALUES ('RevolutionsPerMinute', 45, NULL), (NULL, NULL, NULL);
            INSERT INTO "WorkoutBlockSegment" VALUES
                ('Normal','HeartRate',NULL,NULL,140,150,NULL,NULL,NULL),
                ('ForQuality','SplitTime',NULL,NULL,NULL,NULL,'Per500Meters','00:02:10.125',NULL);
            INSERT INTO "WorkoutBlockSegmentStep" VALUES
                ('{"WorkTarget":{"Value":20,"TargetType":"Calories"},"IntentOverride":{"WorkIntent":"Normal","TargetIntensity":{"Type":"Watts","Value":200}},"CadenceTarget":{"Unit":"RevolutionsPerMinute","Value":50},"Partition":{"RepeatDetails":[{"Sequence":1,"TargetIntensity":{"Type":"CaloriesPerHour","Value":650}}]}}');
            """, connection, transaction);
        await seed.ExecuteNonQueryAsync();

        await ConvertMeasurements(connection, transaction);

        await using var verify = new NpgsqlCommand("""
            SELECT
                (SELECT "MeasurementTargets"#>>'{0,Type}' FROM pg_temp."ExerciseBlock" WHERE "CadenceTarget_Value"=45) = 'CyclingCadence'
                AND (SELECT "MeasurementTargets"#>>'{0,Value}' FROM pg_temp."ExerciseBlock" WHERE "CadenceTarget_Value"=45) = '45'
                AND (SELECT "IntentPrescription"#>>'{MeasurementTargets,0,Range,MinValue}' FROM pg_temp."WorkoutBlockSegment" WHERE "Intent"='Normal') = '140'
                AND (SELECT "IntentPrescription"#>>'{MeasurementTargets,0,Range,MaxValue}' FROM pg_temp."WorkoutBlockSegment" WHERE "Intent"='Normal') = '150'
                AND (SELECT "IntentPrescription"#>>'{MeasurementTargets,0,Type}' FROM pg_temp."WorkoutBlockSegment" WHERE "Intent"='ForQuality') = 'Pace'
                AND (SELECT "IntentPrescription"#>>'{MeasurementTargets,0,PaceTarget,Duration}' FROM pg_temp."WorkoutBlockSegment" WHERE "Intent"='ForQuality') = '00:02:10.125000'
                AND (SELECT jsonb_array_length("Prescription"->'MeasurementOverrides') FROM pg_temp."WorkoutBlockSegmentStep") = 2
                AND (SELECT "Prescription"#>>'{MeasurementOverrides,0,Target,Value}' FROM pg_temp."WorkoutBlockSegmentStep") = '200'
                AND (SELECT "Prescription"#>>'{MeasurementOverrides,1,Target,Value}' FROM pg_temp."WorkoutBlockSegmentStep") = '50'
                AND (SELECT "Prescription"#>>'{Partition,RepeatDetails,0,MeasurementOverrides,0,Target,Value}' FROM pg_temp."WorkoutBlockSegmentStep") = '650'
                AND (SELECT "Prescription"#>>'{WorkTarget,Value}' FROM pg_temp."WorkoutBlockSegmentStep") = '20';
            """, connection, transaction);
        (await verify.ExecuteScalarAsync()).Should().Be(true);
        await transaction.RollbackAsync();
    }

    [PostgreSqlFact]
    public async Task RejectsALegacyCadenceMeasurementWithoutAnEstablishedUnit()
    {
        await using var connection = await OpenConnection();
        await using var transaction = await connection.BeginTransactionAsync();
        await CreateLegacyTables(connection, transaction);
        await using var seed = new NpgsqlCommand("""
            INSERT INTO "WorkoutBlockSegment" VALUES
                ('Normal','Cadence',50,NULL,NULL,NULL,NULL,NULL,NULL);
            """, connection, transaction);
        await seed.ExecuteNonQueryAsync();

        Func<Task> convert = () => ConvertMeasurements(connection, transaction);
        await convert.Should().ThrowAsync<PostgresException>().WithMessage("*Cannot safely migrate legacy measurement type*");
        await transaction.RollbackAsync();
    }

    private static async Task<NpgsqlConnection> OpenConnection()
    {
        var connection = new NpgsqlConnection(Environment.GetEnvironmentVariable(ConnectionVariable));
        await connection.OpenAsync();
        return connection;
    }

    private static async Task CreateLegacyTables(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        await using var command = new NpgsqlCommand("""
            CREATE TEMP TABLE "ExerciseBlock" ("CadenceTarget_Unit" text, "CadenceTarget_Value" numeric, "MeasurementTargets" jsonb);
            CREATE TEMP TABLE "WorkoutBlockSegment" ("Intent" text, "IntentTargetIntensityType" text, "IntentTargetIntensityValue" numeric,
                "IntentTargetIntensityLevel" text, "IntentTargetIntensityRangeMinValue" numeric, "IntentTargetIntensityRangeMaxValue" numeric,
                "IntentTargetIntensityPaceUnit" text, "IntentTargetIntensityPaceDuration" interval, "IntentPrescription" jsonb);
            CREATE TEMP TABLE "WorkoutBlockSegmentStep" ("Prescription" jsonb);
            """, connection, transaction);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task ConvertMeasurements(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        var sql = ConsolidateMeasurementTargets.ConvertExistingMeasurements.Replace("public.", "pg_temp.");
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class PostgreSqlFactAttribute : FactAttribute
    {
        public PostgreSqlFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
                Skip = $"Set {ConnectionVariable} to execute the PostgreSQL migration fixture tests.";
        }
    }
}
