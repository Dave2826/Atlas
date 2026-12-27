using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Atlas.Migrations
{
    /// <inheritdoc />
    public partial class AddExpensesAndDepositMethod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Expenses_CashSessions_CashSessionId",
                table: "Expenses");

            migrationBuilder.AddColumn<int>(
                name: "DepositMethod",
                table: "Vouchers",
                type: "integer",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "CashSessionId",
                table: "Expenses",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelledAt",
                table: "Expenses",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Expenses",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateOnly>(
                name: "Day",
                table: "Expenses",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            // Las salidas de caja que ya existian toman la fecha de cuando se anotaron
            migrationBuilder.Sql("""
                UPDATE "Expenses" SET "Category" = 'Otros',
                    "Day" = ("CreatedAt" AT TIME ZONE 'America/Mexico_City')::date;
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_Expenses_CashSessions_CashSessionId",
                table: "Expenses",
                column: "CashSessionId",
                principalTable: "CashSessions",
                principalColumn: "CashSessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Expenses_CashSessions_CashSessionId",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "DepositMethod",
                table: "Vouchers");

            migrationBuilder.DropColumn(
                name: "CancelledAt",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "Day",
                table: "Expenses");

            migrationBuilder.AlterColumn<int>(
                name: "CashSessionId",
                table: "Expenses",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Expenses_CashSessions_CashSessionId",
                table: "Expenses",
                column: "CashSessionId",
                principalTable: "CashSessions",
                principalColumn: "CashSessionId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
