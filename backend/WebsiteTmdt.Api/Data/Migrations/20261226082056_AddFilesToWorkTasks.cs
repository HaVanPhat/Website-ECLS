using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebsiteTmdt.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFilesToWorkTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AttachmentName",
                table: "WorkTasks",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentStoredName",
                table: "WorkTasks",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReportName",
                table: "WorkTasks",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReportStoredName",
                table: "WorkTasks",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttachmentName",
                table: "WorkTasks");

            migrationBuilder.DropColumn(
                name: "AttachmentStoredName",
                table: "WorkTasks");

            migrationBuilder.DropColumn(
                name: "ReportName",
                table: "WorkTasks");

            migrationBuilder.DropColumn(
                name: "ReportStoredName",
                table: "WorkTasks");
        }
    }
}
