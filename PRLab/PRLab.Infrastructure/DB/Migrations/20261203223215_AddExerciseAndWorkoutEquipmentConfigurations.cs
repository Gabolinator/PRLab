using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PRLab.Infrastructure.DB.Migrations
{
    /// <inheritdoc />
    public partial class AddExerciseAndWorkoutEquipmentConfigurations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExerciseStepEquipmentConfiguration",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: true),
                    Measurement_Type = table.Column<string>(type: "text", nullable: true),
                    Measurement_Value = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    Measurement_Unit = table.Column<string>(type: "text", nullable: true),
                    Usage = table.Column<string>(type: "text", nullable: true),
                    IsQuantityFixed = table.Column<bool>(type: "boolean", nullable: false),
                    ExerciseStepId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExerciseStepEquipmentConfiguration", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExerciseStepEquipmentConfiguration_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalSchema: "public",
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExerciseStepEquipmentConfiguration_ExerciseBlock_ExerciseSt~",
                        column: x => x.ExerciseStepId,
                        principalSchema: "public",
                        principalTable: "ExerciseBlock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseStepEquipmentConfiguration_EquipmentId",
                schema: "public",
                table: "ExerciseStepEquipmentConfiguration",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ExerciseStepEquipmentConfiguration_ExerciseStepId_Equipment~",
                schema: "public",
                table: "ExerciseStepEquipmentConfiguration",
                columns: new[] { "ExerciseStepId", "EquipmentId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExerciseStepEquipmentConfiguration",
                schema: "public");
        }
    }
}
