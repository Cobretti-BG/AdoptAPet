using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AdoptAPet.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUniquePendingAdoptionRequestIndex : Migration
    {
        /// <inheritdoc />

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
        IF EXISTS (
            SELECT 1
            FROM sys.indexes
            WHERE object_id = OBJECT_ID(N'dbo.AdoptionRequests')
              AND name = N'IX_AdoptionRequests_PetId_ApplicantId'
        )
        BEGIN
            -- The required index already exists.
            -- No schema change is necessary.
            PRINT 'Pending adoption request index already exists.';
        END
        ELSE
        BEGIN
            IF EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE object_id = OBJECT_ID(N'dbo.AdoptionRequests')
                  AND name = N'IX_AdoptionRequests_PetId'
            )
            BEGIN
                DROP INDEX [IX_AdoptionRequests_PetId]
                ON [dbo].[AdoptionRequests];
            END;

            CREATE UNIQUE INDEX
                [IX_AdoptionRequests_PetId_ApplicantId]
            ON [dbo].[AdoptionRequests]
                ([PetId], [ApplicantId])
            WHERE [Status] = 0;
        END;
        """);
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AdoptionRequests_PetId_ApplicantId",
                table: "AdoptionRequests");

            migrationBuilder.CreateIndex(
                name: "IX_AdoptionRequests_PetId",
                table: "AdoptionRequests",
                column: "PetId");
        }
    }
}
