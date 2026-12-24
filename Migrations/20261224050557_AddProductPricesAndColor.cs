using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Atlas.Migrations
{
    /// <inheritdoc />
    public partial class AddProductPricesAndColor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProductSizeStocks_ProductId",
                table: "ProductSizeStocks");

            migrationBuilder.AlterColumn<string>(
                name: "Size",
                table: "ProductSizeStocks",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "Color",
                table: "ProductSizeStocks",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Único");

            migrationBuilder.AddColumn<decimal>(
                name: "Cost",
                table: "Products",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SalePrice",
                table: "Products",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductSizeStocks_ProductId_Size_Color",
                table: "ProductSizeStocks",
                columns: new[] { "ProductId", "Size", "Color" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductSizeStocks_Quantity",
                table: "ProductSizeStocks",
                sql: "\"Quantity\" >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProductSizeStocks_ProductId_Size_Color",
                table: "ProductSizeStocks");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProductSizeStocks_Quantity",
                table: "ProductSizeStocks");

            migrationBuilder.DropColumn(
                name: "Color",
                table: "ProductSizeStocks");

            migrationBuilder.DropColumn(
                name: "Cost",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "SalePrice",
                table: "Products");

            migrationBuilder.AlterColumn<string>(
                name: "Size",
                table: "ProductSizeStocks",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.CreateIndex(
                name: "IX_ProductSizeStocks_ProductId",
                table: "ProductSizeStocks",
                column: "ProductId");
        }
    }
}
