using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace E_Library_Card.Migrations
{
    /// <inheritdoc />
    public partial class AddSecretKeyToSinhVien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SecretKey",
                table: "SinhViens",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SecretKey",
                table: "SinhViens");
        }
    }
}
