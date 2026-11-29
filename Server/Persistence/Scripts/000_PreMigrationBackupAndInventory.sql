-- =========================================================================================
-- TrickTakingMissions - Respaldo Previo a Migración e Inventario de Prerequisitos
-- Ejecutar MANUALMENTE antes de las migraciones 003 y 004.
-- Solo lectura + BACKUP DATABASE. No realiza cambios de esquema.
-- =========================================================================================

USE [master];
GO

BACKUP DATABASE [TrickTakingMissionsBD]
    TO DISK = N'C:\Backups\TrickTakingMissionsBD_PreCleanup.bak'
    WITH FORMAT, INIT,
         NAME = N'TrickTakingMissionsBD-PreCleanup-Backup',
         SKIP, NOREWIND, NOUNLOAD, STATS = 10;
GO

USE [TrickTakingMissionsBD];
GO

-- Confirmar presencia de objetos de las migraciones 001 y 002
SELECT
    OBJECT_ID(N'dbo.ChatModerationAccount',       N'U') AS ChatModerationAccountId,
    OBJECT_ID(N'dbo.ChatModerationSubmission',    N'U') AS ChatModerationSubmissionId,
    OBJECT_ID(N'dbo.PermanentlyBlockedAccountEmail', N'U') AS PermanentlyBlockedAccountEmailId;
GO

-- Verificar que no existan usuarios sin PlayerProfile antes de unificar el trigger
SELECT COUNT(*) AS UsersWithoutProfile
FROM dbo.[User] u
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.[PlayerProfile] p WHERE p.IdUser = u.IdUser
);

-- Verificar que no existan usuarios sin Experience antes de unificar el trigger
SELECT COUNT(*) AS UsersWithoutExperience
FROM dbo.[User] u
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.[Experience] e WHERE e.IdUser = u.IdUser
);
GO
