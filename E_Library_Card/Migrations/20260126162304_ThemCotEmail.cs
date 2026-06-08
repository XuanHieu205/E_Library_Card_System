
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Library_Card.Migrations
{
    /// <inheritdoc />
    public partial class ThemCotEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "SinhViens",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Email",
                table: "SinhViens");
        }
    }
}
