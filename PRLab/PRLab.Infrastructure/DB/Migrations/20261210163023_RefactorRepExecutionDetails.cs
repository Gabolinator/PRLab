using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PRLab.Infrastructure.DB.Migrations
{
    /// <inheritdoc />
    public partial class RefactorRepExecutionDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExecutionDetails_BottomIntent",
                schema: "public",
                table: "ExerciseBlock");

            migrationBuilder.DropColumn(
                name: "ExecutionDetails_BottomPauseSeconds",
                schema: "public",
                table: "ExerciseBlock");

            migrationBuilder.DropColumn(
                name: "ExecutionDetails_TopIntent",
                schema: "public",
                table: "ExerciseBlock");

            migrationBuilder.DropColumn(
                name: "ExecutionDetails_TopPauseSeconds",
                schema: "public",
                table: "ExerciseBlock");

            migrationBuilder.CreateTable(
                name: "ExerciseStepPositionExecution",
                schema: "public",
                columns: table => new
                {
                    PositionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExerciseStepId = table.Column<Guid>(type: "uuid", nullable: false),
                    Intent = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    DurationSeconds = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExerciseStepPositionExecution", x => new { x.ExerciseStepId, x.PositionId });
                    table.CheckConstraint("CK_ExerciseStepPositionExecution_Duration", "\"DurationSeconds\" IS NULL OR \"DurationSeconds\" > 0");
                    table.CheckConstraint("CK_ExerciseStepPositionExecution_Intent", "\"Intent\" IN ('Pause', 'IsometricHold')");
                    table.ForeignKey(
                        name: "FK_ExerciseStepPositionExecution_ExerciseBlock_ExerciseStepId",
                        column: x => x.ExerciseStepId,
                        principalSchema: "public",
                        principalTable: "ExerciseBlock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ExerciseStepPositionExecution_MovementExecutionPosition_Pos~",
                        column: x => x.PositionId,
                        principalSchema: "public",
                        principalTable: "MovementExecutionPosition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseStepPositionExecution_PositionId",
                schema: "public",
                table: "ExerciseStepPositionExecution",
                column: "PositionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExerciseStepPositionExecution",
                schema: "public");

            migrationBuilder.AddColumn<string>(
                name: "ExecutionDetails_BottomIntent",
                schema: "public",
                table: "ExerciseBlock",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExecutionDetails_BottomPauseSeconds",
                schema: "public",
                table: "ExerciseBlock",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExecutionDetails_TopIntent",
                schema: "public",
                table: "ExerciseBlock",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExecutionDetails_TopPauseSeconds",
                schema: "public",
                table: "ExerciseBlock",
                type: "integer",
                nullable: true);
        }
    }
}
