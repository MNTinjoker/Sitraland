using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SitraLand_Api.Migrations
{
    /// <inheritdoc />
    public partial class ChangedRoleId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Earlier migrations inserted the same logical roles with different
            // IDs. Normalize them to the IDs in RoleConfiguration while keeping
            // existing user-role assignments and role claims intact.
            migrationBuilder.Sql("""
                DECLARE @OldUserRoleId nvarchar(450);
                SELECT TOP (1) @OldUserRoleId = Id
                FROM dbo.AspNetRoles
                WHERE NormalizedName = N'USER' AND Id <> N'1';

                IF @OldUserRoleId IS NOT NULL
                BEGIN
                    UPDATE dbo.AspNetRoles
                    SET Name = N'__MIGRATING_USER__', NormalizedName = N'__MIGRATING_USER__'
                    WHERE Id = @OldUserRoleId;

                    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Id = N'1')
                        INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
                        VALUES (N'1', N'User', N'USER', CONVERT(nvarchar(36), NEWID()));

                    UPDATE dbo.AspNetUserRoles SET RoleId = N'1' WHERE RoleId = @OldUserRoleId;
                    UPDATE dbo.AspNetRoleClaims SET RoleId = N'1' WHERE RoleId = @OldUserRoleId;
                    DELETE FROM dbo.AspNetRoles WHERE Id = @OldUserRoleId;
                END
                ELSE IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Id = N'1')
                BEGIN
                    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
                    VALUES (N'1', N'User', N'USER', CONVERT(nvarchar(36), NEWID()));
                END;

                DECLARE @OldAdminRoleId nvarchar(450);
                SELECT TOP (1) @OldAdminRoleId = Id
                FROM dbo.AspNetRoles
                WHERE NormalizedName = N'ADMIN' AND Id <> N'2';

                IF @OldAdminRoleId IS NOT NULL
                BEGIN
                    UPDATE dbo.AspNetRoles
                    SET Name = N'__MIGRATING_ADMIN__', NormalizedName = N'__MIGRATING_ADMIN__'
                    WHERE Id = @OldAdminRoleId;

                    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Id = N'2')
                        INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
                        VALUES (N'2', N'Admin', N'ADMIN', CONVERT(nvarchar(36), NEWID()));

                    UPDATE dbo.AspNetUserRoles SET RoleId = N'2' WHERE RoleId = @OldAdminRoleId;
                    UPDATE dbo.AspNetRoleClaims SET RoleId = N'2' WHERE RoleId = @OldAdminRoleId;
                    DELETE FROM dbo.AspNetRoles WHERE Id = @OldAdminRoleId;
                END
                ELSE IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Id = N'2')
                BEGIN
                    INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
                    VALUES (N'2', N'Admin', N'ADMIN', CONVERT(nvarchar(36), NEWID()));
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Restore the role IDs introduced by Added-CategoryIdToProducts.
            migrationBuilder.Sql("""
                DECLARE @OldUserRoleId nvarchar(450) = N'1';
                IF EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Id = @OldUserRoleId)
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Id = N'c861890b-abbe-4c31-b543-5ce5350312a6')
                    BEGIN
                        UPDATE dbo.AspNetRoles
                        SET Name = N'__MIGRATING_USER__', NormalizedName = N'__MIGRATING_USER__'
                        WHERE Id = @OldUserRoleId;

                        INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
                        VALUES (N'c861890b-abbe-4c31-b543-5ce5350312a6', N'User', N'USER', CONVERT(nvarchar(36), NEWID()));

                        UPDATE dbo.AspNetUserRoles SET RoleId = N'c861890b-abbe-4c31-b543-5ce5350312a6' WHERE RoleId = @OldUserRoleId;
                        UPDATE dbo.AspNetRoleClaims SET RoleId = N'c861890b-abbe-4c31-b543-5ce5350312a6' WHERE RoleId = @OldUserRoleId;
                        DELETE FROM dbo.AspNetRoles WHERE Id = @OldUserRoleId;
                    END
                END;

                DECLARE @OldAdminRoleId nvarchar(450) = N'2';
                IF EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Id = @OldAdminRoleId)
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE Id = N'c08531dd-bf00-43cc-825b-b67a5585b8f9')
                    BEGIN
                        UPDATE dbo.AspNetRoles
                        SET Name = N'__MIGRATING_ADMIN__', NormalizedName = N'__MIGRATING_ADMIN__'
                        WHERE Id = @OldAdminRoleId;

                        INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
                        VALUES (N'c08531dd-bf00-43cc-825b-b67a5585b8f9', N'Admin', N'ADMIN', CONVERT(nvarchar(36), NEWID()));

                        UPDATE dbo.AspNetUserRoles SET RoleId = N'c08531dd-bf00-43cc-825b-b67a5585b8f9' WHERE RoleId = @OldAdminRoleId;
                        UPDATE dbo.AspNetRoleClaims SET RoleId = N'c08531dd-bf00-43cc-825b-b67a5585b8f9' WHERE RoleId = @OldAdminRoleId;
                        DELETE FROM dbo.AspNetRoles WHERE Id = @OldAdminRoleId;
                    END
                END;
                """);
        }
    }
}
