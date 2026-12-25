using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebsiteTmdt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAddressDetail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AddressDetail",
                table: "Orders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressDetail",
                table: "CustomerAddresses",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AddressDetail",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "AddressDetail",
                table: "CustomerAddresses");
        }
    }
}
