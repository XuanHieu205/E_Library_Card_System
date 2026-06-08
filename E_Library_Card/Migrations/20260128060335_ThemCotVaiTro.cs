using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Library_Card.Migrations
{
    /// <inheritdoc />
    public partial class ThemCotVaiTro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "VaiTro",
                table: "SinhViens",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "VaiTro",
                table: "SinhViens");
        }
    }
}
