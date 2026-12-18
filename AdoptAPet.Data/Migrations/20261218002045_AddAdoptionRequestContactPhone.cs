using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdoptAPet.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAdoptionRequestContactPhone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContactPhoneNumber",
                table: "AdoptionRequests",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContactPhoneNumber",
                table: "AdoptionRequests");
        }
    }
}
