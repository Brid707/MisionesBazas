using Application.Models;
using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>Persists account verification and compatible password hashes using parameterized SQL.</summary>
    public sealed class AccountCredentialRepository : IAccountCredentialRepository
    {
        private readonly AccountCredentialDatabase _database;

        public AccountCredentialRepository(ILoggerService logger, IDatabaseRecoveryMonitor recoveryMonitor)
        {
            _database = new AccountCredentialDatabase(logger, recoveryMonitor);
        }

        public int RegisterPendingAccount(PendingAccountRegistration registration)
        {
            return _database.Execute(session => RegisterUnderTransaction(session, registration));
        }

        private static int RegisterUnderTransaction(AccountCredentialSqlSession session,
            PendingAccountRegistration registration)
        {
            int createdUserId = 0;
            object existing = session.ExecuteScalar("SELECT TOP(1) IdUser FROM dbo.[User] WITH(UPDLOCK,HOLDLOCK) "
                + "WHERE Email=@Email OR Username=@Username", new { registration.Email, registration.Username });
            if (existing == null)
            {
                createdUserId = (int)session.ExecuteScalar("DECLARE @CreatedUser table(IdUser int); "
                    + "INSERT dbo.[User](Username,Email,PasswordHash,Status,CreatedAt,IsEmailVerified) "
                    + "OUTPUT INSERTED.IdUser INTO @CreatedUser "
                    + "VALUES(@Username,@Email,@PasswordHash,1,SYSUTCDATETIME(),0); "
                    + "SELECT IdUser FROM @CreatedUser;", registration);
            }

            return createdUserId;
        }

        public int? FindEligibleAccountUserId(string email, bool isRegistrationVerification)
        {
            return _database.Execute(session => FindEligibleUnderTransaction(session, email,
                isRegistrationVerification));
        }

        private static int? FindEligibleUnderTransaction(AccountCredentialSqlSession session, string email,
            bool isRegistrationVerification)
        {
            object accountUserId = session.ExecuteScalar(
                "SELECT IdUser FROM dbo.[User] WHERE Status=1 AND Email=@Email AND IsEmailVerified=@IsEmailVerified",
                new { Email = email, IsEmailVerified = !isRegistrationVerification });
            return accountUserId == null ? (int?)null : (int)accountUserId;
        }

        public bool HasMarkedEmailVerified(int accountUserId)
        {
            return _database.Execute(session => HasPersistedEmailVerification(session, accountUserId));
        }

        private static bool HasPersistedEmailVerification(AccountCredentialSqlSession session, int accountUserId)
        {
            return session.Execute("UPDATE dbo.[User] SET IsEmailVerified=1 WHERE Status=1 AND IdUser=@AccountUserId",
                new { AccountUserId = accountUserId }) == 1;
        }

        public bool IsEmailVerified(int accountUserId)
        {
            return _database.Execute(session => IsEmailVerifiedInSession(session, accountUserId));
        }

        private static bool IsEmailVerifiedInSession(AccountCredentialSqlSession session, int accountUserId)
        {
            return (int)session.ExecuteScalar(
                "SELECT COUNT(*) FROM dbo.[User] WHERE Status=1 AND IdUser=@AccountUserId AND IsEmailVerified=1",
                new { AccountUserId = accountUserId }) == 1;
        }

        public bool HasReplacedPassword(AccountPasswordReplacement replacement)
        {
            return _database.Execute(session => HasPersistedPasswordReplacement(session, replacement));
        }

        private static bool HasPersistedPasswordReplacement(AccountCredentialSqlSession session,
            AccountPasswordReplacement replacement)
        {
            return session.Execute(
                "UPDATE dbo.[User] SET PasswordHash=@NewPasswordHash WHERE IdUser=@AccountUserId "
                + "AND Status=1 AND IsEmailVerified=1 "
                + "AND (@CurrentPasswordHash IS NULL OR PasswordHash=@CurrentPasswordHash)",
                new { replacement.AccountUserId, replacement.NewPasswordHash, replacement.CurrentPasswordHash }) == 1;
        }
    }
}
