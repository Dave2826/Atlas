using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Atlas.Migrations
{
    /// <inheritdoc />
    public partial class AddStoreOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Attempts",
                table: "SpecialOrders",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedPrice",
                table: "SpecialOrders",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "NeededBy",
                table: "SpecialOrders",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProductPieceId",
                table: "SpecialOrders",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProductTypeId",
                table: "SpecialOrders",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProductPieceId",
                table: "SaleDetails",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReturnedAt",
                table: "SaleDetails",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProductPieceId",
                table: "LayawayItems",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AuditEntries",
                columns: table => new
                {
                    AuditEntryId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Username = table.Column<string>(type: "text", nullable: false),
                    AuthorizedBy = table.Column<string>(type: "text", nullable: true),
                    Action = table.Column<string>(type: "text", nullable: false),
                    Detail = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEntries", x => x.AuditEntryId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SpecialOrders_ProductPieceId",
                table: "SpecialOrders",
                column: "ProductPieceId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecialOrders_ProductTypeId",
                table: "SpecialOrders",
                column: "ProductTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleDetails_ProductPieceId",
                table: "SaleDetails",
                column: "ProductPieceId");

            migrationBuilder.CreateIndex(
                name: "IX_LayawayItems_ProductPieceId",
                table: "LayawayItems",
                column: "ProductPieceId");

            migrationBuilder.AddForeignKey(
                name: "FK_LayawayItems_ProductPieces_ProductPieceId",
                table: "LayawayItems",
                column: "ProductPieceId",
                principalTable: "ProductPieces",
                principalColumn: "ProductPieceId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SaleDetails_ProductPieces_ProductPieceId",
                table: "SaleDetails",
                column: "ProductPieceId",
                principalTable: "ProductPieces",
                principalColumn: "ProductPieceId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SpecialOrders_ProductPieces_ProductPieceId",
                table: "SpecialOrders",
                column: "ProductPieceId",
                principalTable: "ProductPieces",
                principalColumn: "ProductPieceId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_SpecialOrders_ProductTypes_ProductTypeId",
                table: "SpecialOrders",
                column: "ProductTypeId",
                principalTable: "ProductTypes",
                principalColumn: "ProductTypeId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LayawayItems_ProductPieces_ProductPieceId",
                table: "LayawayItems");

            migrationBuilder.DropForeignKey(
                name: "FK_SaleDetails_ProductPieces_ProductPieceId",
                table: "SaleDetails");

            migrationBuilder.DropForeignKey(
                name: "FK_SpecialOrders_ProductPieces_ProductPieceId",
                table: "SpecialOrders");

            migrationBuilder.DropForeignKey(
                name: "FK_SpecialOrders_ProductTypes_ProductTypeId",
                table: "SpecialOrders");

            migrationBuilder.DropTable(
                name: "AuditEntries");

            migrationBuilder.DropIndex(
                name: "IX_SpecialOrders_ProductPieceId",
                table: "SpecialOrders");

            migrationBuilder.DropIndex(
                name: "IX_SpecialOrders_ProductTypeId",
                table: "SpecialOrders");

            migrationBuilder.DropIndex(
                name: "IX_SaleDetails_ProductPieceId",
                table: "SaleDetails");

            migrationBuilder.DropIndex(
                name: "IX_LayawayItems_ProductPieceId",
                table: "LayawayItems");

            migrationBuilder.DropColumn(
                name: "Attempts",
                table: "SpecialOrders");

            migrationBuilder.DropColumn(
                name: "EstimatedPrice",
                table: "SpecialOrders");

            migrationBuilder.DropColumn(
                name: "NeededBy",
                table: "SpecialOrders");

            migrationBuilder.DropColumn(
                name: "ProductPieceId",
                table: "SpecialOrders");

            migrationBuilder.DropColumn(
                name: "ProductTypeId",
                table: "SpecialOrders");

            migrationBuilder.DropColumn(
                name: "ProductPieceId",
                table: "SaleDetails");

            migrationBuilder.DropColumn(
                name: "ReturnedAt",
                table: "SaleDetails");

            migrationBuilder.DropColumn(
                name: "ProductPieceId",
                table: "LayawayItems");
        }
    }
}
