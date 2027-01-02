-- =========================================================================================
-- TrickTakingMissions - Configuración y Carga Inicial de Base de Datos
-- Motor: Microsoft SQL Server (localhost / .\SQLEXPRESS)
-- =========================================================================================
-- NOTA PREVIA IMPORTANTE:
-- SQL Server debe tener habilitada la 'Autenticación en modo mixto' (SQL Server y Windows).
-- Si aún no la tienes activa:
--   1. En SSMS haz clic derecho sobre la instancia -> Propiedades -> Seguridad.
--   2. Selecciona 'Modo de autenticación de SQL Server y de Windows'.
--   3. Haz clic derecho sobre el servidor y selecciona 'Reiniciar'.
-- PROVISIÓN SEGURA DE CREDENCIALES (Regla 6.4 — SQLCMD):
--   Ejecutar pasando la variable TrickTakingMissionsDbPassword externamente:
--   sqlcmd -S <Instancia> -v TrickTakingMissionsDbPassword="<PasswordLocal>" -i SetupDatabase.sql
--   Configurar el mismo valor en los archivos locales ignorados ConnectionStrings.local.config.
-- =========================================================================================

USE [master];
GO

-- 1. Crear o actualizar inicio de sesión (Login)
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'TrickTakingMissionsUser')
BEGIN
    CREATE LOGIN [TrickTakingMissionsUser]
    WITH PASSWORD = N'$(TrickTakingMissionsDbPassword)',
         DEFAULT_DATABASE = [master],
         CHECK_EXPIRATION = OFF,
         CHECK_POLICY = OFF;
END
ELSE
BEGIN
    ALTER LOGIN [TrickTakingMissionsUser]
    WITH PASSWORD = N'$(TrickTakingMissionsDbPassword)',
         CHECK_EXPIRATION = OFF,
         CHECK_POLICY = OFF;
END
GO

-- 2. Crear la base de datos si no existe
IF DB_ID(N'TrickTakingMissionsBD') IS NULL
BEGIN
    CREATE DATABASE [TrickTakingMissionsBD];
END
GO

USE [TrickTakingMissionsBD];
GO

-- 3. Crear el usuario de BD y asignarle rol db_owner
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'TrickTakingMissionsUser')
BEGIN
    CREATE USER [TrickTakingMissionsUser] FOR LOGIN [TrickTakingMissionsUser];
END
GO
ALTER ROLE [db_owner] ADD MEMBER [TrickTakingMissionsUser];
GO

-- =========================================================
-- 4. Creación de tablas base
-- =========================================================
USE [TrickTakingMissionsBD];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
GO

-- Ejecutar en base nueva. No elimina ni modifica tablas existentes.
BEGIN TRANSACTION;

CREATE TABLE dbo.[User] (
    [IdUser]       INT            IDENTITY(1,1) NOT NULL,
    [Username]     NVARCHAR(50)   NOT NULL,
    [Email]        NVARCHAR(150)  NULL,
    [PasswordHash] NVARCHAR(255)  NULL,
    [Status]       TINYINT        NOT NULL CONSTRAINT [DF_User_Status]    DEFAULT (1),
    [CreatedAt]    DATETIME2(0)   NOT NULL CONSTRAINT [DF_User_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAt]    DATETIME2(0)   NULL,
    [LastLoginAt]  DATETIME2(0)   NULL,
    CONSTRAINT [PK_User_0]  PRIMARY KEY ([IdUser]),
    CONSTRAINT [UQ_User_1]  UNIQUE ([Username]),
    CONSTRAINT [CK_User_0]  CHECK ([Status] BETWEEN 1 AND 3),
    CONSTRAINT [CK_User_1]  CHECK ([LastLoginAt] IS NULL OR ([CreatedAt] IS NOT NULL AND [LastLoginAt] >= [CreatedAt])),
    CONSTRAINT [CK_User_2]  CHECK (
        ([Email] IS NULL AND [PasswordHash] IS NULL) OR ([Email] IS NOT NULL AND [PasswordHash] IS NOT NULL)
    ),
    CONSTRAINT [CK_User_UpdatedAt] CHECK ([UpdatedAt] IS NULL OR [UpdatedAt] >= [CreatedAt])
);

CREATE TABLE dbo.[PlayerProfile] (
    [IdUser]      INT            NOT NULL,
    [DisplayName] NVARCHAR(80)   NOT NULL,
    [AvatarPath]  NVARCHAR(255)  NULL,
    [Biography]   NVARCHAR(300)  NULL,
    [CreatedAt]   DATETIME2(0)   NOT NULL CONSTRAINT [DF_PlayerProfile_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAt]   DATETIME2(0)   NULL,
    [EquippedCardSkinId] TINYINT NOT NULL CONSTRAINT [DF_PlayerProfile_EquippedCardSkinId] DEFAULT (0),
    CONSTRAINT [PK_PlayerProfile_0] PRIMARY KEY ([IdUser]),
    CONSTRAINT [CK_PlayerProfile_0] CHECK (
        [UpdatedAt] IS NULL OR ([CreatedAt] IS NOT NULL AND [UpdatedAt] >= [CreatedAt])
    )
);

CREATE TABLE dbo.[Experience] (
    [IdUser]    INT          NOT NULL,
    [TotalXP]   BIGINT       NOT NULL CONSTRAINT [DF_Experience_TotalXP] DEFAULT (0),
    [CreatedAt] DATETIME2(0) NOT NULL CONSTRAINT [DF_Experience_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAt] DATETIME2(0) NULL,
    CONSTRAINT [PK_Experience_0] PRIMARY KEY ([IdUser]),
    CONSTRAINT [CK_Experience_0] CHECK ([TotalXP] >= 0),
    CONSTRAINT [CK_Experience_UpdatedAt] CHECK ([UpdatedAt] IS NULL OR [UpdatedAt] >= [CreatedAt])
);

CREATE TABLE dbo.[Friendship] (
    [IdUserLow]        INT          NOT NULL,
    [IdUserHigh]       INT          NOT NULL,
    [IsRequestedByLow] BIT          NOT NULL,
    [Status]           TINYINT      NOT NULL CONSTRAINT [DF_Friendship_Status]      DEFAULT (1),
    [RequestedAt]      DATETIME2(0) NOT NULL CONSTRAINT [DF_Friendship_RequestedAt] DEFAULT (SYSUTCDATETIME()),
    [RespondedAt]      DATETIME2(0) NULL,
    CONSTRAINT [PK_Friendship_0]  PRIMARY KEY ([IdUserLow], [IdUserHigh]),
    CONSTRAINT [CK_Friendship_0]  CHECK ([Status] BETWEEN 1 AND 3),
    CONSTRAINT [CK_Friendship_1]  CHECK (
        [RespondedAt] IS NULL OR ([RequestedAt] IS NOT NULL AND [RespondedAt] >= [RequestedAt])
    ),
    CONSTRAINT [CK_Friendship_2]  CHECK ([IdUserLow] < [IdUserHigh])
);

CREATE TABLE dbo.[PlayerBlock] (
    [IdBlockerUser] INT          NOT NULL,
    [IdBlockedUser] INT          NOT NULL,
    [CreatedAt]     DATETIME2(0) NOT NULL CONSTRAINT [DF_PlayerBlock_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_PlayerBlock_0] PRIMARY KEY ([IdBlockerUser], [IdBlockedUser]),
    CONSTRAINT [CK_PlayerBlock_0] CHECK ([IdBlockerUser] <> [IdBlockedUser])
);

ALTER TABLE dbo.[PlayerProfile] WITH CHECK ADD CONSTRAINT [FK_R01_PlayerProfile_User] FOREIGN KEY ([IdUser])
    REFERENCES dbo.[User] ([IdUser]);
ALTER TABLE dbo.[Experience] WITH CHECK ADD CONSTRAINT [FK_R49_Experience_User] FOREIGN KEY ([IdUser])
    REFERENCES dbo.[User] ([IdUser]);
ALTER TABLE dbo.[Friendship] WITH CHECK ADD CONSTRAINT [FK_R02_Friendship_User] FOREIGN KEY ([IdUserLow])
    REFERENCES dbo.[User] ([IdUser]);
ALTER TABLE dbo.[Friendship] WITH CHECK ADD CONSTRAINT [FK_R03_Friendship_User] FOREIGN KEY ([IdUserHigh])
    REFERENCES dbo.[User] ([IdUser]);
ALTER TABLE dbo.[PlayerBlock] WITH CHECK ADD CONSTRAINT [FK_R04_PlayerBlock_User] FOREIGN KEY ([IdBlockerUser])
    REFERENCES dbo.[User] ([IdUser]);
ALTER TABLE dbo.[PlayerBlock] WITH CHECK ADD CONSTRAINT [FK_R05_PlayerBlock_User] FOREIGN KEY ([IdBlockedUser])
    REFERENCES dbo.[User] ([IdUser]);

-- Índice filtrado: solo correos de cuentas activas son únicos (permite reutilización tras baja lógica)
CREATE UNIQUE NONCLUSTERED INDEX [IX_User_ActiveEmail]
    ON dbo.[User] ([Email])
    WHERE [Email] IS NOT NULL AND [Status] = 1;

COMMIT;
GO

-- =========================================================
-- 5. Carga de datos demo
-- =========================================================
USE [TrickTakingMissionsBD];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
BEGIN TRANSACTION;
IF EXISTS (SELECT 1 FROM dbo.[User]) THROW 51000, 'Ejecutar datos únicamente en una base vacía.', 1;

SET IDENTITY_INSERT dbo.[User] ON;
INSERT INTO dbo.[User] ([IdUser], [Username], [Email], [PasswordHash], [Status], [CreatedAt], [LastLoginAt]) VALUES
(1, N'jugador_demo_1', N'jugador1@example.invalid', N'HASH_DE_PRUEBA_NO_AUTENTICABLE', 1, N'2026-09-13T12:00:00', NULL),
(2, N'jugador_demo_2', N'jugador2@example.invalid', N'HASH_DE_PRUEBA_NO_AUTENTICABLE', 1, N'2026-09-13T12:00:00', NULL),
(3, N'jugador_demo_3', N'jugador3@example.invalid', N'HASH_DE_PRUEBA_NO_AUTENTICABLE', 1, N'2026-09-13T12:00:00', NULL),
(4, N'jugador_demo_4', N'jugador4@example.invalid', N'HASH_DE_PRUEBA_NO_AUTENTICABLE', 1, N'2026-09-13T12:00:00', NULL),
(5, N'jugador_demo_5', NULL, NULL, 1, N'2026-09-13T12:00:00', NULL),
(6, N'jugador_demo_6', NULL, NULL, 3, N'2026-09-13T12:00:00', NULL);
SET IDENTITY_INSERT dbo.[User] OFF;

INSERT INTO dbo.[PlayerProfile] ([IdUser], [DisplayName], [AvatarPath], [Biography], [CreatedAt], [UpdatedAt]) VALUES
(1, N'Jugador de prueba 1', NULL, N'Datos ficticios para validar el modelo', N'2026-09-13T12:00:00', NULL),
(2, N'Jugador de prueba 2', NULL, N'Datos ficticios para validar el modelo', N'2026-09-13T12:00:00', NULL),
(3, N'Jugador de prueba 3', NULL, N'Datos ficticios para validar el modelo', N'2026-09-13T12:00:00', NULL),
(4, N'Jugador de prueba 4', NULL, N'Datos ficticios para validar el modelo', N'2026-09-13T12:00:00', NULL),
(5, N'Jugador de prueba 5', NULL, N'Datos ficticios para validar el modelo', N'2026-09-13T12:00:00', NULL),
(6, N'Jugador de prueba 6', NULL, N'Datos ficticios para validar el modelo', N'2026-09-13T12:00:00', NULL);

INSERT INTO dbo.[Experience] ([IdUser], [TotalXP], [UpdatedAt]) VALUES
(1, 0, NULL),
(2, 0, NULL),
(3, 0, NULL),
(4, 0, NULL),
(5, 0, NULL),
(6, 0, NULL);

INSERT INTO dbo.[Friendship] (
    [IdUserLow], [IdUserHigh], [IsRequestedByLow], [Status], [RequestedAt], [RespondedAt]
) VALUES
(1, 2, 1, 2, N'2026-09-13T12:00:00', N'2026-09-13T12:10:00'),
(2, 3, 1, 1, N'2026-09-13T12:00:00', NULL);

INSERT INTO dbo.[PlayerBlock] ([IdBlockerUser], [IdBlockedUser], [CreatedAt]) VALUES
(1, 6, N'2026-09-13T12:00:00');

COMMIT;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK;
    THROW;
END CATCH;
GO

-- =========================================================
-- 6. Trigger unificado de usuario (Estándar v2.4 Regla 13.5.2)
-- =========================================================
USE [TrickTakingMissionsBD];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Toda cuenta nueva recibe automáticamente una fila en Experience y PlayerProfile.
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

-- =========================================================
-- 7. Procedimiento de Leaderboard (reemplaza NivelesJugadores)
-- =========================================================
USE [TrickTakingMissionsBD];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Nivel = TotalXP / 2000 + 1  |  XpInLevel = TotalXP % 2000  |  RemainingXp = 2000 - (TotalXP % 2000)
-- Solo considera cuentas activas (Status = 1).
CREATE OR ALTER PROCEDURE dbo.[usp_Experience_GetLeaderboard]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (100)
        u.[IdUser],
        u.[Username],
        e.[TotalXP],
        (e.[TotalXP] / 2000) + 1        AS [Level],
        e.[TotalXP] % 2000               AS [XpInLevel],
        2000 - (e.[TotalXP] % 2000)      AS [RemainingXp]
    FROM dbo.[User]        u
    INNER JOIN dbo.[Experience] e ON e.[IdUser] = u.[IdUser]
    WHERE u.[Status] = 1
    ORDER BY e.[TotalXP] DESC;
END;
GO

-- =========================================================
-- 8. Migración 001 - Moderación de Chat
-- =========================================================
USE [TrickTakingMissionsBD];
GO
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.ChatModerationAccount', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[ChatModerationAccount]
    (
        [IdUser] INT NOT NULL,
        [AccumulatedChatInfractionPoints] INT NOT NULL
            CONSTRAINT [DF_ChatModerationAccount_AccumulatedPoints] DEFAULT (0),
        [ThreateningChatMessageCount] INT NOT NULL
            CONSTRAINT [DF_ChatModerationAccount_ThreateningCount] DEFAULT (0),
        [PreviousTemporaryChatBanCount] INT NOT NULL
            CONSTRAINT [DF_ChatModerationAccount_PreviousTempBanCount] DEFAULT (0),
        [IsChatAccountPermanentlyBanned] BIT NOT NULL
            CONSTRAINT [DF_ChatModerationAccount_IsPermanentlyBanned] DEFAULT (0),
        [ChatAccountBanEndsAtUtc] DATETIME2(0) NULL,
        [CreatedAt] DATETIME2(0) NOT NULL
            CONSTRAINT [DF_ChatModerationAccount_CreatedAt] DEFAULT (SYSUTCDATETIME()),
        [UpdatedAt] DATETIME2(0) NULL,
        CONSTRAINT [PK_ChatModerationAccount] PRIMARY KEY ([IdUser]),
        CONSTRAINT [FK_ChatModerationAccount_User] FOREIGN KEY ([IdUser]) REFERENCES dbo.[User] ([IdUser]),
        CONSTRAINT [CK_ChatModerationAccount_AccumulatedPoints] CHECK ([AccumulatedChatInfractionPoints] >= 0),
        CONSTRAINT [CK_ChatModerationAccount_ThreateningCount] CHECK ([ThreateningChatMessageCount] >= 0),
        CONSTRAINT [CK_ChatModerationAccount_PreviousTempBanCount] CHECK ([PreviousTemporaryChatBanCount] >= 0),
        CONSTRAINT [CK_ChatModerationAccount_UpdatedAt] CHECK ([UpdatedAt] IS NULL OR [UpdatedAt] >= [CreatedAt])
    );
END;
IF OBJECT_ID(N'dbo.ChatModerationSubmission', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[ChatModerationSubmission]
    (
        [IdUser] INT NOT NULL,
        [ChatMessageSubmissionId] UNIQUEIDENTIFIER NOT NULL,
        [ChatMessageContentDigest] NVARCHAR(44) NOT NULL,
        [CurrentMessageInfractionPoints] INT NOT NULL,
        [CreatedAt] DATETIME2(0) NOT NULL
            CONSTRAINT [DF_ChatModerationSubmission_CreatedAt] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ChatModerationSubmission] PRIMARY KEY ([IdUser], [ChatMessageSubmissionId]),
        CONSTRAINT [FK_ChatModerationSubmission_ChatModerationAccount] FOREIGN KEY ([IdUser])
            REFERENCES dbo.[ChatModerationAccount] ([IdUser])
    );
END;
COMMIT;

GO
-- =========================================================
-- 9. Migración 002 - Bloqueo permanente de cuentas
-- =========================================================
USE [TrickTakingMissionsBD];
GO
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
-- Preservar restricciones de cuentas sancionadas antes de esta migración.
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

GO
-- =========================================================
-- 10. Migración 004 - ChatSanctionAudit y AccountVerificationCode
-- =========================================================
USE [TrickTakingMissionsBD];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.ChatSanctionAudit', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.[ChatSanctionAudit] (
            [IdChatSanctionAudit]       INT              IDENTITY(1,1) NOT NULL,
            [IdUser]                    INT              NOT NULL,
            [ChatMessageSubmissionId]   UNIQUEIDENTIFIER NOT NULL,
            [OffendingMessageText]      NVARCHAR(500)    NOT NULL,
            [InfractionCategory]        TINYINT          NOT NULL,
            [AssignedPoints]            INT              NOT NULL,
            [SanctionType]              TINYINT          NOT NULL,
            [CreatedAt]                 DATETIME2(0)     NOT NULL
                CONSTRAINT [DF_ChatSanctionAudit_CreatedAt] DEFAULT (SYSUTCDATETIME()),
            CONSTRAINT [PK_ChatSanctionAudit] PRIMARY KEY ([IdChatSanctionAudit]),
            CONSTRAINT [UQ_ChatSanctionAudit_Submission] UNIQUE ([IdUser], [ChatMessageSubmissionId]),
            CONSTRAINT [FK_ChatSanctionAudit_User] FOREIGN KEY ([IdUser]) REFERENCES dbo.[User] ([IdUser]),
            CONSTRAINT [FK_ChatSanctionAudit_ChatModerationSubmission] FOREIGN KEY ([IdUser], [ChatMessageSubmissionId])
                REFERENCES dbo.[ChatModerationSubmission] ([IdUser], [ChatMessageSubmissionId]),
            CONSTRAINT [CK_ChatSanctionAudit_InfractionCategory] CHECK ([InfractionCategory] IN (1, 2)),
            CONSTRAINT [CK_ChatSanctionAudit_AssignedPoints] CHECK ([AssignedPoints] > 0),
            CONSTRAINT [CK_ChatSanctionAudit_SanctionType] CHECK ([SanctionType] BETWEEN 1 AND 3)
        );

        CREATE NONCLUSTERED INDEX [IX_ChatSanctionAudit_IdUser_CreatedAt]
            ON dbo.[ChatSanctionAudit] ([IdUser], [CreatedAt] DESC);
    END;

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
                CONSTRAINT [DF_AccountVerificationCode_IsUsed]        DEFAULT (0),
            [AttemptsCount]             TINYINT       NOT NULL
                CONSTRAINT [DF_AccountVerificationCode_AttemptsCount] DEFAULT (0),
            [CreatedAt]                 DATETIME2(0)  NOT NULL
                CONSTRAINT [DF_AccountVerificationCode_CreatedAt]     DEFAULT (SYSUTCDATETIME()),
            [UpdatedAt]                 DATETIME2(0)  NULL,
            CONSTRAINT [PK_AccountVerificationCode] PRIMARY KEY ([IdAccountVerificationCode]),
            CONSTRAINT [FK_AccountVerificationCode_User] FOREIGN KEY ([IdUser]) REFERENCES dbo.[User] ([IdUser]),
            CONSTRAINT [CK_AccountVerificationCode_Purpose] CHECK ([Purpose] IN (1, 2)),
            CONSTRAINT [CK_AccountVerificationCode_AttemptsCount] CHECK ([AttemptsCount] >= 0),
            CONSTRAINT [CK_AccountVerificationCode_ExpiresAt] CHECK ([ExpiresAt] > [CreatedAt]),
            CONSTRAINT [CK_AccountVerificationCode_UpdatedAt] CHECK ([UpdatedAt] IS NULL OR [UpdatedAt] >= [CreatedAt])
        );

        CREATE NONCLUSTERED INDEX [IX_AccountVerificationCode_Email_Purpose]
            ON dbo.[AccountVerificationCode] ([Email], [Purpose], [IsUsed])
            INCLUDE ([ExpiresAt], [AttemptsCount]);
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

-- Ejemplo de consulta al leaderboard:
EXEC dbo.[usp_Experience_GetLeaderboard];
GO

-- =========================================================
-- 11. Migración 005 - Experiencia por Misión Completada
-- =========================================================
USE [TrickTakingMissionsBD];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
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
