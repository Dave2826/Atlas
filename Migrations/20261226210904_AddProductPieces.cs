using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Atlas.Migrations
{
    /// <inheritdoc />
    public partial class AddProductPieces : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProductPieces",
                columns: table => new
                {
                    ProductPieceId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ProductSizeStockId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductPieces", x => x.ProductPieceId);
                    table.ForeignKey(
                        name: "FK_ProductPieces_ProductSizeStocks_ProductSizeStockId",
                        column: x => x.ProductSizeStockId,
                        principalTable: "ProductSizeStocks",
                        principalColumn: "ProductSizeStockId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductPieces_ProductSizeStockId",
                table: "ProductPieces",
                column: "ProductSizeStockId");

            // Las existencias que ya estaban capturadas reciben un codigo por pieza
            migrationBuilder.Sql("""
                INSERT INTO "ProductPieces" ("ProductSizeStockId","Status","CreatedAt")
                SELECT s."ProductSizeStockId", 1, now()
                FROM "ProductSizeStocks" s, generate_series(1, s."Quantity");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductPieces");
        }
    }
}
