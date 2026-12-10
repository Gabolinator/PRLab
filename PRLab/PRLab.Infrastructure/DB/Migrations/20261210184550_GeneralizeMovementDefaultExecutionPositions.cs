using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PRLab.Infrastructure.DB.Migrations
{
    /// <inheritdoc />
    public partial class GeneralizeMovementDefaultExecutionPositions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MovementDefaultExecutionPosition",
                schema: "public",
                columns: table => new
                {
                    Intent = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    MovementId = table.Column<Guid>(type: "uuid", nullable: false),
                    PositionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovementDefaultExecutionPosition", x => new { x.MovementId, x.Intent });
                    table.CheckConstraint("CK_MovementDefaultExecutionPosition_Intent", "\"Intent\" IN ('Pause', 'IsometricHold')");
                    table.ForeignKey(
                        name: "FK_MovementDefaultExecutionPosition_MovementExecutionPosition_~",
                        columns: x => new { x.MovementId, x.PositionId },
                        principalSchema: "public",
                        principalTable: "MovementExecutionPosition",
                        principalColumns: new[] { "MovementId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovementDefaultExecutionPosition_Movement_MovementId",
                        column: x => x.MovementId,
                        principalSchema: "public",
                        principalTable: "Movement",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                """
                LOCK TABLE public."MovementDefaultPause" IN ACCESS EXCLUSIVE MODE;
                INSERT INTO public."MovementDefaultExecutionPosition" ("MovementId", "Intent", "PositionId")
                SELECT "MovementId", 'Pause', "PositionId"
                FROM public."MovementDefaultPause";
                """);

            migrationBuilder.DropTable(
                name: "MovementDefaultPause",
                schema: "public");

            migrationBuilder.CreateIndex(
                name: "IX_MovementDefaultExecutionPosition_MovementId_PositionId",
                schema: "public",
                table: "MovementDefaultExecutionPosition",
                columns: new[] { "MovementId", "PositionId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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

            // The legacy table can store only pause defaults. Hold defaults are lost on downgrade.
            migrationBuilder.Sql(
                """
                LOCK TABLE public."MovementDefaultExecutionPosition" IN ACCESS EXCLUSIVE MODE;
                INSERT INTO public."MovementDefaultPause" ("MovementId", "PositionId")
                SELECT "MovementId", "PositionId"
                FROM public."MovementDefaultExecutionPosition"
                WHERE "Intent" = 'Pause';
                """);

            migrationBuilder.DropTable(
                name: "MovementDefaultExecutionPosition",
                schema: "public");

            migrationBuilder.CreateIndex(
                name: "IX_MovementDefaultPause_MovementId_PositionId",
                schema: "public",
                table: "MovementDefaultPause",
                columns: new[] { "MovementId", "PositionId" });
        }
    }
}
