-- Safe to run repeatedly on existing GuildHal databases.
IF COL_LENGTH('dbo.Users', 'MutedUntil') IS NULL
    ALTER TABLE dbo.Users ADD MutedUntil DATETIME2 NULL;
IF COL_LENGTH('dbo.Users', 'PasswordChangedAt') IS NULL
    ALTER TABLE dbo.Users ADD PasswordChangedAt DATETIME2 NULL;
IF OBJECT_ID('dbo.SecurityAudit', 'U') IS NULL
    CREATE TABLE dbo.SecurityAudit (Id INT IDENTITY PRIMARY KEY, ActorId INT NOT NULL, Action NVARCHAR(80) NOT NULL, Target NVARCHAR(200) NULL, CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME());
IF OBJECT_ID('dbo.LoginAttempts', 'U') IS NULL
    CREATE TABLE dbo.LoginAttempts (Id BIGINT IDENTITY PRIMARY KEY, IdentityKey VARCHAR(128) NOT NULL, CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.LoginAttempts') AND name='IX_LoginAttempts_Key_Time')
    CREATE INDEX IX_LoginAttempts_Key_Time ON dbo.LoginAttempts(IdentityKey, CreatedAt);
IF OBJECT_ID('dbo.PasswordResetTokens', 'U') IS NULL
    CREATE TABLE dbo.PasswordResetTokens (TokenHash VARCHAR(64) PRIMARY KEY, UserId INT NOT NULL REFERENCES dbo.Users(Id), ExpiresAt DATETIME2 NOT NULL, UsedAt DATETIME2 NULL);
