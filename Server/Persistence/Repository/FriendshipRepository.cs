using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Application.Models.Friendship;
using Application.Ports;
using Persistence.Entities;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Persistence.Repository
{
    /// <summary>
    /// Persists social relationships, friend requests, and player blocks through Entity Framework.
    /// </summary>
    public sealed class FriendshipRepository : IFriendshipRepository
    {
        private const int ActiveAccountPairCount = 2;
        private const byte PendingFriendshipStatus = 1;
        private const byte AcceptedFriendshipStatus = 2;
        private const byte OnlineUserStatus = 1;
        private const byte ActiveFriendUserStatus = 1;
        private const string PrimaryUserNavigationProperty = "User";
        private const string SecondaryUserNavigationProperty = "User1";
        private const string BlockPlayerDbUpdateFailureTemplate =
            "Database update failed while blocking player {BlockedId} by blocker {BlockerId}.";
        private const string BlockPlayerEntityFailureTemplate =
            "Entity Framework connection failed while blocking player {BlockedId} by blocker {BlockerId}.";
        private const string BlockPlayerSqlFailureTemplate =
            "SQL execution failed while blocking player {BlockedId} by blocker {BlockerId}.";

        private const string CreateFriendRequestDbUpdateFailureTemplate =
            "Database update failed while creating friend request from user {SenderUserId} to user {ReceiverUserId}.";
        private const string CreateFriendRequestEntityFailureTemplate =
            "Entity Framework connection failed while creating friend request from user {SenderUserId} to " +
            "user {ReceiverUserId}.";
        private const string CreateFriendRequestSqlFailureTemplate =
            "SQL execution failed while inserting friend request from user {SenderUserId} to user {ReceiverUserId}.";

        private const string DeleteFriendshipDbUpdateFailureTemplate =
            "Database update failed while deleting friendship between user {FirstUserId} and user {SecondUserId}.";
        private const string DeleteFriendshipEntityFailureTemplate =
            "Entity Framework connection failed while deleting friendship between user {FirstUserId} and " +
            "user {SecondUserId}.";
        private const string DeleteFriendshipSqlFailureTemplate =
            "SQL execution failed while executing friendship deletion between user {FirstUserId} and " +
            "user {SecondUserId}.";

        private const string GetFriendshipEntityFailureTemplate =
            "Entity Framework connection failed while querying friendship record between user {FirstUserId} and " +
            "user {SecondUserId}.";
        private const string GetFriendshipSqlFailureTemplate =
            "SQL execution failed while querying friendship record between user {FirstUserId} and " +
            "user {SecondUserId}.";

        private const string GetFriendsListEntityFailureTemplate =
            "Entity Framework connection failed while querying friends list for user {UserId}.";
        private const string GetFriendsListSqlFailureTemplate =
            "SQL execution failed while querying friends list in database for user {UserId}.";

        private const string GetPendingRequestsEntityFailureTemplate =
            "Entity Framework connection failed while querying pending friend requests for user {UserId}.";
        private const string GetPendingRequestsSqlFailureTemplate =
            "SQL execution failed while querying pending friend requests for user {UserId}.";

        private const string GetSentRequestsEntityFailureTemplate =
            "Entity Framework connection failed while querying sent friend requests for user {UserId}.";
        private const string GetSentRequestsSqlFailureTemplate =
            "SQL execution failed while querying sent friend requests for user {UserId}.";

        private const string IsPlayerBlockedEntityFailureTemplate =
            "Entity Framework connection failed while querying player block status between user {PlayerAId} and " +
            "user {PlayerBId}.";
        private const string IsPlayerBlockedSqlFailureTemplate =
            "SQL execution failed while querying player block status between user {PlayerAId} and user {PlayerBId}.";

        private const string RemoveFriendshipDbUpdateFailureTemplate =
            "Database update failed while removing friendship between user {FirstUserId} and user {SecondUserId}.";
        private const string RemoveFriendshipEntityFailureTemplate =
            "Entity Framework connection failed while removing friendship between user {FirstUserId} and " +
            "user {SecondUserId}.";
        private const string RemoveFriendshipSqlFailureTemplate =
            "SQL execution failed while removing friendship in database between user {FirstUserId} and " +
            "user {SecondUserId}.";

        private const string UnblockPlayerDbUpdateFailureTemplate =
            "Database update failed while removing player block for {BlockedId} by blocker {BlockerId}.";
        private const string UnblockPlayerEntityFailureTemplate =
            "Entity Framework connection failed while removing player block for {BlockedId} by blocker {BlockerId}.";
        private const string UnblockPlayerSqlFailureTemplate =
            "SQL execution failed while executing unblock operation for {BlockedId} by blocker {BlockerId}.";

        private const string UpdateFriendshipStatusDbUpdateFailureTemplate =
            "Database update failed while updating friendship status to {Status} between user {FirstUserId} and " +
            "user {SecondUserId}.";
        private const string UpdateFriendshipStatusEntityFailureTemplate =
            "Entity Framework connection failed while updating friendship status to {Status} between " +
            "user {FirstUserId} and user {SecondUserId}.";
        private const string UpdateFriendshipStatusSqlFailureTemplate =
            "SQL execution failed while executing friendship status update to {Status} between " +
            "user {FirstUserId} and user {SecondUserId}.";

        private const string DatabaseConnectionFailureMessage = "Failed to connect to the database.";
        private const string SavePlayerBlockFailureMessage = "Failed to save player block in the database.";
        private const string ExecuteBlockOperationFailureMessage = "Failed to execute block operation in the database.";
        private const string CreateFriendRequestFailureMessage = "Failed to create friend request in the database.";
        private const string InsertFriendRequestFailureMessage = "Failed to insert friend request in the database.";
        private const string DeleteFriendshipFailureMessage = "Failed to delete friendship from the database.";
        private const string ExecuteFriendshipDeletionFailureMessage =
            "Failed to execute friendship deletion in the database.";
        private const string QueryFriendshipRecordFailureMessage =
            "Failed to query friendship record in the database.";
        private const string QueryFriendsListFailureMessage = "Failed to query friends list in the database.";
        private const string QueryPendingRequestsFailureMessage = "Failed to query pending friend requests.";
        private const string QuerySentRequestsFailureMessage = "Failed to query sent friend requests.";
        private const string QueryPlayerBlockStatusFailureMessage = "Failed to query player block status.";
        private const string RemoveFriendshipFailureMessage = "Failed to remove friendship from the database.";
        private const string ExecuteFriendshipRemovalFailureMessage =
            "Failed to execute friendship removal in the database.";
        private const string RemovePlayerBlockFailureMessage = "Failed to remove player block from the database.";
        private const string ExecuteUnblockOperationFailureMessage =
            "Failed to execute unblock operation in the database.";
        private const string UpdateFriendshipStatusFailureMessage =
            "Failed to update friendship status in the database.";
        private const string ExecuteStatusUpdateFailureMessage = "Failed to execute status update in the database.";

        private readonly Func<TrickTakingMissionsBDEntities> _createContext;
        private readonly ILoggerService _logger;
        private readonly IDatabaseRecoveryMonitor _recoveryMonitor;

        public FriendshipRepository(ILoggerService logger, IDatabaseRecoveryMonitor recoveryMonitor,
            Func<TrickTakingMissionsBDEntities> createContext = null)
        {
            _logger = logger;
            _recoveryMonitor = recoveryMonitor;
            _createContext = createContext ?? PersistenceSqlConnection.CreateBoundedContext;
        }

        public void BlockPlayer(int blockerId, int blockedId)
        {
            ExecuteInContext(context => ApplyPlayerBlock(context, blockerId, blockedId), new DatabaseFailureMetadata
            {
                DbUpdateTemplate = BlockPlayerDbUpdateFailureTemplate,
                DbUpdateFailureMessage = SavePlayerBlockFailureMessage,
                EntityTemplate = BlockPlayerEntityFailureTemplate,
                SqlTemplate = BlockPlayerSqlFailureTemplate,
                SqlFailureMessage = ExecuteBlockOperationFailureMessage,
                LogArguments = new object[] { blockedId, blockerId }
            });
        }

        public async Task CreateFriendRequestAsync(int senderUserId, int receiverUserId)
        {
            await ExecuteInContextAsync(context => InsertFriendRequestAsync(context, senderUserId, receiverUserId),
                new DatabaseFailureMetadata
                {
                    DbUpdateTemplate = CreateFriendRequestDbUpdateFailureTemplate,
                    DbUpdateFailureMessage = CreateFriendRequestFailureMessage,
                    EntityTemplate = CreateFriendRequestEntityFailureTemplate,
                    SqlTemplate = CreateFriendRequestSqlFailureTemplate,
                    SqlFailureMessage = InsertFriendRequestFailureMessage,
                    LogArguments = new object[] { senderUserId, receiverUserId }
                });
        }

        public async Task DeleteFriendshipAsync(int firstUserId, int secondUserId)
        {
            FriendshipPairKey pairKey = FriendshipPairKey.Create(firstUserId, secondUserId);
            await ExecuteInContextAsync(context => DeleteExistingFriendshipAsync(context, pairKey),
                new DatabaseFailureMetadata
                {
                    DbUpdateTemplate = DeleteFriendshipDbUpdateFailureTemplate,
                    DbUpdateFailureMessage = DeleteFriendshipFailureMessage,
                    EntityTemplate = DeleteFriendshipEntityFailureTemplate,
                    SqlTemplate = DeleteFriendshipSqlFailureTemplate,
                    SqlFailureMessage = ExecuteFriendshipDeletionFailureMessage,
                    LogArguments = new object[] { firstUserId, secondUserId }
                });
        }

        public Task<FriendshipRecordData> GetFriendshipAsync(int firstUserId, int secondUserId)
        {
            FriendshipPairKey pairKey = FriendshipPairKey.Create(firstUserId, secondUserId);
            return ExecuteInContextAsync(context => QueryFriendshipRecordAsync(context, pairKey),
                new DatabaseFailureMetadata
                {
                    EntityTemplate = GetFriendshipEntityFailureTemplate,
                    SqlTemplate = GetFriendshipSqlFailureTemplate,
                    SqlFailureMessage = QueryFriendshipRecordFailureMessage,
                    LogArguments = new object[] { firstUserId, secondUserId }
                });
        }

        public List<FriendSummaryData> GetFriendsListByUserId(int userId)
        {
            return ExecuteInContext(context => QueryFriendsList(context, userId), new DatabaseFailureMetadata
            {
                EntityTemplate = GetFriendsListEntityFailureTemplate,
                SqlTemplate = GetFriendsListSqlFailureTemplate,
                SqlFailureMessage = QueryFriendsListFailureMessage,
                LogArguments = new object[] { userId }
            });
        }

        public Task<List<FriendRequestData>> GetPendingFriendRequestsByUserIdAsync(int userId)
        {
            return GetFriendRequestsByDirectionAsync(userId, false);
        }

        public Task<List<FriendRequestData>> GetSentFriendRequestsByUserIdAsync(int userId)
        {
            return GetFriendRequestsByDirectionAsync(userId, true);
        }

        public bool IsPlayerBlockedByPlayerA(int playerAId, int playerBId)
        {
            return ExecuteInContext(context => HasPlayerBlockBetween(context, playerAId, playerBId),
                new DatabaseFailureMetadata
                {
                    EntityTemplate = IsPlayerBlockedEntityFailureTemplate,
                    SqlTemplate = IsPlayerBlockedSqlFailureTemplate,
                    SqlFailureMessage = QueryPlayerBlockStatusFailureMessage,
                    LogArguments = new object[] { playerAId, playerBId }
                });
        }

        public void RemoveFriendship(int firstUserId, int secondUserId)
        {
            ExecuteInContext(context => RemoveFriendshipAndSave(context, firstUserId, secondUserId),
                new DatabaseFailureMetadata
                {
                    DbUpdateTemplate = RemoveFriendshipDbUpdateFailureTemplate,
                    DbUpdateFailureMessage = RemoveFriendshipFailureMessage,
                    EntityTemplate = RemoveFriendshipEntityFailureTemplate,
                    SqlTemplate = RemoveFriendshipSqlFailureTemplate,
                    SqlFailureMessage = ExecuteFriendshipRemovalFailureMessage,
                    LogArguments = new object[] { firstUserId, secondUserId }
                });
        }

        public void UnblockPlayer(int blockerId, int blockedId)
        {
            ExecuteInContext(context => RemovePlayerBlockAndSave(context, blockerId, blockedId),
                new DatabaseFailureMetadata
                {
                    DbUpdateTemplate = UnblockPlayerDbUpdateFailureTemplate,
                    DbUpdateFailureMessage = RemovePlayerBlockFailureMessage,
                    EntityTemplate = UnblockPlayerEntityFailureTemplate,
                    SqlTemplate = UnblockPlayerSqlFailureTemplate,
                    SqlFailureMessage = ExecuteUnblockOperationFailureMessage,
                    LogArguments = new object[] { blockedId, blockerId }
                });
        }

        public async Task UpdateFriendshipStatusAsync(int firstUserId, int secondUserId, byte status)
        {
            FriendshipPairKey pairKey = FriendshipPairKey.Create(firstUserId, secondUserId);
            await ExecuteInContextAsync(context => ApplyFriendshipStatusUpdateAsync(context, pairKey, status),
                new DatabaseFailureMetadata
                {
                    DbUpdateTemplate = UpdateFriendshipStatusDbUpdateFailureTemplate,
                    DbUpdateFailureMessage = UpdateFriendshipStatusFailureMessage,
                    EntityTemplate = UpdateFriendshipStatusEntityFailureTemplate,
                    SqlTemplate = UpdateFriendshipStatusSqlFailureTemplate,
                    SqlFailureMessage = ExecuteStatusUpdateFailureMessage,
                    LogArguments = new object[] { status, firstUserId, secondUserId }
                });
        }

        private Task<List<FriendRequestData>> GetFriendRequestsByDirectionAsync(int userId, bool isSentByUser)
        {
            DatabaseFailureMetadata metadata = new DatabaseFailureMetadata
            {
                EntityTemplate = isSentByUser
                    ? GetSentRequestsEntityFailureTemplate
                    : GetPendingRequestsEntityFailureTemplate,
                SqlTemplate = isSentByUser
                    ? GetSentRequestsSqlFailureTemplate
                    : GetPendingRequestsSqlFailureTemplate,
                SqlFailureMessage = isSentByUser
                    ? QuerySentRequestsFailureMessage
                    : QueryPendingRequestsFailureMessage,
                LogArguments = new object[] { userId }
            };
            return ExecuteInContextAsync(context => QueryFriendRequestsByDirectionAsync(context, userId, isSentByUser),
                metadata);
        }

        private T ExecuteInContext<T>(Func<TrickTakingMissionsBDEntities, T> operation,
            DatabaseFailureMetadata metadata)
        {
            T result;
            try
            {
                using (TrickTakingMissionsBDEntities context = _createContext())
                {
                    result = operation(context);
                }
            }
            catch (DbUpdateException ex)
            {
                if (string.IsNullOrEmpty(metadata.DbUpdateTemplate))
                {
                    throw;
                }

                throw TranslateDbUpdateFailure(ex, metadata);
            }
            catch (EntityException ex)
            {
                throw TranslateEntityFailure(ex, metadata);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlFailure(ex, metadata);
            }

            return result;
        }

        private async Task<T> ExecuteInContextAsync<T>(Func<TrickTakingMissionsBDEntities, Task<T>> operation,
            DatabaseFailureMetadata metadata)
        {
            T result;
            try
            {
                using (TrickTakingMissionsBDEntities context = _createContext())
                {
                    result = await operation(context);
                }
            }
            catch (DbUpdateException ex)
            {
                if (string.IsNullOrEmpty(metadata.DbUpdateTemplate))
                {
                    throw;
                }

                throw TranslateDbUpdateFailure(ex, metadata);
            }
            catch (EntityException ex)
            {
                throw TranslateEntityFailure(ex, metadata);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlFailure(ex, metadata);
            }

            return result;
        }

        private InvalidOperationException TranslateDbUpdateFailure(DbUpdateException exception,
            DatabaseFailureMetadata metadata)
        {
            _logger.Error(exception, metadata.DbUpdateTemplate, metadata.LogArguments);
            return new InvalidOperationException(metadata.DbUpdateFailureMessage, exception);
        }

        private InvalidOperationException TranslateEntityFailure(EntityException exception,
            DatabaseFailureMetadata metadata)
        {
            _logger.Error(exception, metadata.EntityTemplate, metadata.LogArguments);
            _recoveryMonitor.ReportFailure(exception);
            return new InvalidOperationException(DatabaseConnectionFailureMessage, exception);
        }

        private InvalidOperationException TranslateSqlFailure(SqlException exception,
            DatabaseFailureMetadata metadata)
        {
            _logger.Error(exception, metadata.SqlTemplate, metadata.LogArguments);
            _recoveryMonitor.ReportFailure(exception);
            return new InvalidOperationException(metadata.SqlFailureMessage, exception);
        }

        private static int ApplyPlayerBlock(TrickTakingMissionsBDEntities context, int blockerId, int blockedId)
        {
            int affectedRows;
            using (DbContextTransaction transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                EnsureActiveAccountPair(GetActiveAccountPair(context, blockerId, blockedId).Count());
                PlayerBlock existingBlock = context.PlayerBlock.Find(blockerId, blockedId);
                if (existingBlock == null)
                {
                    PlayerBlock newBlock = new PlayerBlock
                    {
                        IdBlockerUser = blockerId,
                        IdBlockedUser = blockedId,
                        CreatedAt = DateTime.UtcNow
                    };
                    context.PlayerBlock.Add(newBlock);
                }

                RemoveExistingFriendshipInContext(context, blockerId, blockedId);
                affectedRows = context.SaveChanges();
                transaction.Commit();
            }

            return affectedRows;
        }

        private static async Task<int> InsertFriendRequestAsync(TrickTakingMissionsBDEntities context,
            int senderUserId, int receiverUserId)
        {
            FriendshipPairKey pairKey = FriendshipPairKey.Create(senderUserId, receiverUserId);
            bool isRequestedByLow = senderUserId == pairKey.IdUserLow;
            int affectedRows;
            using (DbContextTransaction transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                int activeAccounts = await GetActiveAccountPair(context, pairKey.IdUserLow, pairKey.IdUserHigh)
                    .CountAsync();
                EnsureActiveAccountPair(activeAccounts);
                Friendship newFriendship = new Friendship
                {
                    IdUserLow = pairKey.IdUserLow,
                    IdUserHigh = pairKey.IdUserHigh,
                    RequestedByLow = isRequestedByLow,
                    Status = PendingFriendshipStatus,
                    RequestedAt = DateTime.UtcNow,
                    RespondedAt = null
                };
                context.Friendship.Add(newFriendship);
                affectedRows = await context.SaveChangesAsync();
                transaction.Commit();
            }

            return affectedRows;
        }

        private static async Task<int> DeleteExistingFriendshipAsync(TrickTakingMissionsBDEntities context,
            FriendshipPairKey pairKey)
        {
            int affectedRows = 0;
            Friendship entity = await context.Friendship.FindAsync(pairKey.IdUserLow, pairKey.IdUserHigh);
            if (entity != null)
            {
                context.Friendship.Remove(entity);
                affectedRows = await context.SaveChangesAsync();
            }

            return affectedRows;
        }

        private static async Task<FriendshipRecordData> QueryFriendshipRecordAsync(
            TrickTakingMissionsBDEntities context, FriendshipPairKey pairKey)
        {
            Friendship entity = await context.Friendship.FindAsync(pairKey.IdUserLow, pairKey.IdUserHigh);
            return entity == null ? null : MapToFriendshipRecordData(entity);
        }

        private static List<FriendSummaryData> QueryFriendsList(TrickTakingMissionsBDEntities context, int userId)
        {
            List<FriendSummaryData> friends = new List<FriendSummaryData>();
            IQueryable<Friendship> query =
                from friendship in context.Friendship.Include(PrimaryUserNavigationProperty)
                    .Include(SecondaryUserNavigationProperty)
                where friendship.Status == AcceptedFriendshipStatus
                    && (friendship.IdUserLow == userId || friendship.IdUserHigh == userId)
                    && friendship.User.Status == ActiveFriendUserStatus
                    && friendship.User1.Status == ActiveFriendUserStatus
                select friendship;
            List<Friendship> entities = query.ToList();
            foreach (Friendship entity in entities)
            {
                friends.Add(MapToFriendSummary(entity, userId));
            }

            return friends;
        }

        private static async Task<List<FriendRequestData>> QueryFriendRequestsByDirectionAsync(
            TrickTakingMissionsBDEntities context, int userId, bool isSentByUser)
        {
            List<FriendRequestData> requests = new List<FriendRequestData>();
            IQueryable<Friendship> query =
                from friendship in context.Friendship.Include(PrimaryUserNavigationProperty)
                    .Include(SecondaryUserNavigationProperty)
                where friendship.Status == PendingFriendshipStatus
                    && ((friendship.IdUserLow == userId && friendship.RequestedByLow == isSentByUser)
                        || (friendship.IdUserHigh == userId && friendship.RequestedByLow != isSentByUser))
                    && friendship.User.Status == ActiveFriendUserStatus
                    && friendship.User1.Status == ActiveFriendUserStatus
                select friendship;
            List<Friendship> entities = await query.ToListAsync();
            foreach (Friendship entity in entities)
            {
                requests.Add(MapToFriendRequestData(entity));
            }

            return requests;
        }

        private static bool HasPlayerBlockBetween(TrickTakingMissionsBDEntities context, int playerAId, int playerBId)
        {
            IQueryable<PlayerBlock> query =
                from block in context.PlayerBlock
                where (block.IdBlockerUser == playerAId && block.IdBlockedUser == playerBId)
                    || (block.IdBlockerUser == playerBId && block.IdBlockedUser == playerAId)
                select block;
            return query.FirstOrDefault() != null;
        }

        private static int RemoveFriendshipAndSave(TrickTakingMissionsBDEntities context, int firstUserId,
            int secondUserId)
        {
            RemoveExistingFriendshipInContext(context, firstUserId, secondUserId);
            return context.SaveChanges();
        }

        private static int RemovePlayerBlockAndSave(TrickTakingMissionsBDEntities context, int blockerId, int blockedId)
        {
            int affectedRows = 0;
            PlayerBlock existingBlock = context.PlayerBlock.Find(blockerId, blockedId);
            if (existingBlock != null)
            {
                context.PlayerBlock.Remove(existingBlock);
                affectedRows = context.SaveChanges();
            }

            return affectedRows;
        }

        private static async Task<int> ApplyFriendshipStatusUpdateAsync(TrickTakingMissionsBDEntities context,
            FriendshipPairKey pairKey, byte status)
        {
            int affectedRows = 0;
            Friendship entity = await context.Friendship.FindAsync(pairKey.IdUserLow, pairKey.IdUserHigh);
            if (entity != null)
            {
                entity.Status = status;
                entity.RespondedAt = DateTime.UtcNow;
                affectedRows = await context.SaveChangesAsync();
            }

            return affectedRows;
        }

        private static FriendSummaryData MapToFriendSummary(Friendship entity, int currentUserId)
        {
            User friendUser = entity.IdUserLow == currentUserId
                ? entity.User1
                : entity.User;

            return new FriendSummaryData
            {
                IdUser = friendUser.IdUser,
                Username = friendUser.Username,
                IsOnline = friendUser.Status == OnlineUserStatus
            };
        }

        private static FriendRequestData MapToFriendRequestData(Friendship entity)
        {
            User senderUser = entity.RequestedByLow
                ? entity.User
                : entity.User1;
            User receiverUser = entity.RequestedByLow
                ? entity.User1
                : entity.User;

            return new FriendRequestData
            {
                SenderIdUser = senderUser.IdUser,
                SenderUsername = senderUser.Username,
                ReceiverIdUser = receiverUser.IdUser,
                ReceiverUsername = receiverUser.Username,
                Status = entity.Status,
                RequestDate = entity.RequestedAt
            };
        }

        private static FriendshipRecordData MapToFriendshipRecordData(Friendship entity)
        {
            return new FriendshipRecordData
            {
                IdUserLow = entity.IdUserLow,
                IdUserHigh = entity.IdUserHigh,
                Status = entity.Status,
                IsRequestedByLow = entity.RequestedByLow,
                RequestedAt = entity.RequestedAt,
                RespondedAt = entity.RespondedAt
            };
        }

        private static IQueryable<User> GetActiveAccountPair(TrickTakingMissionsBDEntities context,
            int firstUserId, int secondUserId)
        {
            return context.User.Where(account => (account.IdUser == firstUserId || account.IdUser == secondUserId) &&
                account.Status == ActiveFriendUserStatus);
        }

        private static void EnsureActiveAccountPair(int activeAccountCount)
        {
            if (activeAccountCount != ActiveAccountPairCount)
            {
                throw new InvalidOperationException(CreateFriendRequestFailureMessage);
            }
        }

        private static void RemoveExistingFriendshipInContext(TrickTakingMissionsBDEntities context,
            int firstUserId, int secondUserId)
        {
            FriendshipPairKey pairKey = FriendshipPairKey.Create(firstUserId, secondUserId);
            Friendship existingFriendship = context.Friendship.Find(pairKey.IdUserLow, pairKey.IdUserHigh);
            if (existingFriendship != null)
            {
                context.Friendship.Remove(existingFriendship);
            }
        }

        private readonly struct FriendshipPairKey
        {
            private FriendshipPairKey(int idUserLow, int idUserHigh)
            {
                IdUserLow = idUserLow;
                IdUserHigh = idUserHigh;
            }

            public int IdUserLow { get; }

            public int IdUserHigh { get; }

            public static FriendshipPairKey Create(int firstUserId, int secondUserId)
            {
                return new FriendshipPairKey(Math.Min(firstUserId, secondUserId),
                    Math.Max(firstUserId, secondUserId));
            }
        }

        private sealed class DatabaseFailureMetadata
        {
            public string DbUpdateTemplate { get; set; }

            public string DbUpdateFailureMessage { get; set; }

            public string EntityTemplate { get; set; }

            public string SqlTemplate { get; set; }

            public string SqlFailureMessage { get; set; }

            public object[] LogArguments { get; set; }
        }
    }
}
