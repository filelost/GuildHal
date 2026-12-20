IF DB_ID(N'GuildHal') IS NULL
    THROW 50000, 'GuildHal database does not exist. Run CreateDatabase.sql first.', 1;
GO
USE [GuildHal];
GO
DECLARE @AdminEmail VARCHAR(254) = 'CHANGE-ME@example.com';
IF @AdminEmail = 'CHANGE-ME@example.com'
    THROW 50001, 'Edit @AdminEmail to the existing account email before running this script.', 1;
DECLARE @AdminRoleId INT = (SELECT Id FROM dbo.Roles WHERE Name = 'Admin');
IF @AdminRoleId IS NULL THROW 50002, 'Admin role is missing. Run CreateDatabase.sql first.', 1;
IF (SELECT COUNT(*) FROM dbo.Users WHERE Email = @AdminEmail) <> 1
    THROW 50003, 'The email must match exactly one existing user account.', 1;
UPDATE dbo.Users SET Role = 'Admin', RoleId = @AdminRoleId, Status = 'Active', BannedUntil = NULL
WHERE Email = @AdminEmail;
PRINT 'The selected account is now an active Admin.';
