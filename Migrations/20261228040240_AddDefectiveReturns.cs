using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Atlas.Migrations
{
    /// <inheritdoc />
    public partial class AddDefectiveReturns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Defective",
                table: "SaleDetails",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // La tienda no maneja camisas por cuello: esas tallas ya no se ofrecen (lo capturado se queda)
            migrationBuilder.Sql(
                """
                DELETE FROM "ProductTypeSizes" WHERE "SizeId" IN (SELECT "SizeId" FROM "Sizes" WHERE "Name" LIKE 'Cuello %');
                UPDATE "Sizes" SET "IsActive" = FALSE WHERE "Name" LIKE 'Cuello %';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Defective",
                table: "SaleDetails");
        }
    }
}
