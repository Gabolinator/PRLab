using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PRLab.Infrastructure.DB.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkoutExecutionOverrides : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkoutStepExecutionOverride",
                schema: "public",
                columns: table => new
                {
                    ExerciseStepId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkoutStepId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionDetails_Eccentric_Intent = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    ExecutionDetails_Eccentric_DurationSeconds = table.Column<int>(type: "integer", nullable: true),
                    ExecutionDetails_Concentric_Intent = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    ExecutionDetails_Concentric_DurationSeconds = table.Column<int>(type: "integer", nullable: true),
                    ExecutionDetails_Intent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutStepExecutionOverride", x => new { x.WorkoutStepId, x.ExerciseStepId });
                    table.ForeignKey(
                        name: "FK_WorkoutStepExecutionOverride_ExerciseBlock_ExerciseStepId",
                        column: x => x.ExerciseStepId,
                        principalSchema: "public",
                        principalTable: "ExerciseBlock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkoutStepExecutionOverride_WorkoutBlockSegmentStep_Workou~",
                        column: x => x.WorkoutStepId,
                        principalSchema: "public",
                        principalTable: "WorkoutBlockSegmentStep",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkoutStepPositionExecution",
                schema: "public",
                columns: table => new
                {
                    PositionId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkoutStepId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExerciseStepId = table.Column<Guid>(type: "uuid", nullable: false),
                    Intent = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DurationSeconds = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutStepPositionExecution", x => new { x.WorkoutStepId, x.ExerciseStepId, x.PositionId });
                    table.CheckConstraint("CK_WorkoutStepPositionExecution_Duration", "\"DurationSeconds\" IS NULL OR \"DurationSeconds\" > 0");
                    table.CheckConstraint("CK_WorkoutStepPositionExecution_Intent", "\"Intent\" IN ('Pause', 'IsometricHold')");
                    table.ForeignKey(
                        name: "FK_WorkoutStepPositionExecution_MovementExecutionPosition_Posi~",
                        column: x => x.PositionId,
                        principalSchema: "public",
                        principalTable: "MovementExecutionPosition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkoutStepPositionExecution_WorkoutStepExecutionOverride_W~",
                        columns: x => new { x.WorkoutStepId, x.ExerciseStepId },
                        principalSchema: "public",
                        principalTable: "WorkoutStepExecutionOverride",
                        principalColumns: new[] { "WorkoutStepId", "ExerciseStepId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutStepExecutionOverride_ExerciseStepId",
                schema: "public",
                table: "WorkoutStepExecutionOverride",
                column: "ExerciseStepId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutStepPositionExecution_PositionId",
                schema: "public",
                table: "WorkoutStepPositionExecution",
                column: "PositionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkoutStepPositionExecution",
                schema: "public");

            migrationBuilder.DropTable(
                name: "WorkoutStepExecutionOverride",
                schema: "public");
        }
    }
}
