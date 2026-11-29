-- =========================================================================================
-- TrickTakingMissions - Migración 003: Depuración Segura del Esquema
-- Elimina las 24 tablas obsoletas (Opción A: incluye Game y GamePlayer), los
-- procedimientos almacenados heredados y la TVF NivelesJugadores.
-- Script idempotente con SET XACT_ABORT ON y bloque TRY/CATCH con rollback.
-- =========================================================================================

SET XACT_ABORT ON;
GO

USE [TrickTakingMissionsBD];
GO

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Retirar procedimientos almacenados obsoletos ligados a salas/partidas en BD
    IF OBJECT_ID(N'dbo.IniciarPartida', N'P') IS NOT NULL
        DROP PROCEDURE dbo.[IniciarPartida];

    IF OBJECT_ID(N'dbo.OtorgarExperienciaVictoria', N'P') IS NOT NULL
        DROP PROCEDURE dbo.[OtorgarExperienciaVictoria];

    -- 2. Retirar la TVF NivelesJugadores (reemplazada por usp_Experience_GetLeaderboard en 004)
    IF OBJECT_ID(N'dbo.NivelesJugadores', N'IF') IS NOT NULL
        DROP FUNCTION dbo.[NivelesJugadores];

    -- 3. Retirar tablas hoja de juego en tiempo real y mensajería (Nivel 1 — sin dependientes)
    IF OBJECT_ID(N'dbo.Play',               N'U') IS NOT NULL DROP TABLE dbo.[Play];
    IF OBJECT_ID(N'dbo.AttemptObjective',   N'U') IS NOT NULL DROP TABLE dbo.[AttemptObjective];
    IF OBJECT_ID(N'dbo.Communication',      N'U') IS NOT NULL DROP TABLE dbo.[Communication];
    IF OBJECT_ID(N'dbo.DistressTransfer',   N'U') IS NOT NULL DROP TABLE dbo.[DistressTransfer];
    IF OBJECT_ID(N'dbo.AttemptRulePlayer',  N'U') IS NOT NULL DROP TABLE dbo.[AttemptRulePlayer];
    IF OBJECT_ID(N'dbo.GameSystemMessage',  N'U') IS NOT NULL DROP TABLE dbo.[GameSystemMessage];
    IF OBJECT_ID(N'dbo.LobbyMessage',       N'U') IS NOT NULL DROP TABLE dbo.[LobbyMessage];
    IF OBJECT_ID(N'dbo.Invitation',         N'U') IS NOT NULL DROP TABLE dbo.[Invitation];

    -- 4. Retirar tablas intermedias de intentos de misión (Nivel 2)
    IF OBJECT_ID(N'dbo.Trick',          N'U') IS NOT NULL DROP TABLE dbo.[Trick];
    IF OBJECT_ID(N'dbo.DistressUse',    N'U') IS NOT NULL DROP TABLE dbo.[DistressUse];
    IF OBJECT_ID(N'dbo.AttemptCard',    N'U') IS NOT NULL DROP TABLE dbo.[AttemptCard];
    IF OBJECT_ID(N'dbo.MissionAttempt', N'U') IS NOT NULL DROP TABLE dbo.[MissionAttempt];
    IF OBJECT_ID(N'dbo.GameMission',    N'U') IS NOT NULL DROP TABLE dbo.[GameMission];
    IF OBJECT_ID(N'dbo.LobbyPlayer',    N'U') IS NOT NULL DROP TABLE dbo.[LobbyPlayer];

    -- 5. Opción A: Eliminar GamePlayer y Game (partidas ejecutadas en memoria, sin historial en BD)
    IF OBJECT_ID(N'dbo.GamePlayer', N'U') IS NOT NULL DROP TABLE dbo.[GamePlayer];
    IF OBJECT_ID(N'dbo.Game',       N'U') IS NOT NULL DROP TABLE dbo.[Game];

    -- 6. Retirar catálogos estáticos (residencia en TrickTakingMissions.Rules / Domain) y Lobby (Nivel 3+)
    IF OBJECT_ID(N'dbo.MissionRestriction', N'U') IS NOT NULL DROP TABLE dbo.[MissionRestriction];
    IF OBJECT_ID(N'dbo.MissionToken',       N'U') IS NOT NULL DROP TABLE dbo.[MissionToken];
    -- Las siguientes DROP TABLE eliminan implícitamente los triggers TR_NormalCard_Disjoint y TR_SpecialCard_Disjoint
    IF OBJECT_ID(N'dbo.NormalCard',         N'U') IS NOT NULL DROP TABLE dbo.[NormalCard];
    IF OBJECT_ID(N'dbo.SpecialCard',        N'U') IS NOT NULL DROP TABLE dbo.[SpecialCard];
    IF OBJECT_ID(N'dbo.Card',               N'U') IS NOT NULL DROP TABLE dbo.[Card];
    IF OBJECT_ID(N'dbo.RuleDefinition',     N'U') IS NOT NULL DROP TABLE dbo.[RuleDefinition];
    IF OBJECT_ID(N'dbo.Mission',            N'U') IS NOT NULL DROP TABLE dbo.[Mission];
    IF OBJECT_ID(N'dbo.Lobby',              N'U') IS NOT NULL DROP TABLE dbo.[Lobby];

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
