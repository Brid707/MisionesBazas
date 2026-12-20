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
