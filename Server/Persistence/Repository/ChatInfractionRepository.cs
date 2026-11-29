using System;
using System.Data.SqlClient;

using Application.Models;
using Application.Ports;
using Domain;
using Persistence.Entities;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>Commits per-account moderation decisions with SQL transaction locks and replay protection.</summary>
    public sealed class ChatInfractionRepository : IChatInfractionRepository
    {
        private const int AccumulatedPointsColumnIndex = 0;
        private const int ThreateningCountColumnIndex = 1;
        private const int TemporaryBanCountColumnIndex = 2;
        private const int PermanentlyBannedColumnIndex = 3;
        private const int BanEndsAtUtcColumnIndex = 4;
        private const int SubmissionDigestColumnIndex = 0;
        private const int SubmissionPointsColumnIndex = 1;

        private const byte PointsWarningSanctionType = 1;
        private const byte TemporaryBanSanctionType = 2;
        private const byte PermanentBanSanctionType = 3;

        private const string AccountUserIdParameter = "@accountUserId";
        private const string AccountLockResourceParameter = "@accountLockResource";
        private const string AccountLockResourcePrefix = "ChatModerationAccount:";
        private const string ChatMessageSubmissionIdParameter = "@chatMessageSubmissionId";
        private const string ChatMessageContentDigestParameter = "@chatMessageContentDigest";
        private const string CurrentMessageInfractionPointsParameter = "@currentMessageInfractionPoints";
        private const string OffendingMessageTextParameter = "@offendingMessageText";
        private const string InfractionCategoryParameter = "@infractionCategory";
        private const string AssignedPointsParameter = "@assignedPoints";
        private const string SanctionTypeParameter = "@sanctionType";
        private const string InsertSanctionAuditSql =
            "INSERT INTO dbo.ChatSanctionAudit " +
            "(AccountUserId, ChatMessageSubmissionId, OffendingMessageText, InfractionCategory, AssignedPoints, " +
            "SanctionType) " +
            "VALUES (@accountUserId, @chatMessageSubmissionId, @offendingMessageText, @infractionCategory, " +
            "@assignedPoints, @sanctionType)";
        private const string AccumulatedChatInfractionPointsParameter = "@accumulatedChatInfractionPoints";
        private const string ThreateningChatMessageCountParameter = "@threateningChatMessageCount";
        private const string PreviousTemporaryChatBanCountParameter = "@previousTemporaryChatBanCount";
        private const string IsChatAccountPermanentlyBannedParameter = "@isChatAccountPermanentlyBanned";
        private const string ChatAccountBanEndsAtUtcParameter = "@chatAccountBanEndsAtUtc";
        private const string SelectDatabaseUtcTimeSql = "SELECT SYSUTCDATETIME()";
        private const string PersistenceFailureTemplate = "Chat persistence failed for {AccountOperationName}.";
        private const string SelectAccountStateSql =
            "SELECT AccumulatedChatInfractionPoints, ThreateningChatMessageCount, PreviousTemporaryChatBanCount, " +
            "IsChatAccountPermanentlyBanned, ChatAccountBanEndsAtUtc FROM dbo.ChatModerationAccount " +
            "WHERE AccountUserId=@accountUserId";
        private const string UpdateAccountStateSql =
            "UPDATE dbo.ChatModerationAccount SET AccumulatedChatInfractionPoints=@accumulatedChatInfractionPoints, " +
            "ThreateningChatMessageCount=@threateningChatMessageCount, " +
            "PreviousTemporaryChatBanCount=@previousTemporaryChatBanCount, " +
            "IsChatAccountPermanentlyBanned=@isChatAccountPermanentlyBanned, " +
            "ChatAccountBanEndsAtUtc=@chatAccountBanEndsAtUtc WHERE AccountUserId=@accountUserId";
        private const string AcquireAccountLockSql =
            "DECLARE @lockResult int; EXEC @lockResult=sys.sp_getapplock @Resource=@accountLockResource, " +
            "@LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000; " +
            "IF @lockResult < 0 THROW 51000, 'Unable to acquire account moderation lock.', 1;";

        private readonly ILoggerService _logger;

        public ChatInfractionRepository(ILoggerService logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public ChatAccountInfractionState GetAccountInfractionState(int accountUserId)
        {
            ChatAccountInfractionState accountInfractionState;
            try
            {
                using (SqlConnection moderationConnection = ModerationDatabaseConnection.Open())
                {
                    accountInfractionState = ReadAccountState(moderationConnection, null, accountUserId);
                }
            }
            catch (SqlException ex)
            {
                _logger.Error(ex, PersistenceFailureTemplate, nameof(GetAccountInfractionState));
                throw;
            }

            return accountInfractionState;
        }

        public ChatInfractionRecord RecordChatMessageInfraction(ChatInfractionSubmission chatInfractionSubmission)
        {
            ChatInfractionRecord recordedChatInfraction;
            try
            {
                using (SqlConnection moderationConnection = ModerationDatabaseConnection.Open())
                using (SqlTransaction moderationTransaction = moderationConnection.BeginTransaction())
                {
                    AcquireAccountLock(moderationTransaction, chatInfractionSubmission.AccountUserId);
                    recordedChatInfraction = RecordUnderAccountLock(moderationTransaction, chatInfractionSubmission);
                    moderationTransaction.Commit();
                }
            }
            catch (SqlException ex)
            {
                _logger.Error(ex, PersistenceFailureTemplate, nameof(RecordChatMessageInfraction));
                throw;
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(ex, PersistenceFailureTemplate, nameof(RecordChatMessageInfraction));
                throw;
            }

            return recordedChatInfraction;
        }

        private static ChatInfractionRecord RecordUnderAccountLock(SqlTransaction moderationTransaction,
            ChatInfractionSubmission chatInfractionSubmission)
        {
            EnsureAccountStateExists(moderationTransaction, chatInfractionSubmission.AccountUserId);
            ChatAccountInfractionState accountInfractionState = ReadAccountState(
                moderationTransaction.Connection, moderationTransaction, chatInfractionSubmission.AccountUserId);
            DateTime evaluatedAtUtc = ReadDatabaseUtcTime(moderationTransaction);
            ChatInfractionRules.ResetExpiredCycle(accountInfractionState, evaluatedAtUtc);
            ChatInfractionRecord recordedChatInfraction = ReadPreviousSubmission(
                moderationTransaction, chatInfractionSubmission);
            recordedChatInfraction.AccountInfractionState = accountInfractionState;
            if (!recordedChatInfraction.IsRepeatedChatMessageSubmission &&
                !ChatInfractionRules.IsAccountBanned(accountInfractionState, evaluatedAtUtc))
            {
                ChatInfractionRules.ApplyMessageInfraction(accountInfractionState,
                    chatInfractionSubmission.DetectedInfractionCategory, evaluatedAtUtc);
                recordedChatInfraction.CurrentMessageInfractionPoints = ChatInfractionRules.GetMessageInfractionPoints(
                    chatInfractionSubmission.DetectedInfractionCategory);
                InsertSubmission(moderationTransaction, chatInfractionSubmission, recordedChatInfraction);
                if (recordedChatInfraction.CurrentMessageInfractionPoints > 0 &&
                    !string.IsNullOrEmpty(chatInfractionSubmission.OriginalChatMessageText))
                {
                    InsertSanctionAudit(moderationTransaction, chatInfractionSubmission, recordedChatInfraction);
                }
            }

            recordedChatInfraction.IsAccountBanned = ChatInfractionRules.IsAccountBanned(
                accountInfractionState, evaluatedAtUtc);
            SaveAccountState(moderationTransaction, chatInfractionSubmission.AccountUserId, accountInfractionState);
            if (accountInfractionState.IsChatAccountPermanentlyBanned)
            {
                BlockedAccountEmailRepository.BlockAccountEmail(moderationTransaction,
                    chatInfractionSubmission.AccountUserId);
            }

            return recordedChatInfraction;
        }

        private static ChatAccountInfractionState ReadAccountState(SqlConnection moderationConnection,
            SqlTransaction moderationTransaction, int accountUserId)
        {
            ChatAccountInfractionState accountInfractionState = new ChatAccountInfractionState();
            using (SqlCommand moderationCommand = new SqlCommand(
                SelectAccountStateSql, moderationConnection, moderationTransaction))
            {
                moderationCommand.Parameters.AddWithValue(AccountUserIdParameter, accountUserId);
                using (SqlDataReader stateReader = moderationCommand.ExecuteReader())
                {
                    if (stateReader.Read())
                    {
                        accountInfractionState = MapAccountState(stateReader);
                    }
                }
            }

            return accountInfractionState;
        }

        private static ChatAccountInfractionState MapAccountState(SqlDataReader stateReader)
        {
            DateTime? chatAccountBanEndsAtUtc = null;
            if (!stateReader.IsDBNull(BanEndsAtUtcColumnIndex))
            {
                chatAccountBanEndsAtUtc = DateTime.SpecifyKind(
                    stateReader.GetDateTime(BanEndsAtUtcColumnIndex), DateTimeKind.Utc);
            }

            return new ChatAccountInfractionState
            {
                AccumulatedChatInfractionPoints = stateReader.GetInt32(AccumulatedPointsColumnIndex),
                ThreateningChatMessageCount = stateReader.GetInt32(ThreateningCountColumnIndex),
                PreviousTemporaryChatBanCount = stateReader.GetInt32(TemporaryBanCountColumnIndex),
                IsChatAccountPermanentlyBanned = stateReader.GetBoolean(PermanentlyBannedColumnIndex),
                ChatAccountBanEndsAtUtc = chatAccountBanEndsAtUtc
            };
        }

        private static void AcquireAccountLock(SqlTransaction moderationTransaction, int accountUserId)
        {
            using (SqlCommand moderationCommand = new SqlCommand(AcquireAccountLockSql,
                moderationTransaction.Connection, moderationTransaction))
            {
                moderationCommand.Parameters.AddWithValue(AccountLockResourceParameter,
                    AccountLockResourcePrefix + accountUserId);
                moderationCommand.ExecuteNonQuery();
            }
        }

        private static void EnsureAccountStateExists(SqlTransaction moderationTransaction, int accountUserId)
        {
            const string InsertAccountStateSql =
                "IF NOT EXISTS (SELECT 1 FROM dbo.ChatModerationAccount WHERE AccountUserId=@accountUserId) " +
                "INSERT INTO dbo.ChatModerationAccount(AccountUserId) VALUES(@accountUserId)";
            using (SqlCommand moderationCommand = new SqlCommand(InsertAccountStateSql,
                moderationTransaction.Connection, moderationTransaction))
            {
                moderationCommand.Parameters.AddWithValue(AccountUserIdParameter, accountUserId);
                moderationCommand.ExecuteNonQuery();
            }
        }

        private static DateTime ReadDatabaseUtcTime(SqlTransaction moderationTransaction)
        {
            DateTime evaluatedAtUtc;
            using (SqlCommand moderationCommand = new SqlCommand(SelectDatabaseUtcTimeSql,
                moderationTransaction.Connection, moderationTransaction))
            {
                evaluatedAtUtc = DateTime.SpecifyKind((DateTime)moderationCommand.ExecuteScalar(), DateTimeKind.Utc);
            }

            return evaluatedAtUtc;
        }

        private static ChatInfractionRecord ReadPreviousSubmission(SqlTransaction moderationTransaction,
            ChatInfractionSubmission chatInfractionSubmission)
        {
            const string SelectSubmissionSql = "SELECT ChatMessageContentDigest, CurrentMessageInfractionPoints " +
                "FROM dbo.ChatModerationSubmission WHERE AccountUserId=@accountUserId " +
                "AND ChatMessageSubmissionId=@chatMessageSubmissionId";
            ChatInfractionRecord recordedChatInfraction = new ChatInfractionRecord();
            using (SqlCommand moderationCommand = new SqlCommand(SelectSubmissionSql,
                moderationTransaction.Connection, moderationTransaction))
            {
                AddSubmissionIdentityParameters(moderationCommand, chatInfractionSubmission);
                using (SqlDataReader submissionReader = moderationCommand.ExecuteReader())
                {
                    if (submissionReader.Read())
                    {
                        recordedChatInfraction.IsRepeatedChatMessageSubmission = true;
                        recordedChatInfraction.HasConflictingChatMessageIdentifier =
                            submissionReader.GetString(SubmissionDigestColumnIndex) !=
                            chatInfractionSubmission.ChatMessageContentDigest;
                        recordedChatInfraction.CurrentMessageInfractionPoints =
                            submissionReader.GetInt32(SubmissionPointsColumnIndex);
                    }
                }
            }

            return recordedChatInfraction;
        }

        private static void InsertSubmission(SqlTransaction moderationTransaction,
            ChatInfractionSubmission chatInfractionSubmission, ChatInfractionRecord recordedChatInfraction)
        {
            const string InsertSubmissionSql = "INSERT INTO dbo.ChatModerationSubmission " +
                "(AccountUserId,ChatMessageSubmissionId,ChatMessageContentDigest,CurrentMessageInfractionPoints) " +
                "VALUES(@accountUserId,@chatMessageSubmissionId," +
                "@chatMessageContentDigest,@currentMessageInfractionPoints)";
            using (SqlCommand moderationCommand = new SqlCommand(InsertSubmissionSql,
                moderationTransaction.Connection, moderationTransaction))
            {
                AddSubmissionIdentityParameters(moderationCommand, chatInfractionSubmission);
                moderationCommand.Parameters.AddWithValue(ChatMessageContentDigestParameter,
                    chatInfractionSubmission.ChatMessageContentDigest);
                moderationCommand.Parameters.AddWithValue(CurrentMessageInfractionPointsParameter,
                    recordedChatInfraction.CurrentMessageInfractionPoints);
                moderationCommand.ExecuteNonQuery();
            }
        }

        private static void AddSubmissionIdentityParameters(SqlCommand moderationCommand,
            ChatInfractionSubmission chatInfractionSubmission)
        {
            moderationCommand.Parameters.AddWithValue(AccountUserIdParameter, chatInfractionSubmission.AccountUserId);
            moderationCommand.Parameters.AddWithValue(ChatMessageSubmissionIdParameter,
                chatInfractionSubmission.ChatMessageSubmissionId);
        }

        private static void SaveAccountState(SqlTransaction moderationTransaction, int accountUserId,
            ChatAccountInfractionState accountInfractionState)
        {
            using (SqlCommand moderationCommand = new SqlCommand(UpdateAccountStateSql,
                moderationTransaction.Connection, moderationTransaction))
            {
                moderationCommand.Parameters.AddWithValue(AccountUserIdParameter, accountUserId);
                moderationCommand.Parameters.AddWithValue(AccumulatedChatInfractionPointsParameter,
                    accountInfractionState.AccumulatedChatInfractionPoints);
                moderationCommand.Parameters.AddWithValue(ThreateningChatMessageCountParameter,
                    accountInfractionState.ThreateningChatMessageCount);
                moderationCommand.Parameters.AddWithValue(PreviousTemporaryChatBanCountParameter,
                    accountInfractionState.PreviousTemporaryChatBanCount);
                moderationCommand.Parameters.AddWithValue(IsChatAccountPermanentlyBannedParameter,
                    accountInfractionState.IsChatAccountPermanentlyBanned);
                object chatAccountBanEndValue = DBNull.Value;
                if (accountInfractionState.ChatAccountBanEndsAtUtc.HasValue)
                {
                    chatAccountBanEndValue = accountInfractionState.ChatAccountBanEndsAtUtc.Value;
                }

                moderationCommand.Parameters.AddWithValue(ChatAccountBanEndsAtUtcParameter, chatAccountBanEndValue);
                moderationCommand.ExecuteNonQuery();
            }
        }

        private static void InsertSanctionAudit(SqlTransaction moderationTransaction,
            ChatInfractionSubmission chatInfractionSubmission, ChatInfractionRecord recordedChatInfraction)
        {
            byte sanctionType = PointsWarningSanctionType;
            if (recordedChatInfraction.AccountInfractionState.IsChatAccountPermanentlyBanned)
            {
                sanctionType = PermanentBanSanctionType;
            }
            else if (recordedChatInfraction.AccountInfractionState.ChatAccountBanEndsAtUtc.HasValue)
            {
                sanctionType = TemporaryBanSanctionType;
            }

            using (SqlCommand auditCommand = new SqlCommand(InsertSanctionAuditSql,
                moderationTransaction.Connection, moderationTransaction))
            {
                AddSubmissionIdentityParameters(auditCommand, chatInfractionSubmission);
                auditCommand.Parameters.AddWithValue(OffendingMessageTextParameter,
                    chatInfractionSubmission.OriginalChatMessageText);
                auditCommand.Parameters.AddWithValue(InfractionCategoryParameter,
                    (byte)chatInfractionSubmission.DetectedInfractionCategory);
                auditCommand.Parameters.AddWithValue(AssignedPointsParameter,
                    recordedChatInfraction.CurrentMessageInfractionPoints);
                auditCommand.Parameters.AddWithValue(SanctionTypeParameter, sanctionType);
                auditCommand.ExecuteNonQuery();
            }
        }
    }
}
