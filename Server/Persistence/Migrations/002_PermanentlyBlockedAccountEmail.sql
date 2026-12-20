SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.PermanentlyBlockedAccountEmail', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[PermanentlyBlockedAccountEmail]
    (
        [IdPermanentlyBlockedAccountEmail] INT IDENTITY(1,1) NOT NULL,
        [NormalizedAccountEmailDigest] BINARY(32) NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL
            CONSTRAINT [DF_PermanentlyBlockedAccountEmail_CreatedAt] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_PermanentlyBlockedAccountEmail] PRIMARY KEY ([IdPermanentlyBlockedAccountEmail]),
        CONSTRAINT [UQ_PermanentlyBlockedAccountEmail_Digest] UNIQUE ([NormalizedAccountEmailDigest])
    );
END;
-- Preserve restrictions for accounts sanctioned before this migration.
INSERT INTO dbo.[PermanentlyBlockedAccountEmail] ([NormalizedAccountEmailDigest])
SELECT DISTINCT HASHBYTES('SHA2_256', CONVERT(NVARCHAR(320), UPPER(LTRIM(RTRIM(u.[Email])))))
FROM dbo.[User] u
INNER JOIN dbo.[ChatModerationAccount] m ON m.[IdUser] = u.[IdUser]
WHERE m.[IsChatAccountPermanentlyBanned] = 1 AND u.[Email] IS NOT NULL
AND NOT EXISTS
(
    SELECT 1 FROM dbo.[PermanentlyBlockedAccountEmail] b
    WHERE b.[NormalizedAccountEmailDigest] =
        HASHBYTES('SHA2_256', CONVERT(NVARCHAR(320), UPPER(LTRIM(RTRIM(u.[Email])))))
);
COMMIT;
