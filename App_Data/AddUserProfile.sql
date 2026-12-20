-- Safe to run repeatedly against an existing GuildHal database.
IF COL_LENGTH(N'dbo.Users', N'AvatarUrl') IS NULL ALTER TABLE dbo.Users ADD AvatarUrl NVARCHAR(500) NULL;
IF COL_LENGTH(N'dbo.Users', N'CoverUrl') IS NULL ALTER TABLE dbo.Users ADD CoverUrl NVARCHAR(500) NULL;
IF COL_LENGTH(N'dbo.Users', N'Bio') IS NULL ALTER TABLE dbo.Users ADD Bio NVARCHAR(300) NULL;
GO
