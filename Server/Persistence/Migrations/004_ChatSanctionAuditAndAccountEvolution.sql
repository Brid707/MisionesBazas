-- =========================================================================================
-- TrickTakingMissions - Migración 004: Nuevas Capacidades y Conformidad con Estándar v2.4
-- Crea ChatSanctionAudit, AccountVerificationCode, reemplaza el índice de email,
-- unifica los triggers de usuario y crea el procedimiento de leaderboard.
-- Script idempotente con SET XACT_ABORT ON y bloque TRY/CATCH con rollback.
-- =========================================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

USE [TrickTakingMissionsBD];
GO

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Tabla de auditoría para mensajes de chat sancionados (solo con infracción o sanción)
    IF OBJECT_ID(N'dbo.ChatSanctionAudit', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.[ChatSanctionAudit] (
            [IdChatSanctionAudit]       INT            IDENTITY(1,1) NOT NULL,
            [AccountUserId]             INT            NOT NULL,
            [ChatMessageSubmissionId]   UNIQUEIDENTIFIER NOT NULL,
            [OffendingMessageText]      NVARCHAR(500)  NOT NULL,
            [InfractionCategory]        TINYINT        NOT NULL,
            [AssignedPoints]            INT            NOT NULL,
            [SanctionType]              TINYINT        NOT NULL,
            [CreatedAt]                 DATETIME2(0)   NOT NULL
                CONSTRAINT [DF_ChatSanctionAudit_CreatedAt] DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT [PK_ChatSanctionAudit]
                PRIMARY KEY ([IdChatSanctionAudit]),
            CONSTRAINT [UQ_ChatSanctionAudit_Submission]
                UNIQUE ([AccountUserId], [ChatMessageSubmissionId]),
            CONSTRAINT [FK_ChatSanctionAudit_User]
                FOREIGN KEY ([AccountUserId]) REFERENCES dbo.[User] ([IdUser]),
            CONSTRAINT [FK_ChatSanctionAudit_ChatModerationSubmission]
                FOREIGN KEY ([AccountUserId], [ChatMessageSubmissionId])
                REFERENCES dbo.[ChatModerationSubmission] ([AccountUserId], [ChatMessageSubmissionId]),
            -- InfractionCategory: 1 = Profanity, 2 = HateSpeech (categorías activas de ChatInfractionCategory)
            CONSTRAINT [CK_ChatSanctionAudit_InfractionCategory]
                CHECK ([InfractionCategory] IN (1, 2)),
            CONSTRAINT [CK_ChatSanctionAudit_AssignedPoints]
                CHECK ([AssignedPoints] > 0),
            -- SanctionType: 1 = PointsWarning, 2 = TemporaryBan, 3 = PermanentBan
            CONSTRAINT [CK_ChatSanctionAudit_SanctionType]
                CHECK ([SanctionType] BETWEEN 1 AND 3)
        );

        CREATE NONCLUSTERED INDEX [IX_ChatSanctionAudit_AccountUserId_CreatedAt]
            ON dbo.[ChatSanctionAudit] ([AccountUserId], [CreatedAt] DESC);
    END;

    -- 2. Tabla de códigos de verificación para recuperación de contraseña (CU-03) y registro (CU-01)
    IF OBJECT_ID(N'dbo.AccountVerificationCode', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.[AccountVerificationCode] (
            [IdAccountVerificationCode] INT           IDENTITY(1,1) NOT NULL,
            [IdUser]                    INT           NULL,
            [Email]                     NVARCHAR(150) NOT NULL,
            [CodeHash]                  NVARCHAR(255) NOT NULL,
            [Purpose]                   TINYINT       NOT NULL,
            [ExpiresAt]                 DATETIME2(0)  NOT NULL,
            [IsUsed]                    BIT           NOT NULL
                CONSTRAINT [DF_AccountVerificationCode_IsUsed]         DEFAULT (0),
            [AttemptsCount]             TINYINT       NOT NULL
                CONSTRAINT [DF_AccountVerificationCode_AttemptsCount]  DEFAULT (0),
            [CreatedAt]                 DATETIME2(0)  NOT NULL
                CONSTRAINT [DF_AccountVerificationCode_CreatedAt]      DEFAULT (SYSUTCDATETIME()),
            [UpdatedAt]                 DATETIME2(0)  NULL,
            CONSTRAINT [PK_AccountVerificationCode]
                PRIMARY KEY ([IdAccountVerificationCode]),
            CONSTRAINT [FK_AccountVerificationCode_User]
                FOREIGN KEY ([IdUser]) REFERENCES dbo.[User] ([IdUser]),
            -- Purpose: 1 = RegistrationVerification, 2 = PasswordRecovery
            CONSTRAINT [CK_AccountVerificationCode_Purpose]
                CHECK ([Purpose] IN (1, 2)),
            CONSTRAINT [CK_AccountVerificationCode_AttemptsCount]
                CHECK ([AttemptsCount] >= 0),
            CONSTRAINT [CK_AccountVerificationCode_ExpiresAt]
                CHECK ([ExpiresAt] > [CreatedAt]),
            CONSTRAINT [CK_AccountVerificationCode_UpdatedAt]
                CHECK ([UpdatedAt] IS NULL OR [UpdatedAt] >= [CreatedAt])
        );

        CREATE NONCLUSTERED INDEX [IX_AccountVerificationCode_Email_Purpose]
            ON dbo.[AccountVerificationCode] ([Email], [Purpose], [IsUsed])
            INCLUDE ([ExpiresAt], [AttemptsCount]);
    END;

    -- 3. Reemplazar el índice único de correo para permitir reutilización tras baja lógica (Status = 2)
    IF EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE [name] = N'UX_User_Email'
          AND [object_id] = OBJECT_ID(N'dbo.User')
    )
    BEGIN
        DROP INDEX [UX_User_Email] ON dbo.[User];
    END;

    IF NOT EXISTS (
        SELECT 1
        FROM sys.indexes
        WHERE [name] = N'IX_User_ActiveEmail'
          AND [object_id] = OBJECT_ID(N'dbo.User')
    )
    BEGIN
        CREATE UNIQUE NONCLUSTERED INDEX [IX_User_ActiveEmail]
            ON dbo.[User] ([Email])
            WHERE [Email] IS NOT NULL AND [Status] = 1;
    END;

    -- 4. Retirar los triggers legacy antes de crear el trigger unificado
    IF OBJECT_ID(N'dbo.TR_User_CreateExperience', N'TR') IS NOT NULL
        DROP TRIGGER dbo.[TR_User_CreateExperience];

    IF OBJECT_ID(N'dbo.TR_User_CreateProfile', N'TR') IS NOT NULL
        DROP TRIGGER dbo.[TR_User_CreateProfile];

    -- 5. Backfill defensivo: garantizar que todos los usuarios existentes tengan Experience y PlayerProfile
    INSERT INTO dbo.[Experience] ([IdUser], [TotalXP], [UpdatedAt])
    SELECT u.[IdUser], 0, NULL
    FROM dbo.[User] u
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.[Experience] e WHERE e.[IdUser] = u.[IdUser]
    );

    INSERT INTO dbo.[PlayerProfile] ([IdUser], [DisplayName], [AvatarPath], [Biography], [CreatedAt], [UpdatedAt])
    SELECT u.[IdUser], u.[Username], NULL, NULL, u.[CreatedAt], NULL
    FROM dbo.[User] u
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.[PlayerProfile] p WHERE p.[IdUser] = u.[IdUser]
    );

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

-- 6. Trigger unificado conforme a Regla 13.5.2 del Estándar v2.4
--    (CREATE OR ALTER fuera de la transacción, ya que DDL de triggers no es transaccional en SQL Server)
CREATE OR ALTER TRIGGER dbo.[trg_User_AfterInsert]
ON dbo.[User]
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.[Experience] ([IdUser], [TotalXP], [UpdatedAt])
    SELECT i.[IdUser], 0, NULL
    FROM inserted i
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.[Experience] e WHERE e.[IdUser] = i.[IdUser]
    );

    INSERT INTO dbo.[PlayerProfile] ([IdUser], [DisplayName], [AvatarPath], [Biography], [CreatedAt], [UpdatedAt])
    SELECT i.[IdUser], i.[Username], NULL, NULL, i.[CreatedAt], NULL
    FROM inserted i
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.[PlayerProfile] p WHERE p.[IdUser] = i.[IdUser]
    );
END;
GO

-- 7. Procedimiento de leaderboard por nivel (reemplaza TVF NivelesJugadores)
--    Nivel = TotalXP / 2000 + 1  |  XpInLevel = TotalXP % 2000  |  RemainingXp = 2000 - (TotalXP % 2000)
CREATE OR ALTER PROCEDURE dbo.[usp_Experience_GetLeaderboard]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (100)
        u.[IdUser],
        u.[Username],
        e.[TotalXP],
        (e.[TotalXP] / 2000) + 1              AS [Level],
        e.[TotalXP] % 2000                    AS [XpInLevel],
        2000 - (e.[TotalXP] % 2000)           AS [RemainingXp]
    FROM dbo.[User]        u
    INNER JOIN dbo.[Experience] e ON e.[IdUser] = u.[IdUser]
    WHERE u.[Status] = 1
    ORDER BY e.[TotalXP] DESC;
END;
GO
