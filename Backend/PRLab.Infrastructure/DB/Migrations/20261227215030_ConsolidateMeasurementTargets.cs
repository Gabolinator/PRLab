using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PRLab.Infrastructure.DB.Migrations
{
    /// <inheritdoc />
    public partial class ConsolidateMeasurementTargets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IntentPrescription",
                schema: "public",
                table: "WorkoutBlockSegment",
                type: "jsonb",
                nullable: false,
                defaultValue: "{}");

            migrationBuilder.AddColumn<string>(
                name: "MeasurementTargets",
                schema: "public",
                table: "ExerciseBlock",
                type: "jsonb",
                nullable: true);
            migrationBuilder.Sql(ConvertExistingMeasurements);
            migrationBuilder.DropColumn(
                name: "Intent",
                schema: "public",
                table: "WorkoutBlockSegment");

            migrationBuilder.DropColumn(
                name: "IntentTargetIntensityLevel",
                schema: "public",
                table: "WorkoutBlockSegment");

            migrationBuilder.DropColumn(
                name: "IntentTargetIntensityPaceDuration",
                schema: "public",
                table: "WorkoutBlockSegment");

            migrationBuilder.DropColumn(
                name: "IntentTargetIntensityPaceUnit",
                schema: "public",
                table: "WorkoutBlockSegment");

            migrationBuilder.DropColumn(
                name: "IntentTargetIntensityRangeMaxValue",
                schema: "public",
                table: "WorkoutBlockSegment");

            migrationBuilder.DropColumn(
                name: "IntentTargetIntensityRangeMinValue",
                schema: "public",
                table: "WorkoutBlockSegment");

            migrationBuilder.DropColumn(
                name: "IntentTargetIntensityType",
                schema: "public",
                table: "WorkoutBlockSegment");

            migrationBuilder.DropColumn(
                name: "IntentTargetIntensityValue",
                schema: "public",
                table: "WorkoutBlockSegment");

            migrationBuilder.DropColumn(
                name: "CadenceTarget_Unit",
                schema: "public",
                table: "ExerciseBlock");

            migrationBuilder.DropColumn(
                name: "CadenceTarget_Value",
                schema: "public",
                table: "ExerciseBlock");

        }

        internal const string ConvertExistingMeasurements = """
            CREATE FUNCTION pg_temp.convert_measurement(target jsonb) RETURNS jsonb
            LANGUAGE plpgsql AS $$
            DECLARE kind text;
            BEGIN
                IF target IS NULL OR target = 'null'::jsonb THEN RETURN NULL; END IF;
                kind := target->>'Type';
                IF kind IS NULL OR kind NOT IN ('Rpe','HeartRate','RepsInTheTank','PercentMaxHeartRate',
                    'Pace','SplitTime','Watts','CaloriesPerHour','Zone','Qualitative') THEN
                    RAISE EXCEPTION 'Cannot safely migrate legacy measurement type: %', target;
                END IF;
                IF kind = 'SplitTime' THEN kind := 'Pace'; END IF;
                IF num_nonnulls(target->>'Value', target->>'Level', target->>'Range', target->>'PaceTarget') <> 1 THEN
                    RAISE EXCEPTION 'Invalid legacy measurement representation: %', target;
                END IF;
                IF (kind = 'Qualitative') <> (target->>'Level' IS NOT NULL) OR
                    (kind = 'Pace') <> (target->>'PaceTarget' IS NOT NULL) OR
                    (target->>'Range' IS NOT NULL AND
                        (target#>>'{Range,MinValue}' IS NULL OR target#>>'{Range,MaxValue}' IS NULL)) OR
                    (target->>'PaceTarget' IS NOT NULL AND
                        (target#>>'{PaceTarget,Unit}' IS NULL OR target#>>'{PaceTarget,Duration}' IS NULL)) THEN
                    RAISE EXCEPTION 'Incomplete legacy measurement: %', target;
                END IF;
                RETURN jsonb_strip_nulls(target || jsonb_build_object('Type', kind, 'Aggregation', 'Unspecified'));
            END $$;

            CREATE FUNCTION pg_temp.convert_cadence(unit text, amount numeric) RETURNS jsonb
            LANGUAGE plpgsql AS $$
            BEGIN
                IF unit IS NULL AND amount IS NULL THEN RETURN NULL; END IF;
                IF unit IS DISTINCT FROM 'RevolutionsPerMinute' OR amount IS NULL OR amount <= 0 THEN
                    RAISE EXCEPTION 'Cannot safely migrate cadence: % %', amount, unit;
                END IF;
                RETURN jsonb_build_object('Type','CyclingCadence','Aggregation','Unspecified','Value',amount);
            END $$;

            CREATE FUNCTION pg_temp.measurement_override(target jsonb) RETURNS jsonb
            LANGUAGE sql AS $$
                SELECT CASE WHEN target IS NULL THEN '[]'::jsonb ELSE
                    jsonb_build_array(jsonb_build_object('Type',target->>'Type',
                        'Aggregation','Unspecified','Target',target)) END
            $$;

            CREATE FUNCTION pg_temp.measurement_duration(duration interval) RETURNS text
            LANGUAGE plpgsql AS $$
            BEGIN
                IF duration <= interval '0' OR extract(year FROM duration) <> 0 OR extract(month FROM duration) <> 0 THEN
                    RAISE EXCEPTION 'Cannot safely migrate pace duration: %', duration;
                END IF;
                RETURN CASE WHEN extract(day FROM duration) > 0 THEN extract(day FROM duration)::text || '.' ELSE '' END
                    || to_char(duration, 'HH24:MI:SS.US');
            END $$;

            CREATE FUNCTION pg_temp.convert_step_prescription(p jsonb) RETURNS jsonb
            LANGUAGE plpgsql AS $$
            DECLARE targets jsonb;
            DECLARE repeats jsonb;
            BEGIN
                IF p IS NULL OR p = 'null'::jsonb THEN RETURN p; END IF;
                targets := pg_temp.measurement_override(pg_temp.convert_measurement(p#>'{IntentOverride,TargetIntensity}'))
                    || pg_temp.measurement_override(pg_temp.convert_cadence(
                        p#>>'{CadenceTarget,Unit}', (p#>>'{CadenceTarget,Value}')::numeric));
                p := (p - 'CadenceTarget') #- '{IntentOverride,TargetIntensity}';
                p := p || jsonb_build_object('MeasurementOverrides', targets);
                IF jsonb_typeof(p#>'{Partition,RepeatDetails}') = 'array' THEN
                    SELECT coalesce(jsonb_agg((r - 'TargetIntensity') || jsonb_build_object('MeasurementOverrides',
                        pg_temp.measurement_override(pg_temp.convert_measurement(r->'TargetIntensity'))) ORDER BY ordinal), '[]'::jsonb)
                    INTO repeats
                    FROM jsonb_array_elements(p#>'{Partition,RepeatDetails}') WITH ORDINALITY AS entries(r, ordinal);
                    p := jsonb_set(p, '{Partition,RepeatDetails}', repeats);
                END IF;
                RETURN p;
            END $$;

            UPDATE public."ExerciseBlock"
            SET "MeasurementTargets" = CASE WHEN "CadenceTarget_Unit" IS NULL AND "CadenceTarget_Value" IS NULL
                THEN '[]'::jsonb ELSE jsonb_build_array(pg_temp.convert_cadence("CadenceTarget_Unit", "CadenceTarget_Value")) END;

            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM public."WorkoutBlockSegment" WHERE "IntentTargetIntensityType" IS NULL AND
                    num_nonnulls("IntentTargetIntensityValue", "IntentTargetIntensityLevel",
                        "IntentTargetIntensityRangeMinValue", "IntentTargetIntensityRangeMaxValue",
                        "IntentTargetIntensityPaceUnit", "IntentTargetIntensityPaceDuration") > 0) THEN
                    RAISE EXCEPTION 'Cannot safely migrate segment measurement without a type.';
                END IF;
            END $$;

            UPDATE public."WorkoutBlockSegment"
            SET "IntentPrescription" = jsonb_build_object('WorkIntent', "Intent", 'MeasurementTargets',
                CASE WHEN "IntentTargetIntensityType" IS NULL THEN '[]'::jsonb ELSE
                jsonb_build_array(pg_temp.convert_measurement(jsonb_strip_nulls(jsonb_build_object(
                    'Type', "IntentTargetIntensityType", 'Value', "IntentTargetIntensityValue",
                    'Level', "IntentTargetIntensityLevel",
                    'Range', CASE WHEN "IntentTargetIntensityRangeMinValue" IS NOT NULL OR "IntentTargetIntensityRangeMaxValue" IS NOT NULL
                        THEN jsonb_build_object('MinValue', "IntentTargetIntensityRangeMinValue", 'MaxValue', "IntentTargetIntensityRangeMaxValue") END,
                    'PaceTarget', CASE WHEN "IntentTargetIntensityPaceUnit" IS NOT NULL OR "IntentTargetIntensityPaceDuration" IS NOT NULL
                        THEN jsonb_build_object('Unit', "IntentTargetIntensityPaceUnit",
                            'Duration', pg_temp.measurement_duration("IntentTargetIntensityPaceDuration")) END
                )))) END);

            UPDATE public."WorkoutBlockSegmentStep"
            SET "Prescription" = pg_temp.convert_step_prescription("Prescription")
            WHERE "Prescription" IS NOT NULL;

            DROP FUNCTION pg_temp.convert_step_prescription(jsonb);
            DROP FUNCTION pg_temp.measurement_duration(interval);
            DROP FUNCTION pg_temp.measurement_override(jsonb);
            DROP FUNCTION pg_temp.convert_cadence(text, numeric);
            DROP FUNCTION pg_temp.convert_measurement(jsonb);
            """;

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Multiple measurement targets cannot be safely downgraded. Restore a pre-migration backup.");
        }
    }
}
