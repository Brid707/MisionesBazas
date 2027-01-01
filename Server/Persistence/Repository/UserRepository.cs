using System;
using System.Configuration;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Linq.Expressions;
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
        private const string AccountStorageFailureTemplate =
            "Account storage failed. Operation={Operation}; ExceptionType={ExceptionType}.";
        private const string DatabaseConnectionFailureMessage = "Failed to connect to the database.";
        private const string DatabaseQueryFailureMessage = "Failed to execute query in the database.";
        private const string UpdateUserSessionFailureMessage = "Failed to update user session in the database.";
        private const string InsertUserRecordsFailureMessage =
            "Failed to insert user account records into the database.";
        private const string ExecuteInsertQueryFailureMessage = "Failed to execute insert query in the database.";
        private const string AccountDeletionRepositoryUnavailableMessage =
            "Account deletion repository dependency was not provided.";

        private readonly ILoggerService _logger;
        private readonly Func<TrickTakingMissionsBDEntities> _createContext;
        private readonly IAccountDeletionRepository _accountDeletionRepository;
        private readonly IDatabaseRecoveryMonitor _recoveryMonitor;

        public UserRepository(ILoggerService logger, IAccountDeletionRepository accountDeletionRepository,
            IDatabaseRecoveryMonitor recoveryMonitor)
        {
            _logger = logger;
            _recoveryMonitor = recoveryMonitor;
            _accountDeletionRepository = accountDeletionRepository
                ?? throw new ArgumentNullException(nameof(accountDeletionRepository));
            _createContext = () => new TrickTakingMissionsBDEntities();
        }

        internal UserRepository(ILoggerService logger, Func<TrickTakingMissionsBDEntities> createContext,
            IDatabaseRecoveryMonitor recoveryMonitor)
        {
            _logger = logger;
            _createContext = createContext;
            _recoveryMonitor = recoveryMonitor;
        }

        public UserAccount GetUserByEmail(string email)
        {
            return FindActiveAccount(user => user.Email == email, nameof(GetUserByEmail));
        }

        public UserAccount GetUserById(int userId)
        {
            return ExecuteStorageOperation(context => FindActiveAccountById(context, userId),
                CreateReadFailurePolicy(nameof(GetUserById)));
        }

        public UserAccount GetUserByUsername(string username)
        {
            return FindActiveAccount(user => user.Username == username, nameof(GetUserByUsername));
        }

        public void UpdateLastLogin(int userId)
        {
            ExecuteStorageOperation(context => SaveLastLoginTimestamp(context, userId),
                CreateSessionUpdateFailurePolicy(nameof(UpdateLastLogin)));
        }

        public int CreateUser(UserAccount user, string displayName)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            return ExecuteStorageOperation(context => InsertUserAccount(context, user, displayName),
                CreateInsertFailurePolicy(nameof(CreateUser)));
        }

        public bool HasDeactivatedAccount(int userId)
        {
            if (_accountDeletionRepository == null)
            {
                throw new InvalidOperationException(AccountDeletionRepositoryUnavailableMessage);
            }

            UserAccount account = GetUserById(userId);
            bool isDeactivated = false;
            if (account != null)
            {
                AccountAnonymizationOutcome receipt = _accountDeletionRepository.AnonymizeAccount(userId,
                    account.PasswordHash);
                isDeactivated = receipt.Status == AccountDeletionStatus.Deleted;
            }

            return isDeactivated;
        }

        private UserAccount FindActiveAccount(Expression<Func<User, bool>> predicate, string operationName)
        {
            return ExecuteStorageOperation(context => QueryActiveAccount(context, predicate),
                CreateReadFailurePolicy(operationName));
        }

        private static UserAccount QueryActiveAccount(TrickTakingMissionsBDEntities context,
            Expression<Func<User, bool>> predicate)
        {
            User foundUser = context.User
                .Where(user => user.Status == ActiveUserStatus)
                .FirstOrDefault(predicate);
            return foundUser == null ? null : MapToDomainModel(foundUser);
        }

        private static UserAccount FindActiveAccountById(TrickTakingMissionsBDEntities context, int userId)
        {
            User foundUser = context.User.Find(userId);
            return foundUser != null && foundUser.Status == ActiveUserStatus
                ? MapToDomainModel(foundUser)
                : null;
        }

        private static int SaveLastLoginTimestamp(TrickTakingMissionsBDEntities context, int userId)
        {
            int affectedRows = 0;
            User user = context.User.Find(userId);
            if (user != null)
            {
                user.LastLoginAt = DateTime.UtcNow;
                affectedRows = context.SaveChanges();
            }

            return affectedRows;
        }

        private static int InsertUserAccount(TrickTakingMissionsBDEntities context, UserAccount user,
            string displayName)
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
            if (!string.IsNullOrWhiteSpace(displayName) &&
                !string.Equals(displayName, user.Username, StringComparison.Ordinal))
            {
                UpdateOptionalDisplayName(context, userEntity.IdUser, displayName);
            }

            return userEntity.IdUser;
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

        private T ExecuteStorageOperation<T>(Func<TrickTakingMissionsBDEntities, T> operation,
            StorageOperationFailurePolicy failurePolicy)
        {
            T result;
            try
            {
                using (TrickTakingMissionsBDEntities context = CreateContext())
                {
                    result = operation(context);
                }
            }
            catch (DbUpdateException ex)
            {
                throw TranslateFailure(ex, failurePolicy.OperationName, failurePolicy.UpdateFailureMessage);
            }
            catch (EntityException ex)
            {
                throw TranslateFailure(ex, failurePolicy.OperationName, failurePolicy.ConnectionFailureMessage);
            }
            catch (SqlException ex)
            {
                throw TranslateFailure(ex, failurePolicy.OperationName, failurePolicy.QueryFailureMessage);
            }
            catch (ConfigurationErrorsException ex)
            {
                throw TranslateFailure(ex, failurePolicy.OperationName, failurePolicy.ConnectionFailureMessage);
            }

            return result;
        }

        private TrickTakingMissionsBDEntities CreateContext()
        {
            TrickTakingMissionsBDEntities context;
            try
            {
                context = _createContext();
            }
            catch (InvalidOperationException ex)
            {
                throw TranslateFailure(ex, nameof(CreateContext), DatabaseConnectionFailureMessage);
            }

            return context;
        }

        private UserAccountStorageException TranslateFailure(Exception failure, string operationName,
            string failureMessage)
        {
            _logger.Error(failure, AccountStorageFailureTemplate, operationName, failure.GetType().Name);
            _recoveryMonitor.ReportFailure(failure);
            return new UserAccountStorageException(failureMessage, failure);
        }

        private static StorageOperationFailurePolicy CreateReadFailurePolicy(string operationName)
        {
            return new StorageOperationFailurePolicy
            {
                OperationName = operationName,
                ConnectionFailureMessage = DatabaseConnectionFailureMessage,
                QueryFailureMessage = DatabaseQueryFailureMessage,
                UpdateFailureMessage = DatabaseQueryFailureMessage
            };
        }

        private static StorageOperationFailurePolicy CreateSessionUpdateFailurePolicy(string operationName)
        {
            return new StorageOperationFailurePolicy
            {
                OperationName = operationName,
                ConnectionFailureMessage = UpdateUserSessionFailureMessage,
                QueryFailureMessage = UpdateUserSessionFailureMessage,
                UpdateFailureMessage = UpdateUserSessionFailureMessage
            };
        }

        private static StorageOperationFailurePolicy CreateInsertFailurePolicy(string operationName)
        {
            return new StorageOperationFailurePolicy
            {
                OperationName = operationName,
                ConnectionFailureMessage = DatabaseConnectionFailureMessage,
                QueryFailureMessage = ExecuteInsertQueryFailureMessage,
                UpdateFailureMessage = InsertUserRecordsFailureMessage
            };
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

        private sealed class StorageOperationFailurePolicy
        {
            public string OperationName { get; set; }

            public string ConnectionFailureMessage { get; set; }

            public string QueryFailureMessage { get; set; }

            public string UpdateFailureMessage { get; set; }
        }
    }
}
