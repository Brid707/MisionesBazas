using System;
using System.Configuration;
using System.Data;
using System.Data.Entity.Core;
using System.Data.SqlClient;
using System.Security;
using System.Security.Cryptography;
using System.Text;

using Application.Models;
using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>Retains hashed normalized email restrictions independently of the account lifecycle.</summary>
    public sealed class BlockedAccountEmailRepository : IBlockedAccountEmailRepository
    {
        private const int Sha256DigestByteLength = 32;
        private const string AccountUserIdParameterName = "@accountUserId";
        private const string EmailDigestParameterName = "@emailDigest";
        private const string PersistenceFailureTemplate =
            "Blocked-email lookup failed. ExceptionType={ExceptionType}.";
        private const string VerifyBlockedEmailFailureMessage = "Unable to verify permanent email restrictions.";
        private const string PermanentRestrictionRequiresEmailMessage =
            "Permanent restriction requires an existing account email.";

        private const string SelectBlockedEmailSql =
            "SELECT COUNT(1) FROM dbo.PermanentlyBlockedAccountEmail WHERE NormalizedAccountEmailDigest=@emailDigest";
        private const string SelectAccountEmailSql =
            "SELECT Email FROM dbo.[User] WHERE IdUser=@accountUserId";
        private const string InsertBlockedEmailSql =
            "IF NOT EXISTS (SELECT 1 FROM dbo.PermanentlyBlockedAccountEmail WITH (UPDLOCK,HOLDLOCK) " +
            "WHERE NormalizedAccountEmailDigest=@emailDigest) " +
            "INSERT INTO dbo.PermanentlyBlockedAccountEmail(NormalizedAccountEmailDigest) VALUES(@emailDigest)";

        private readonly ILoggerService _logger;
        private readonly Func<SqlConnection> _openConnection;

        public BlockedAccountEmailRepository(ILoggerService logger, IDatabaseRecoveryMonitor recoveryMonitor)
            : this(logger, () => PersistenceSqlConnection.OpenBounded(recoveryMonitor))
        {
        }

        internal BlockedAccountEmailRepository(ILoggerService logger, Func<SqlConnection> openConnection)
        {
            _logger = logger;
            _openConnection = openConnection;
        }

        public bool IsAccountEmailPermanentlyBlocked(string accountEmail)
        {
            bool isAccountEmailBlocked;
            try
            {
                using (SqlConnection moderationConnection = OpenLookupConnection())
                using (SqlCommand blockedEmailQuery = new SqlCommand(SelectBlockedEmailSql, moderationConnection))
                {
                    AddEmailDigestParameter(blockedEmailQuery, accountEmail);
                    isAccountEmailBlocked = (int)blockedEmailQuery.ExecuteScalar() > 0;
                }
            }
            catch (SqlException ex)
            {
                _logger.Warning(PersistenceFailureTemplate, ex.GetType().Name);
                throw new UserAccountStorageException(VerifyBlockedEmailFailureMessage, ex);
            }
            catch (EntityException ex)
            {
                _logger.Warning(PersistenceFailureTemplate, ex.GetType().Name);
                throw new UserAccountStorageException(VerifyBlockedEmailFailureMessage, ex);
            }
            catch (ConfigurationErrorsException ex)
            {
                _logger.Warning(PersistenceFailureTemplate, ex.GetType().Name);
                throw new UserAccountStorageException(VerifyBlockedEmailFailureMessage, ex);
            }
            catch (CryptographicException ex)
            {
                _logger.Warning(PersistenceFailureTemplate, ex.GetType().Name);
                throw new AccountCredentialCryptographyException(VerifyBlockedEmailFailureMessage, ex);
            }
            catch (SecurityException ex)
            {
                _logger.Warning(PersistenceFailureTemplate, ex.GetType().Name);
                throw new AccountCredentialCryptographyException(VerifyBlockedEmailFailureMessage, ex);
            }

            return isAccountEmailBlocked;
        }

        private SqlConnection OpenLookupConnection()
        {
            SqlConnection connection;
            try
            {
                connection = _openConnection();
            }
            catch (InvalidOperationException ex)
            {
                _logger.Warning(PersistenceFailureTemplate, ex.GetType().Name);
                throw new UserAccountStorageException(VerifyBlockedEmailFailureMessage, ex);
            }
            catch (ArgumentException ex)
            {
                _logger.Warning(PersistenceFailureTemplate, ex.GetType().Name);
                throw new UserAccountStorageException(VerifyBlockedEmailFailureMessage, ex);
            }
            return connection;
        }

        internal static void BlockAccountEmail(SqlTransaction moderationTransaction, int accountUserId)
        {
            string accountEmail;
            using (SqlCommand accountEmailQuery = new SqlCommand(
                SelectAccountEmailSql,
                moderationTransaction.Connection, moderationTransaction))
            {
                accountEmailQuery.Parameters.Add(AccountUserIdParameterName, SqlDbType.Int).Value = accountUserId;
                accountEmail = accountEmailQuery.ExecuteScalar() as string;
            }

            if (string.IsNullOrWhiteSpace(accountEmail))
            {
                throw new InvalidOperationException(PermanentRestrictionRequiresEmailMessage);
            }

            using (SqlCommand blockedEmailInsert = new SqlCommand(InsertBlockedEmailSql,
                moderationTransaction.Connection, moderationTransaction))
            {
                AddEmailDigestParameter(blockedEmailInsert, accountEmail);
                blockedEmailInsert.ExecuteNonQuery();
            }
        }

        private static void AddEmailDigestParameter(SqlCommand emailCommand, string accountEmail)
        {
            string normalizedAccountEmail = accountEmail.Trim().ToUpperInvariant();
            using (SHA256 emailHasher = SHA256.Create())
            {
                emailCommand.Parameters.Add(EmailDigestParameterName, SqlDbType.Binary, Sha256DigestByteLength).Value =
                    emailHasher.ComputeHash(Encoding.Unicode.GetBytes(normalizedAccountEmail));
            }
        }
    }
}
