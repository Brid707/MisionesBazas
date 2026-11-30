-- REVIEW BEFORE RUNNING AGAINST THE AUTHORIZED SERVER DATABASE.
-- Existing accounts retain access; only future registrations start pending verification.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH(N'dbo.User', N'IsEmailVerified') IS NULL
BEGIN
    ALTER TABLE dbo.[User] ADD IsEmailVerified bit NOT NULL
        CONSTRAINT DF_User_IsEmailVerified_Legacy DEFAULT(1) WITH VALUES;
    ALTER TABLE dbo.[User] DROP CONSTRAINT DF_User_IsEmailVerified_Legacy;
    ALTER TABLE dbo.[User] ADD CONSTRAINT DF_User_IsEmailVerified DEFAULT(0) FOR IsEmailVerified;
END;
COMMIT;
-- Codes, attempts, resend limits and reset authorizations exist only in server memory.
-- No existing account, password hash or unrelated table is rewritten or deleted.
