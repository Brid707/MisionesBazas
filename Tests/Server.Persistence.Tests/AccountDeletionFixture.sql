-- Isolated test schema only. Never run against the application database.
CREATE TABLE dbo.[User](IdUser int NOT NULL PRIMARY KEY, Username nvarchar(50) NOT NULL UNIQUE,
 Email nvarchar(150) NULL, PasswordHash nvarchar(64) NULL, Status tinyint NOT NULL,
 CreatedAt datetime2 NOT NULL, LastLoginAt datetime2 NULL, IsEmailVerified bit NOT NULL);
CREATE TABLE dbo.PlayerProfile(IdUser int NOT NULL PRIMARY KEY REFERENCES dbo.[User](IdUser),
 DisplayName nvarchar(80) NOT NULL, AvatarPath nvarchar(255) NULL, Biography nvarchar(300) NULL,
 CreatedAt datetime2 NOT NULL, UpdatedAt datetime2 NULL);
CREATE TABLE dbo.Friendship(IdUserLow int NOT NULL REFERENCES dbo.[User](IdUser),
 IdUserHigh int NOT NULL REFERENCES dbo.[User](IdUser), RequestedByLow bit NOT NULL,
 Status tinyint NOT NULL, RequestedAt datetime2 NOT NULL, RespondedAt datetime2 NULL,
 PRIMARY KEY(IdUserLow,IdUserHigh));
CREATE TABLE dbo.PlayerBlock(IdBlockerUser int NOT NULL REFERENCES dbo.[User](IdUser),
 IdBlockedUser int NOT NULL REFERENCES dbo.[User](IdUser), CreatedAt datetime2 NOT NULL,
 PRIMARY KEY(IdBlockerUser,IdBlockedUser));
CREATE TABLE dbo.Experience(IdUser int NOT NULL PRIMARY KEY REFERENCES dbo.[User](IdUser),
 TotalXP bigint NOT NULL, UpdatedAt datetime2 NULL);
CREATE TABLE dbo.TechnicalHistory(IdUser int NOT NULL REFERENCES dbo.[User](IdUser), EventCode int NOT NULL,
 PRIMARY KEY(IdUser,EventCode));
-- Legacy optional table: production uses process-local challenges, not this old storage.
CREATE TABLE dbo.AccountVerificationCode(IdAccountVerificationCode int IDENTITY(1,1) NOT NULL PRIMARY KEY,
 IdUser int NULL REFERENCES dbo.[User](IdUser),
 Email nvarchar(150) NOT NULL, CodeHash nvarchar(255) NOT NULL);
