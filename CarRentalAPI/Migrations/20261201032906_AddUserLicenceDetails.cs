using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRentalAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddUserLicenceDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LicenceNumber", table: "Users", type: "text", nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "LicenceClass", table: "Users", type: "text", nullable: true);
            migrationBuilder.AddColumn<DateOnly>(
                name: "LicenceExpiry", table: "Users", type: "date", nullable: true);
            migrationBuilder.AddColumn<bool>(
                name: "LicenceVerified", table: "Users", type: "boolean", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<DateTime>(
                name: "LicenceVerifiedAt", table: "Users", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<int>(
                name: "LicenceVerifiedBy", table: "Users", type: "integer", nullable: true);
            migrationBuilder.CreateIndex(
                name: "IX_Users_LicenceVerifiedBy", table: "Users", column: "LicenceVerifiedBy");
            migrationBuilder.AddForeignKey(
                name: "FK_Users_Users_LicenceVerifiedBy", table: "Users", column: "LicenceVerifiedBy",
                principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Users_Users_LicenceVerifiedBy", table: "Users");
            migrationBuilder.DropIndex(name: "IX_Users_LicenceVerifiedBy", table: "Users");
            migrationBuilder.DropColumn(name: "LicenceNumber", table: "Users");
            migrationBuilder.DropColumn(name: "LicenceClass", table: "Users");
            migrationBuilder.DropColumn(name: "LicenceExpiry", table: "Users");
            migrationBuilder.DropColumn(name: "LicenceVerified", table: "Users");
            migrationBuilder.DropColumn(name: "LicenceVerifiedAt", table: "Users");
            migrationBuilder.DropColumn(name: "LicenceVerifiedBy", table: "Users");
        }
    }
}
