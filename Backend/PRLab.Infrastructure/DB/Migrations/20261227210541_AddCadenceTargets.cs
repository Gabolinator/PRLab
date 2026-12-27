using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PRLab.Infrastructure.DB.Migrations
{
    /// <inheritdoc />
    public partial class AddCadenceTargets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CadenceTarget_Unit",
                schema: "public",
                table: "ExerciseBlock",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CadenceTarget_Value",
                schema: "public",
                table: "ExerciseBlock",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CadenceTarget_Unit",
                schema: "public",
                table: "ExerciseBlock");

            migrationBuilder.DropColumn(
                name: "CadenceTarget_Value",
                schema: "public",
                table: "ExerciseBlock");
        }
    }
}
