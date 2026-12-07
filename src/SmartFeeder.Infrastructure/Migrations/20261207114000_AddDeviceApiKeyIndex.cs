using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFeeder.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261207114000_AddDeviceApiKeyIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "ApiKeyHash",
            table: "Devices",
            type: "character varying(64)",
            maxLength: 64,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "text");

        migrationBuilder.CreateIndex(
            name: "IX_Devices_ApiKeyHash",
            table: "Devices",
            column: "ApiKeyHash",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Devices_ApiKeyHash",
            table: "Devices");

        migrationBuilder.AlterColumn<string>(
            name: "ApiKeyHash",
            table: "Devices",
            type: "text",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(64)",
            oldMaxLength: 64);
    }
}
