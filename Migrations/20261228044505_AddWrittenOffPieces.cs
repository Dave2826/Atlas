using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Atlas.Migrations
{
    /// <inheritdoc />
    public partial class AddWrittenOffPieces : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "WrittenOffAt",
                table: "ProductPieces",
                type: "timestamp with time zone",
                nullable: true);

            // Las que ya se habian dado de baja por malas conservan su fecha
            migrationBuilder.Sql(
                """
                UPDATE "ProductPieces" AS p SET "WrittenOffAt" = d."ReturnedAt"
                FROM "SaleDetails" AS d
                WHERE d."ProductPieceId" = p."ProductPieceId" AND d."Defective" AND p."Status" = 4;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WrittenOffAt",
                table: "ProductPieces");
        }
    }
}
