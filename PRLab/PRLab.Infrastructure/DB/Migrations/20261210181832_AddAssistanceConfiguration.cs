using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PRLab.Infrastructure.DB.Migrations
{
    /// <inheritdoc />
    public partial class AddAssistanceConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExerciseStepAssistance",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Mechanism = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Effect = table.Column<int>(type: "integer", nullable: false),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Instructions = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ExerciseStepId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExerciseStepAssistance", x => x.Id);
                    table.CheckConstraint("CK_ExerciseStepAssistance_Effect", "\"Effect\" BETWEEN 0 AND 3");
                    table.CheckConstraint("CK_ExerciseStepAssistance_Mechanism", "\"Mechanism\" = 'SelfSupport' OR (\"Mechanism\" = 'Equipment' AND \"EquipmentId\" IS NOT NULL) OR (\"Mechanism\" = 'Partner' AND \"EquipmentId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_ExerciseStepAssistance_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalSchema: "public",
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExerciseStepAssistance_ExerciseBlock_ExerciseStepId",
                        column: x => x.ExerciseStepId,
                        principalSchema: "public",
                        principalTable: "ExerciseBlock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkoutStepAssistanceOverride",
                schema: "public",
                columns: table => new
                {
                    ExerciseStepId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkoutStepId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutStepAssistanceOverride", x => new { x.WorkoutStepId, x.ExerciseStepId });
                    table.ForeignKey(
                        name: "FK_WorkoutStepAssistanceOverride_ExerciseBlock_ExerciseStepId",
                        column: x => x.ExerciseStepId,
                        principalSchema: "public",
                        principalTable: "ExerciseBlock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkoutStepAssistanceOverride_WorkoutBlockSegmentStep_Worko~",
                        column: x => x.WorkoutStepId,
                        principalSchema: "public",
                        principalTable: "WorkoutBlockSegmentStep",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkoutStepAssistance",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Mechanism = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Effect = table.Column<int>(type: "integer", nullable: false),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Instructions = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ExerciseStepId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkoutStepId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutStepAssistance", x => x.Id);
                    table.CheckConstraint("CK_WorkoutStepAssistance_Effect", "\"Effect\" BETWEEN 0 AND 3");
                    table.CheckConstraint("CK_WorkoutStepAssistance_Mechanism", "\"Mechanism\" = 'SelfSupport' OR (\"Mechanism\" = 'Equipment' AND \"EquipmentId\" IS NOT NULL) OR (\"Mechanism\" = 'Partner' AND \"EquipmentId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_WorkoutStepAssistance_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalSchema: "public",
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkoutStepAssistance_WorkoutStepAssistanceOverride_Workout~",
                        columns: x => new { x.WorkoutStepId, x.ExerciseStepId },
                        principalSchema: "public",
                        principalTable: "WorkoutStepAssistanceOverride",
                        principalColumns: new[] { "WorkoutStepId", "ExerciseStepId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseStepAssistance_EquipmentId",
                schema: "public",
                table: "ExerciseStepAssistance",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseStepAssistance_ExerciseStepId",
                schema: "public",
                table: "ExerciseStepAssistance",
                column: "ExerciseStepId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutStepAssistance_EquipmentId",
                schema: "public",
                table: "WorkoutStepAssistance",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutStepAssistance_WorkoutStepId_ExerciseStepId",
                schema: "public",
                table: "WorkoutStepAssistance",
                columns: new[] { "WorkoutStepId", "ExerciseStepId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutStepAssistanceOverride_ExerciseStepId",
                schema: "public",
                table: "WorkoutStepAssistanceOverride",
                column: "ExerciseStepId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExerciseStepAssistance",
                schema: "public");

            migrationBuilder.DropTable(
                name: "WorkoutStepAssistance",
                schema: "public");

            migrationBuilder.DropTable(
                name: "WorkoutStepAssistanceOverride",
                schema: "public");
        }
    }
}
