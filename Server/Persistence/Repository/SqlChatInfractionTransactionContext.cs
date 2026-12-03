using System;
using System.Data.SqlClient;

using Application.Models;
using Application.Ports;
using Domain;

namespace Persistence.Repository
{
    internal sealed class SqlChatInfractionTransactionContext : IChatInfractionTransactionContext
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
        private const string ChatMessageSubmissionIdParameter = "@chatMessageSubmissionId";
        private const string ChatMessageContentDigestParameter = "@chatMessageContentDigest";
        private const string CurrentMessageInfractionPointsParameter = "@currentMessageInfractionPoints";
        private const string OffendingMessageTextParameter = "@offendingMessageText";
        private const string InfractionCategoryParameter = "@infractionCategory";
        private const string AssignedPointsParameter = "@assignedPoints";
        private const string SanctionTypeParameter = "@sanctionType";
        private const string AccumulatedChatInfractionPointsParameter = "@accumulatedChatInfractionPoints";
        private const string ThreateningChatMessageCountParameter = "@threateningChatMessageCount";
        private const string PreviousTemporaryChatBanCountParameter = "@previousTemporaryChatBanCount";
        private const string IsChatAccountPermanentlyBannedParameter = "@isChatAccountPermanentlyBanned";
        private const string ChatAccountBanEndsAtUtcParameter = "@chatAccountBanEndsAtUtc";

        private const string InsertAccountStateSql =
            "IF NOT EXISTS (SELECT 1 FROM dbo.ChatModerationAccount WHERE AccountUserId=@accountUserId) " +
            "INSERT INTO dbo.ChatModerationAccount(AccountUserId) VALUES(@accountUserId)";
        private const string SelectDatabaseUtcTimeSql = "SELECT SYSUTCDATETIME()";
        private const string SelectAccountStateSql =
            "SELECT AccumulatedChatInfractionPoints, ThreateningChatMessageCount, PreviousTemporaryChatBanCount, " +
            "IsChatAccountPermanentlyBanned, ChatAccountBanEndsAtUtc FROM dbo.ChatModerationAccount " +
            "WHERE AccountUserId=@accountUserId";
        private const string SelectSubmissionSql =
            "SELECT ChatMessageContentDigest, CurrentMessageInfractionPoints " +
            "FROM dbo.ChatModerationSubmission WHERE AccountUserId=@accountUserId " +
            "AND ChatMessageSubmissionId=@chatMessageSubmissionId";
        private const string InsertSubmissionSql =
            "INSERT INTO dbo.ChatModerationSubmission " +
            "(AccountUserId,ChatMessageSubmissionId,ChatMessageContentDigest,CurrentMessageInfractionPoints) " +
            "VALUES(@accountUserId,@chatMessageSubmissionId," +
            "@chatMessageContentDigest,@currentMessageInfractionPoints)";
        private const string UpdateAccountStateSql =
            "UPDATE dbo.ChatModerationAccount SET AccumulatedChatInfractionPoints=@accumulatedChatInfractionPoints, " +
            "ThreateningChatMessageCount=@threateningChatMessageCount, " +
            "PreviousTemporaryChatBanCount=@previousTemporaryChatBanCount, " +
            "IsChatAccountPermanentlyBanned=@isChatAccountPermanentlyBanned, " +
            "ChatAccountBanEndsAtUtc=@chatAccountBanEndsAtUtc WHERE AccountUserId=@accountUserId";
        private const string InsertSanctionAuditSql =
            "INSERT INTO dbo.ChatSanctionAudit " +
            "(AccountUserId, ChatMessageSubmissionId, OffendingMessageText, InfractionCategory, AssignedPoints, " +
            "SanctionType) " +
            "VALUES (@accountUserId, @chatMessageSubmissionId, @offendingMessageText, @infractionCategory, " +
            "@assignedPoints, @sanctionType)";

        private readonly SqlTransaction _moderationTransaction;

        public SqlChatInfractionTransactionContext(SqlTransaction moderationTransaction)
        {
            _moderationTransaction = moderationTransaction;
        }

        public DateTime GetCurrentUtcTime()
        {
            DateTime evaluatedAtUtc;
            using (SqlCommand moderationCommand = new SqlCommand(SelectDatabaseUtcTimeSql,
                _moderationTransaction.Connection, _moderationTransaction))
            {
                evaluatedAtUtc = DateTime.SpecifyKind((DateTime)moderationCommand.ExecuteScalar(), DateTimeKind.Utc);
            }

            return evaluatedAtUtc;
        }

        public ChatAccountInfractionState LoadAccountState(int accountUserId)
        {
            EnsureAccountStateExists(accountUserId);
            return ReadAccountState(_moderationTransaction.Connection, _moderationTransaction, accountUserId);
        }

        public ChatInfractionRecord FindPreviousSubmission(ChatInfractionSubmission chatInfractionSubmission)
        {
            ChatInfractionRecord recordedChatInfraction = new ChatInfractionRecord();
            using (SqlCommand moderationCommand = new SqlCommand(SelectSubmissionSql,
                _moderationTransaction.Connection, _moderationTransaction))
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

        public void SaveSubmission(ChatInfractionSubmission chatInfractionSubmission,
            ChatInfractionRecord recordedChatInfraction)
        {
            using (SqlCommand moderationCommand = new SqlCommand(InsertSubmissionSql,
                _moderationTransaction.Connection, _moderationTransaction))
            {
                AddSubmissionIdentityParameters(moderationCommand, chatInfractionSubmission);
                moderationCommand.Parameters.AddWithValue(ChatMessageContentDigestParameter,
                    chatInfractionSubmission.ChatMessageContentDigest);
                moderationCommand.Parameters.AddWithValue(CurrentMessageInfractionPointsParameter,
                    recordedChatInfraction.CurrentMessageInfractionPoints);
                moderationCommand.ExecuteNonQuery();
            }
        }

        public void SaveSanctionAudit(ChatInfractionSubmission chatInfractionSubmission,
            ChatInfractionRecord recordedChatInfraction)
        {
            byte sanctionType = ResolveSanctionType(recordedChatInfraction.AccountInfractionState);
            using (SqlCommand auditCommand = new SqlCommand(InsertSanctionAuditSql,
                _moderationTransaction.Connection, _moderationTransaction))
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

        public void SaveAccountState(int accountUserId, ChatAccountInfractionState accountInfractionState)
        {
            using (SqlCommand moderationCommand = new SqlCommand(UpdateAccountStateSql,
                _moderationTransaction.Connection, _moderationTransaction))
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

        public void BlockAccountEmail(int accountUserId)
        {
            BlockedAccountEmailRepository.BlockAccountEmail(_moderationTransaction, accountUserId);
        }

        internal static ChatAccountInfractionState ReadAccountState(SqlConnection moderationConnection,
            SqlTransaction moderationTransaction, int accountUserId)
        {
            ChatAccountInfractionState accountInfractionState = new ChatAccountInfractionState();
            using (SqlCommand moderationCommand = new SqlCommand(SelectAccountStateSql,
                moderationConnection, moderationTransaction))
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

        private void EnsureAccountStateExists(int accountUserId)
        {
            using (SqlCommand moderationCommand = new SqlCommand(InsertAccountStateSql,
                _moderationTransaction.Connection, _moderationTransaction))
            {
                moderationCommand.Parameters.AddWithValue(AccountUserIdParameter, accountUserId);
                moderationCommand.ExecuteNonQuery();
            }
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

        private static void AddSubmissionIdentityParameters(SqlCommand moderationCommand,
            ChatInfractionSubmission chatInfractionSubmission)
        {
            moderationCommand.Parameters.AddWithValue(AccountUserIdParameter, chatInfractionSubmission.AccountUserId);
            moderationCommand.Parameters.AddWithValue(ChatMessageSubmissionIdParameter,
                chatInfractionSubmission.ChatMessageSubmissionId);
        }

        private static byte ResolveSanctionType(ChatAccountInfractionState accountInfractionState)
        {
            byte sanctionType = PointsWarningSanctionType;
            if (accountInfractionState.IsChatAccountPermanentlyBanned)
            {
                sanctionType = PermanentBanSanctionType;
            }
            else if (accountInfractionState.ChatAccountBanEndsAtUtc.HasValue)
            {
                sanctionType = TemporaryBanSanctionType;
            }

            return sanctionType;
        }
    }
}
