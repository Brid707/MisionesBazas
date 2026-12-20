-- =========================================================================================
-- TrickTakingMissions - Migration 005: Mission Completion Experience
-- Creates dbo.MissionExperienceGrant and dbo.usp_Experience_GrantMissionReward.
-- Guarantees idempotency per (MatchId, MissionNumber, IdUser) and validates active accounts.
-- =========================================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

USE [TrickTakingMissionsBD];
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.MissionExperienceGrant', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.[MissionExperienceGrant] (
            [MatchId]       UNIQUEIDENTIFIER NOT NULL,
            [MissionNumber] TINYINT          NOT NULL,
            [IdUser]        INT              NOT NULL,
            [XPGranted]     INT              NOT NULL,
            [GrantedAt]     DATETIME2(0)     NOT NULL
                CONSTRAINT [DF_MissionExperienceGrant_GrantedAt] DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT [PK_MissionExperienceGrant] PRIMARY KEY ([MatchId], [MissionNumber], [IdUser]),
            CONSTRAINT [FK_MissionExperienceGrant_User] FOREIGN KEY ([IdUser]) REFERENCES dbo.[User] ([IdUser]),
            CONSTRAINT [CK_MissionExperienceGrant_MissionNumber] CHECK ([MissionNumber] BETWEEN 1 AND 50),
            CONSTRAINT [CK_MissionExperienceGrant_XPGranted] CHECK ([XPGranted] > 0)
        );
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

CREATE OR ALTER PROCEDURE dbo.[usp_Experience_GrantMissionReward]
    @MatchId       UNIQUEIDENTIFIER,
    @MissionNumber TINYINT,
    @IdUser        INT,
    @MissionXp     INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @MatchId IS NULL
        THROW 51110, 'Match identifier is required.', 1;
    IF @MissionNumber IS NULL OR @MissionNumber < 1 OR @MissionNumber > 50
        THROW 51111, 'Mission number must be between 1 and 50.', 1;
    IF @IdUser IS NULL OR @IdUser <= 0
        THROW 51112, 'User identifier must reference a registered user.', 1;
    IF @MissionXp IS NULL OR @MissionXp <= 0
        THROW 51113, 'Mission experience reward must be positive.', 1;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @UserStatus TINYINT;
        SELECT @UserStatus = u.[Status]
        FROM dbo.[User] u WITH (HOLDLOCK)
        WHERE u.[IdUser] = @IdUser;

        IF @UserStatus IS NULL OR @UserStatus <> 1
        BEGIN
            COMMIT TRANSACTION;
            RETURN;
        END;

        DECLARE @LockedTotalXp BIGINT;
        SELECT @LockedTotalXp = e.[TotalXP]
        FROM dbo.[Experience] e WITH (UPDLOCK, HOLDLOCK)
        WHERE e.[IdUser] = @IdUser;

        IF @LockedTotalXp IS NULL
            THROW 51114, 'Participant experience record is missing.', 1;

        IF EXISTS (
            SELECT 1
            FROM dbo.[MissionExperienceGrant] WITH (UPDLOCK, HOLDLOCK)
            WHERE [MatchId] = @MatchId
              AND [MissionNumber] = @MissionNumber
              AND [IdUser] = @IdUser
        )
        BEGIN
            COMMIT TRANSACTION;
            RETURN;
        END;

        IF @LockedTotalXp > CONVERT(BIGINT, 9223372036854775807) - @MissionXp
            THROW 51115, 'Experience total would exceed the supported range.', 1;

        DECLARE @CurrentUtcTimestamp DATETIME2(0) = SYSUTCDATETIME();

        INSERT INTO dbo.[MissionExperienceGrant] ([MatchId], [MissionNumber], [IdUser], [XPGranted], [GrantedAt])
        VALUES (@MatchId, @MissionNumber, @IdUser, @MissionXp, @CurrentUtcTimestamp);

        UPDATE dbo.[Experience]
        SET [TotalXP] = [TotalXP] + CONVERT(BIGINT, @MissionXp),
            [UpdatedAt] = @CurrentUtcTimestamp
        WHERE [IdUser] = @IdUser;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO
