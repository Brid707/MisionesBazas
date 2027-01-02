-- =========================================================================================
-- TrickTakingMissions - Migration 006: Equipped Card Skin
-- Adds dbo.PlayerProfile.EquippedCardSkinId. Existing accounts keep the default skin (0).
-- Run it before starting the server version that reads this column.
-- =========================================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

USE [TrickTakingMissionsBD];
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'dbo.PlayerProfile', N'EquippedCardSkinId') IS NULL
    BEGIN
        ALTER TABLE dbo.[PlayerProfile] ADD [EquippedCardSkinId] TINYINT NOT NULL
            CONSTRAINT [DF_PlayerProfile_EquippedCardSkinId] DEFAULT (0) WITH VALUES;
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
