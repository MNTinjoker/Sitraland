using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SitraLand_Api.Migrations
{
    /// <inheritdoc />
    public partial class ChangesForUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The preceding Added-CategoryIdToProducts migration already seeds
            // the User and Admin roles. Inserting a second pair here violates
            // the unique RoleNameIndex on a clean database.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // This migration no longer owns role seed rows; the preceding
            // migration remains responsible for creating them.
        }
    }
}
