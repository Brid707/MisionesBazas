using System;
using System.Configuration;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using Application.Models;
using Application.Ports;
using Persistence.Entities;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>
    /// Provides data access operations for user accounts, implementing the <see cref="IUserRepository"/> port.
    /// </summary>
    public sealed class UserRepository : IUserRepository
    {

        private const byte ActiveUserStatus = 1;

        private const string GetUserByUsernameEntityFailureTemplate =
            "Entity Framework connection failed while querying user by username {Username}.";
        private const string GetUserByUsernameSqlFailureTemplate =
            "SQL execution failed while querying user by username {Username}.";

        private const string LoginStorageFailureTemplate =
            "Account storage failed. Operation={Operation}; ExceptionType={ExceptionType}.";

        private const string CreateUserDbUpdateFailureTemplate =
            "Database update failed while inserting user account for username {Username}.";
        private const string CreateUserEntityFailureTemplate =
            "Entity Framework connection failed while inserting user account for username {Username}.";
        private const string CreateUserSqlFailureTemplate =
            "SQL execution failed while inserting user account for username {Username}.";


        private const string DatabaseConnectionFailureMessage = "Failed to connect to the database.";
        private const string DatabaseQueryFailureMessage = "Failed to execute query in the database.";
        private const string UpdateUserSessionFailureMessage = "Failed to update user session in the database.";
        private const string InsertUserRecordsFailureMessage = "Failed to insert user account records into " +
            "the database.";
        private const string ExecuteInsertQueryFailureMessage = "Failed to execute insert query in the database.";
        private readonly ILoggerService _logger;
        private readonly Func<TrickTakingMissionsBDEntities> _createLoginContext;

        public UserRepository(ILoggerService logger)
            : this(logger, () => new TrickTakingMissionsBDEntities())
        {
        }

        internal UserRepository(ILoggerService logger, Func<TrickTakingMissionsBDEntities> createLoginContext)
        {
            _logger = logger;
            _createLoginContext = createLoginContext;
        }

        public UserAccount GetUserByEmail(string email)
        {
            UserAccount foundUserAccount = null;

            try
            {
                using (TrickTakingMissionsBDEntities context = CreateLoginContext())
                {
                    IQueryable<User> query = from user in context.User
                                             where user.Email == email && user.Status == ActiveUserStatus
                                             select user;
                    User foundUser = query.FirstOrDefault();

                    if (foundUser != null)
                    {
                        foundUserAccount = MapToDomainModel(foundUser);
                    }
                }
            }
            catch (EntityException ex)
            {
                _logger.Error(LoginStorageFailureTemplate, nameof(GetUserByEmail), ex.GetType().Name);
                throw new UserAccountStorageException(DatabaseConnectionFailureMessage, ex);
            }
            catch (SqlException ex)
            {
                _logger.Error(LoginStorageFailureTemplate, nameof(GetUserByEmail), ex.GetType().Name);
                throw new UserAccountStorageException(DatabaseQueryFailureMessage, ex);
            }
            catch (ConfigurationErrorsException ex)
            {
                _logger.Error(LoginStorageFailureTemplate, nameof(GetUserByEmail), ex.GetType().Name);
                throw new UserAccountStorageException(DatabaseConnectionFailureMessage, ex);
            }

            return foundUserAccount;
        }

        public UserAccount GetUserById(int userId)
        {
            UserAccount foundUserAccount = null;

            try
            {
                using (TrickTakingMissionsBDEntities context = CreateLoginContext())
                {
                    User foundUser = context.User.Find(userId);
                    if (foundUser != null && foundUser.Status == ActiveUserStatus)
                    {
                        foundUserAccount = MapToDomainModel(foundUser);
                    }
                }
            }
            catch (EntityException ex)
            {
                _logger.Error(LoginStorageFailureTemplate, nameof(GetUserById), ex.GetType().Name);
                throw new UserAccountStorageException(DatabaseConnectionFailureMessage, ex);
            }
            catch (SqlException ex)
            {
                _logger.Error(LoginStorageFailureTemplate, nameof(GetUserById), ex.GetType().Name);
                throw new UserAccountStorageException(DatabaseQueryFailureMessage, ex);
            }
            catch (ConfigurationErrorsException ex)
            {
                _logger.Error(LoginStorageFailureTemplate, nameof(GetUserById), ex.GetType().Name);
                throw new UserAccountStorageException(DatabaseConnectionFailureMessage, ex);
            }

            return foundUserAccount;
        }

        public UserAccount GetUserByUsername(string username)
        {
            UserAccount foundUserAccount = null;

            try
            {
                using (TrickTakingMissionsBDEntities context = new TrickTakingMissionsBDEntities())
                {
                    IQueryable<User> query = from user in context.User
                                             where user.Username == username && user.Status == ActiveUserStatus
                                             select user;
                    User foundUser = query.FirstOrDefault();

                    if (foundUser != null)
                    {
                        foundUserAccount = MapToDomainModel(foundUser);
                    }
                }
            }
            catch (EntityException ex)
            {
                _logger.Error(ex, GetUserByUsernameEntityFailureTemplate, username);
                throw new InvalidOperationException(DatabaseConnectionFailureMessage, ex);
            }
            catch (SqlException ex)
            {
                _logger.Error(ex, GetUserByUsernameSqlFailureTemplate, username);
                throw new InvalidOperationException(DatabaseQueryFailureMessage, ex);
            }

            return foundUserAccount;
        }

        public void UpdateLastLogin(int userId)
        {
            try
            {
                using (TrickTakingMissionsBDEntities context = CreateLoginContext())
                {
                    User user = context.User.Find(userId);
                    if (user != null)
                    {
                        user.LastLoginAt = DateTime.UtcNow;
                        context.SaveChanges();
                    }
                }
            }
            catch (DbUpdateException ex)
            {
                _logger.Error(LoginStorageFailureTemplate, nameof(UpdateLastLogin), ex.GetType().Name);
                throw new UserAccountStorageException(UpdateUserSessionFailureMessage, ex);
            }
            catch (EntityException ex)
            {
                _logger.Error(LoginStorageFailureTemplate, nameof(UpdateLastLogin), ex.GetType().Name);
                throw new UserAccountStorageException(UpdateUserSessionFailureMessage, ex);
            }
            catch (SqlException ex)
            {
                _logger.Error(LoginStorageFailureTemplate, nameof(UpdateLastLogin), ex.GetType().Name);
                throw new UserAccountStorageException(UpdateUserSessionFailureMessage, ex);
            }
            catch (ConfigurationErrorsException ex)
            {
                _logger.Error(LoginStorageFailureTemplate, nameof(UpdateLastLogin), ex.GetType().Name);
                throw new UserAccountStorageException(UpdateUserSessionFailureMessage, ex);
            }
        }

        private TrickTakingMissionsBDEntities CreateLoginContext()
        {
            TrickTakingMissionsBDEntities context;
            try
            {
                context = _createLoginContext();
            }
            catch (InvalidOperationException ex)
            {
                _logger.Error(LoginStorageFailureTemplate, nameof(CreateLoginContext), ex.GetType().Name);
                throw new UserAccountStorageException(DatabaseConnectionFailureMessage, ex);
            }
            return context;
        }

        private static void UpdateInitialDisplayName(TrickTakingMissionsBDEntities context, int accountUserId,
            string displayName)
        {
            PlayerProfile profile = context.PlayerProfile.Find(accountUserId);
            if (profile != null)
            {
                profile.DisplayName = displayName;
                context.SaveChanges();
            }
        }

        public int CreateUser(UserAccount user, string displayName)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            int createdUserId = 0;

            try
            {
                using (TrickTakingMissionsBDEntities context = new TrickTakingMissionsBDEntities())
                {
                    User userEntity = new User
                    {
                        Username = user.Username,
                        Email = user.Email,
                        PasswordHash = user.PasswordHash,
                        Status = user.Status,
                        CreatedAt = user.CreatedAt
                    };

                    context.User.Add(userEntity);
                    context.SaveChanges();

                    if (!string.IsNullOrWhiteSpace(displayName) && !string.Equals(displayName, user.Username,
                        StringComparison.Ordinal))
                    {
                        UpdateOptionalDisplayName(context, userEntity.IdUser, displayName);
                    }

                    createdUserId = userEntity.IdUser;
                }
            }
            catch (DbUpdateException ex)
            {
                _logger.Error(ex, CreateUserDbUpdateFailureTemplate, user.Username);
                throw new InvalidOperationException(InsertUserRecordsFailureMessage, ex);
            }
            catch (EntityException ex)
            {
                _logger.Error(ex, CreateUserEntityFailureTemplate, user.Username);
                throw new InvalidOperationException(DatabaseConnectionFailureMessage, ex);
            }
            catch (SqlException ex)
            {
                _logger.Error(ex, CreateUserSqlFailureTemplate, user.Username);
                throw new InvalidOperationException(ExecuteInsertQueryFailureMessage, ex);
            }

            return createdUserId;
        }

        private static void UpdateOptionalDisplayName(TrickTakingMissionsBDEntities context, int userId,
            string displayName)
        {
            PlayerProfile profile = context.PlayerProfile.Find(userId);
            if (profile != null)
            {
                profile.DisplayName = displayName;
                context.SaveChanges();
            }
        }

        public bool HasDeactivatedAccount(int userId)
        {
            UserAccount account = GetUserById(userId);
            bool isDeactivated = false;
            if (account != null)
            {
                AccountAnonymizationOutcome receipt = new AccountDeletionRepository().AnonymizeAccount(userId,
                    account.PasswordHash);
                isDeactivated = receipt.Status == AccountDeletionStatus.Deleted;
            }

            return isDeactivated;
        }

        private static UserAccount MapToDomainModel(User entity)
        {
            return new UserAccount
            {
                IdUser = entity.IdUser,
                Username = entity.Username,
                Email = entity.Email,
                PasswordHash = entity.PasswordHash,
                Status = entity.Status,
                CreatedAt = entity.CreatedAt,
                LastLoginAt = entity.LastLoginAt
            };
        }
    }
}
