using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PRLab.Infrastructure.DB.Migrations
{
    /// <inheritdoc />
    public partial class AddMovementExecutionPositions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MovementExecutionPosition",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MovementId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    NameKey = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    PositionType = table.Column<int>(type: "integer", nullable: false),
                    SupportsPause = table.Column<bool>(type: "boolean", nullable: false),
                    SupportsIsometricHold = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovementExecutionPosition", x => x.Id);
                    table.UniqueConstraint("AK_MovementExecutionPosition_MovementId_Id", x => new { x.MovementId, x.Id });
                    table.CheckConstraint("CK_MovementExecutionPosition_PositionType", "\"PositionType\" BETWEEN 0 AND 7");
                    table.ForeignKey(
                        name: "FK_MovementExecutionPosition_Movement_MovementId",
                        column: x => x.MovementId,
                        principalSchema: "public",
                        principalTable: "Movement",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MovementDefaultPause",
                schema: "public",
                columns: table => new
                {
                    MovementId = table.Column<Guid>(type: "uuid", nullable: false),
                    PositionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovementDefaultPause", x => x.MovementId);
                    table.ForeignKey(
                        name: "FK_MovementDefaultPause_MovementExecutionPosition_MovementId_P~",
                        columns: x => new { x.MovementId, x.PositionId },
                        principalSchema: "public",
                        principalTable: "MovementExecutionPosition",
                        principalColumns: new[] { "MovementId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovementDefaultPause_Movement_MovementId",
                        column: x => x.MovementId,
                        principalSchema: "public",
                        principalTable: "Movement",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MovementDefaultPause_MovementId_PositionId",
                schema: "public",
                table: "MovementDefaultPause",
                columns: new[] { "MovementId", "PositionId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovementExecutionPosition_MovementId_NameKey",
                schema: "public",
                table: "MovementExecutionPosition",
                columns: new[] { "MovementId", "NameKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MovementDefaultPause",
                schema: "public");

            migrationBuilder.DropTable(
                name: "MovementExecutionPosition",
                schema: "public");
        }
    }
}
