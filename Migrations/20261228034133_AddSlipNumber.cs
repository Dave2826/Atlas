using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Atlas.Migrations
{
    /// <inheritdoc />
    public partial class AddSlipNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SlipNumber",
                table: "Layaways",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Los apartados que ya existian toman su numero en el orden en que se hicieron
            migrationBuilder.Sql(
                """
                UPDATE "Layaways" AS l SET "SlipNumber" = (o.n - 1) % 100 + 1
                FROM (SELECT "LayawayId", row_number() OVER (ORDER BY "LayawayId") AS n FROM "Layaways") AS o
                WHERE o."LayawayId" = l."LayawayId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SlipNumber",
                table: "Layaways");
        }
    }
}
