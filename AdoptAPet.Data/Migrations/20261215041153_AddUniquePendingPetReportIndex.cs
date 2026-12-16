using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdoptAPet.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUniquePendingPetReportIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PetReports_ReporterId_PetId",
                table: "PetReports");

            migrationBuilder.CreateIndex(
                name: "IX_PetReports_ReporterId_PetId",
                table: "PetReports",
                columns: new[] { "ReporterId", "PetId" },
                unique: true,
                filter: "[Status] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PetReports_ReporterId_PetId",
                table: "PetReports");

            migrationBuilder.CreateIndex(
                name: "IX_PetReports_ReporterId_PetId",
                table: "PetReports",
                columns: new[] { "ReporterId", "PetId" });
        }
    }
}
