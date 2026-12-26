using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Atlas.Migrations
{
    /// <inheritdoc />
    public partial class AddProductTypeDepartment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "ProductTypes",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductTypes_DepartmentId",
                table: "ProductTypes",
                column: "DepartmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductTypes_Departments_DepartmentId",
                table: "ProductTypes",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "DepartmentId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductTypes_Departments_DepartmentId",
                table: "ProductTypes");

            migrationBuilder.DropIndex(
                name: "IX_ProductTypes_DepartmentId",
                table: "ProductTypes");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "ProductTypes");
        }
    }
}
