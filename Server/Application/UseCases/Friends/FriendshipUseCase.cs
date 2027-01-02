using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Application.Models;
using Application.Models.Friendship;
using Application.Ports;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Application.UseCases
{
    /// <summary>
    /// Coordinates player friendships, friend requests, blocks, and game invitation eligibility checks.
    /// </summary>
    public sealed class FriendshipUseCase : IFriendshipUseCase
    {
        private const byte PendingFriendshipStatus = 1;
        private const byte AcceptedFriendshipStatus = 2;

        private const string FriendshipValidationFailedTemplate =
            "Friendship operation rejected due to invalid user parameters for users {UserId1} and {UserId2}.";
        private const string SendFriendRequestInvalidParametersTemplate =
            "Friend request rejected due to invalid sender or target parameter from user {SenderUserId}.";
        private const string FriendRequestTargetUserNotFoundTemplate =
            "Cannot send friend request: target user {TargetUsername} was not found for sender {SenderUserId}.";
        private const string FriendRequestSelfTargetTemplate =
            "User {SenderUserId} cannot send a friend request to themselves.";
        private const string FriendRequestBlockedPlayerTemplate =
            "Cannot send friend request from user {SenderUserId} to user {ReceiverUserId} due to active block.";
        private const string FriendRequestAlreadyExistsTemplate =
            "Friend request rejected: friendship or pending request already exists between user {SenderUserId} " +
            "and user {ReceiverUserId}.";
        private const string FriendRequestNotFoundWarningTemplate =
            "Pending friend request was not found between receiver {ReceiverUserId} and sender {SenderUserId}.";

        private const string FriendRequestSentSuccessfullyTemplate =
            "Friend request sent successfully from user {SenderUserId} to user {ReceiverUserId}.";
        private const string FriendRequestAcceptedTemplate =
            "Friend request accepted by user {ReceiverUserId} from user {SenderUserId}.";
        private const string FriendRequestRejectedTemplate =
            "Friend request rejected by user {ReceiverUserId} from user {SenderUserId}.";
        private const string FriendRequestCancelledTemplate =
            "Friend request cancelled by sender {SenderUserId} for receiver {ReceiverUserId}.";
        private const string FriendRemovedSuccessfullyTemplate =
            "Friendship between user {UserId} and friend {FriendUserId} was removed.";
        private const string PlayerBlockedSuccessfullyTemplate =
            "Player {TargetUserId} was blocked by user {BlockerUserId}.";
        private const string PlayerUnblockedSuccessfullyTemplate =
            "Player {TargetUserId} was unblocked by user {BlockerUserId}.";
        private const string FriendshipActionPersistenceFailureTemplate =
            "Friendship action '{Action}' between users {SourceUserId} and {TargetUserId} " +
            "aborted due to database failure.";
        private const string SendFriendRequestPersistenceFailureTemplate =
            "Send friend request from user {SenderUserId} to '{TargetUsername}' aborted due to database failure.";
        private const string FriendshipQueryPersistenceFailureTemplate =
            "Retrieving '{QueryType}' for user {UserId} failed due to database failure.";

        private const string ActionAccept = "Accept";
        private const string ActionBlock = "Block";
        private const string ActionCancel = "Cancel";
        private const string ActionReject = "Reject";
        private const string ActionRemove = "Remove";
        private const string ActionUnblock = "Unblock";

        private const string QueryFriendsList = "FriendsList";
        private const string QueryPendingRequests = "PendingRequests";
        private const string QuerySentRequests = "SentRequests";

        private readonly IFriendshipRepository _friendshipRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILoggerService _logger;
        private readonly LastKnownAccountDataRegistry _lastKnownAccountData;

        public FriendshipUseCase(FriendshipDependencyContext dependencies, ILoggerService logger)
        {
            _friendshipRepository = dependencies.FriendshipRepository;
            _userRepository = dependencies.UserRepository;
            _lastKnownAccountData = dependencies.LastKnownAccountData;
            _logger = logger;
        }

        public bool CanSendGameInvitation(int senderUserId, int receiverUserId)
        {
            bool canSendInvitation = false;

            if (IsValidUserId(senderUserId) && IsValidUserId(receiverUserId) &&
                AreDistinctUserIds(senderUserId, receiverUserId))
            {
                try
                {
                    bool isBlocked = _friendshipRepository.IsPlayerBlockedByPlayerA(senderUserId, receiverUserId) ||
                        _friendshipRepository.IsPlayerBlockedByPlayerA(receiverUserId, senderUserId);
                    if (!isBlocked)
                    {
                        List<FriendSummaryData> senderFriends =
                            _friendshipRepository.GetFriendsListByUserId(senderUserId);
                        canSendInvitation = senderFriends != null &&
                            senderFriends.Exists(friend => friend.IdUser == receiverUserId);
                    }
                }
                catch (InvalidOperationException ex)
                {
                    _logger.Error(ex, FriendshipQueryPersistenceFailureTemplate, QueryFriendsList, senderUserId);

                    // Blocking a player also removes the friendship, so a last known friend is not blocked.
                    canSendInvitation = FindLastKnownFriends(senderUserId)
                        .Exists(friend => friend.IdUser == receiverUserId);
                }
            }

            return canSendInvitation;
        }

        public Task<FriendshipActionOutcome> AcceptFriendRequestAsync(int receiverUserId, int senderUserId)
        {
            UserPairActionContext context = UserPairActionContext.CreateReceiverOperation(receiverUserId,
                senderUserId, ActionAccept);
            return ExecuteUserPairActionAsync(context, () => ProcessAcceptRequestAsync(receiverUserId, senderUserId));
        }

        public FriendshipActionOutcome BlockPlayer(int blockerUserId, int targetUserId)
        {
            UserPairActionContext context = UserPairActionContext.CreateDirect(blockerUserId, targetUserId,
                ActionBlock);
            return ExecuteUserPairAction(context, () => ProcessBlockPlayer(blockerUserId, targetUserId));
        }

        public Task<FriendshipActionOutcome> CancelFriendRequestAsync(int senderUserId, int receiverUserId)
        {
            UserPairActionContext context = UserPairActionContext.CreateDirect(senderUserId, receiverUserId,
                ActionCancel);
            return ExecuteUserPairActionAsync(context,
                () => ProcessCancelPendingRequestAsync(senderUserId, receiverUserId));
        }

        public List<FriendSummaryData> GetFriendsListByUserId(int userId)
        {
            List<FriendSummaryData> friends = new List<FriendSummaryData>();

            if (IsValidUserId(userId))
            {
                try
                {
                    long observedRevision = _lastKnownAccountData.FriendLists.ReadRevision();
                    friends = _friendshipRepository.GetFriendsListByUserId(userId);
                    _lastKnownAccountData.FriendLists.Save(userId, friends.ToArray(), observedRevision);
                }
                catch (InvalidOperationException ex)
                {
                    _logger.Error(ex, FriendshipQueryPersistenceFailureTemplate, QueryFriendsList, userId);
                    FriendSummaryData[] lastKnownFriends = _lastKnownAccountData.FriendLists.Find(userId);
                    if (lastKnownFriends == null)
                    {
                        throw;
                    }
                    friends = lastKnownFriends.ToList();
                }
            }

            return friends;
        }

        private List<FriendSummaryData> FindLastKnownFriends(int userId)
        {
            FriendSummaryData[] friends = _lastKnownAccountData.FriendLists.Find(userId);
            return friends == null ? new List<FriendSummaryData>() : friends.ToList();
        }

        public Task<List<FriendRequestData>> GetPendingFriendRequestsByUserIdAsync(int userId)
        {
            return ExecuteFriendRequestsQueryAsync(userId, new FriendRequestQueryContext
            {
                QueryType = QueryPendingRequests,
                ReadRequestsAsync = _friendshipRepository.GetPendingFriendRequestsByUserIdAsync,
                LastKnownRequests = _lastKnownAccountData.PendingRequests
            });
        }

        public Task<List<FriendRequestData>> GetSentFriendRequestsByUserIdAsync(int userId)
        {
            return ExecuteFriendRequestsQueryAsync(userId, new FriendRequestQueryContext
            {
                QueryType = QuerySentRequests,
                ReadRequestsAsync = _friendshipRepository.GetSentFriendRequestsByUserIdAsync,
                LastKnownRequests = _lastKnownAccountData.SentRequests
            });
        }

        public Task<FriendshipActionOutcome> RejectFriendRequestAsync(int receiverUserId, int senderUserId)
        {
            UserPairActionContext context = UserPairActionContext.CreateReceiverOperation(receiverUserId,
                senderUserId, ActionReject);
            return ExecuteUserPairActionAsync(context,
                () => ProcessRejectPendingRequestAsync(receiverUserId, senderUserId));
        }

        public FriendshipActionOutcome RemoveFriend(int userId, int friendUserId)
        {
            UserPairActionContext context = UserPairActionContext.CreateDirect(userId, friendUserId, ActionRemove);
            return ExecuteUserPairAction(context, () => ProcessRemoveFriend(userId, friendUserId));
        }

        public async Task<FriendshipActionOutcome> SendFriendRequestAsync(int senderUserId, string targetUsername)
        {
            FriendshipActionOutcome friendshipActionOutcome;

            if (IsValidUserId(senderUserId) && !string.IsNullOrWhiteSpace(targetUsername))
            {
                string trimmedUsername = targetUsername.Trim();
                try
                {
                    friendshipActionOutcome = await ProcessSendFriendRequestAsync(senderUserId, trimmedUsername);
                }
                catch (InvalidOperationException ex)
                {
                    _logger.Error(ex, SendFriendRequestPersistenceFailureTemplate, senderUserId, trimmedUsername);
                    friendshipActionOutcome = CreateFriendshipActionOutcome(false,
                        FriendshipFailureReason.PersistenceFailure);
                }
            }
            else
            {
                _logger.Warning(SendFriendRequestInvalidParametersTemplate, senderUserId);
                friendshipActionOutcome = CreateFriendshipActionOutcome(false,
                    FriendshipFailureReason.ValidationFailed);
            }

            return friendshipActionOutcome;
        }

        public FriendshipActionOutcome UnblockPlayer(int blockerUserId, int targetUserId)
        {
            UserPairActionContext context = UserPairActionContext.CreateDirect(blockerUserId, targetUserId,
                ActionUnblock);
            return ExecuteUserPairAction(context, () => ProcessUnblockPlayer(blockerUserId, targetUserId));
        }

        private FriendshipActionOutcome ExecuteUserPairAction(UserPairActionContext context,
            Func<FriendshipActionOutcome> executeAction)
        {
            FriendshipActionOutcome friendshipActionOutcome;

            if (IsValidUserPair(context.FirstUserId, context.SecondUserId))
            {
                try
                {
                    friendshipActionOutcome = executeAction();
                }
                catch (InvalidOperationException ex)
                {
                    _logger.Error(ex, FriendshipActionPersistenceFailureTemplate, context.ActionName,
                        context.SourceUserId, context.TargetUserId);
                    friendshipActionOutcome = CreateFriendshipActionOutcome(false,
                        FriendshipFailureReason.PersistenceFailure);
                }
            }
            else
            {
                _logger.Warning(FriendshipValidationFailedTemplate, context.FirstUserId, context.SecondUserId);
                friendshipActionOutcome = CreateFriendshipActionOutcome(false,
                    FriendshipFailureReason.ValidationFailed);
            }

            return friendshipActionOutcome;
        }

        private async Task<FriendshipActionOutcome> ExecuteUserPairActionAsync(UserPairActionContext context,
            Func<Task<FriendshipActionOutcome>> executeActionAsync)
        {
            FriendshipActionOutcome friendshipActionOutcome;

            if (IsValidUserPair(context.FirstUserId, context.SecondUserId))
            {
                try
                {
                    friendshipActionOutcome = await executeActionAsync();
                }
                catch (InvalidOperationException ex)
                {
                    _logger.Error(ex, FriendshipActionPersistenceFailureTemplate, context.ActionName,
                        context.SourceUserId, context.TargetUserId);
                    friendshipActionOutcome = CreateFriendshipActionOutcome(false,
                        FriendshipFailureReason.PersistenceFailure);
                }
            }
            else
            {
                _logger.Warning(FriendshipValidationFailedTemplate, context.FirstUserId, context.SecondUserId);
                friendshipActionOutcome = CreateFriendshipActionOutcome(false,
                    FriendshipFailureReason.ValidationFailed);
            }

            return friendshipActionOutcome;
        }

        private async Task<List<FriendRequestData>> ExecuteFriendRequestsQueryAsync(int userId,
            FriendRequestQueryContext query)
        {
            List<FriendRequestData> friendRequests = new List<FriendRequestData>();

            if (IsValidUserId(userId))
            {
                try
                {
                    long observedRevision = query.LastKnownRequests.ReadRevision();
                    friendRequests = await query.ReadRequestsAsync(userId);
                    query.LastKnownRequests.Save(userId, friendRequests.ToArray(), observedRevision);
                }
                catch (InvalidOperationException ex)
                {
                    _logger.Error(ex, FriendshipQueryPersistenceFailureTemplate, query.QueryType, userId);
                    FriendRequestData[] lastKnownRequests = query.LastKnownRequests.Find(userId);
                    if (lastKnownRequests == null)
                    {
                        throw;
                    }

                    friendRequests = lastKnownRequests.ToList();
                }
            }

            return friendRequests;
        }

        private FriendshipActionOutcome ProcessBlockPlayer(int blockerUserId, int targetUserId)
        {
            _friendshipRepository.BlockPlayer(blockerUserId, targetUserId);
            _lastKnownAccountData.RemoveFriendship(blockerUserId, targetUserId);
            _lastKnownAccountData.RemoveFriendRequests(blockerUserId, targetUserId);
            _logger.Information(PlayerBlockedSuccessfullyTemplate, targetUserId, blockerUserId);
            return CreateFriendshipActionOutcome(true, FriendshipFailureReason.None);
        }

        private FriendshipActionOutcome ProcessRemoveFriend(int userId, int friendUserId)
        {
            _friendshipRepository.RemoveFriendship(userId, friendUserId);
            _lastKnownAccountData.RemoveFriendship(userId, friendUserId);
            _logger.Information(FriendRemovedSuccessfullyTemplate, userId, friendUserId);
            return CreateFriendshipActionOutcome(true, FriendshipFailureReason.None);
        }

        private FriendshipActionOutcome ProcessUnblockPlayer(int blockerUserId, int targetUserId)
        {
            _friendshipRepository.UnblockPlayer(blockerUserId, targetUserId);
            _logger.Information(PlayerUnblockedSuccessfullyTemplate, targetUserId, blockerUserId);
            return CreateFriendshipActionOutcome(true, FriendshipFailureReason.None);
        }

        private async Task<FriendshipActionOutcome> ProcessCancelPendingRequestAsync(int senderUserId,
            int receiverUserId)
        {
            FriendshipActionOutcome friendshipActionOutcome = await ProcessRemovePendingRequestAsync(receiverUserId,
                senderUserId);
            if (friendshipActionOutcome.IsSuccess)
            {
                _logger.Information(FriendRequestCancelledTemplate, senderUserId, receiverUserId);
            }

            return friendshipActionOutcome;
        }

        private async Task<FriendshipActionOutcome> ProcessRejectPendingRequestAsync(int receiverUserId,
            int senderUserId)
        {
            FriendshipActionOutcome friendshipActionOutcome = await ProcessRemovePendingRequestAsync(receiverUserId,
                senderUserId);
            if (friendshipActionOutcome.IsSuccess)
            {
                _logger.Information(FriendRequestRejectedTemplate, receiverUserId, senderUserId);
            }

            return friendshipActionOutcome;
        }

        private static bool IsPendingForReceiver(FriendshipRecordData friendshipRecordData, int receiverUserId)
        {
            bool isPendingForReceiver = false;

            if (friendshipRecordData != null && friendshipRecordData.Status == PendingFriendshipStatus)
            {
                int expectedReceiverUserId = friendshipRecordData.IsRequestedByLow
                    ? friendshipRecordData.IdUserHigh
                    : friendshipRecordData.IdUserLow;

                isPendingForReceiver = expectedReceiverUserId == receiverUserId;
            }

            return isPendingForReceiver;
        }

        private async Task<FriendshipActionOutcome> ProcessAcceptRequestAsync(int receiverUserId, int senderUserId)
        {
            FriendshipActionOutcome friendshipActionOutcome;
            FriendshipRecordData friendshipRecordData = await _friendshipRepository
                .GetFriendshipAsync(receiverUserId, senderUserId);

            if (IsPendingForReceiver(friendshipRecordData, receiverUserId))
            {
                await _friendshipRepository.UpdateFriendshipStatusAsync(receiverUserId, senderUserId,
                    AcceptedFriendshipStatus);
                _lastKnownAccountData.RemoveFriendRequests(receiverUserId, senderUserId);
                _logger.Information(FriendRequestAcceptedTemplate, receiverUserId, senderUserId);
                friendshipActionOutcome = CreateFriendshipActionOutcome(true, FriendshipFailureReason.None);
            }
            else
            {
                _logger.Warning(FriendRequestNotFoundWarningTemplate, receiverUserId, senderUserId);
                friendshipActionOutcome = CreateFriendshipActionOutcome(false, FriendshipFailureReason.InvalidState);
            }

            return friendshipActionOutcome;
        }

        private async Task<FriendshipActionOutcome> ProcessRemovePendingRequestAsync(int receiverUserId,
            int senderUserId)
        {
            FriendshipActionOutcome friendshipActionOutcome;
            FriendshipRecordData friendshipRecordData =
                await _friendshipRepository.GetFriendshipAsync(receiverUserId, senderUserId);

            if (IsPendingForReceiver(friendshipRecordData, receiverUserId))
            {
                await _friendshipRepository.DeleteFriendshipAsync(receiverUserId, senderUserId);
                _lastKnownAccountData.RemoveFriendRequests(receiverUserId, senderUserId);
                friendshipActionOutcome = CreateFriendshipActionOutcome(true, FriendshipFailureReason.None);
            }
            else
            {
                _logger.Warning(FriendRequestNotFoundWarningTemplate, receiverUserId, senderUserId);
                friendshipActionOutcome = CreateFriendshipActionOutcome(false, FriendshipFailureReason.InvalidState);
            }

            return friendshipActionOutcome;
        }

        private async Task<FriendshipActionOutcome> ProcessSendFriendRequestAsync(int senderUserId,
            string targetUsername)
        {
            FriendshipActionOutcome friendshipActionOutcome;
            UserAccount targetUser = _userRepository.GetUserByUsername(targetUsername);

            if (targetUser == null)
            {
                _logger.Warning(FriendRequestTargetUserNotFoundTemplate, targetUsername, senderUserId);
                friendshipActionOutcome = CreateFriendshipActionOutcome(false, FriendshipFailureReason.UserNotFound);
            }
            else if (targetUser.IdUser == senderUserId)
            {
                _logger.Warning(FriendRequestSelfTargetTemplate, senderUserId);
                friendshipActionOutcome = CreateFriendshipActionOutcome(false,
                    FriendshipFailureReason.ValidationFailed);
            }
            else if (_friendshipRepository.IsPlayerBlockedByPlayerA(senderUserId, targetUser.IdUser) ||
                _friendshipRepository.IsPlayerBlockedByPlayerA(targetUser.IdUser, senderUserId))
            {
                _logger.Warning(FriendRequestBlockedPlayerTemplate, senderUserId, targetUser.IdUser);
                friendshipActionOutcome = CreateFriendshipActionOutcome(false, FriendshipFailureReason.PlayerBlocked);
            }
            else
            {
                FriendshipRecordData existingFriendship = await _friendshipRepository.GetFriendshipAsync(senderUserId,
                    targetUser.IdUser);

                if (existingFriendship != null)
                {
                    _logger.Warning(FriendRequestAlreadyExistsTemplate, senderUserId, targetUser.IdUser);
                    friendshipActionOutcome = CreateFriendshipActionOutcome(false, FriendshipFailureReason.Duplicate);
                }
                else
                {
                    await _friendshipRepository.CreateFriendRequestAsync(senderUserId, targetUser.IdUser);
                    _lastKnownAccountData.RemoveFriendRequests(senderUserId, targetUser.IdUser);
                    _logger.Information(FriendRequestSentSuccessfullyTemplate, senderUserId, targetUser.IdUser);
                    friendshipActionOutcome = CreateFriendshipActionOutcome(true, FriendshipFailureReason.None);
                }
            }

            return friendshipActionOutcome;
        }

        private static bool IsValidUserPair(int firstUserId, int secondUserId)
        {
            return IsValidUserId(firstUserId) && IsValidUserId(secondUserId) &&
                AreDistinctUserIds(firstUserId, secondUserId);
        }

        private static bool IsValidUserId(int userId)
        {
            return userId > 0;
        }

        private static bool AreDistinctUserIds(int userId1, int userId2)
        {
            return userId1 != userId2;
        }

        private static FriendshipActionOutcome CreateFriendshipActionOutcome(bool isSuccess,
            FriendshipFailureReason failureReason)
        {
            return isSuccess
                ? FriendshipActionOutcome.CreateSucceeded()
                : FriendshipActionOutcome.CreateFailed(failureReason);
        }

        private sealed class FriendRequestQueryContext
        {
            public string QueryType { get; set; }

            public Func<int, Task<List<FriendRequestData>>> ReadRequestsAsync { get; set; }

            public LastKnownRegistry<FriendRequestData[]> LastKnownRequests { get; set; }
        }

        private sealed class UserPairActionContext
        {
            private UserPairActionContext()
            {
            }

            public int FirstUserId { get; private set; }

            public int SecondUserId { get; private set; }

            public int SourceUserId { get; private set; }

            public int TargetUserId { get; private set; }

            public string ActionName { get; private set; }

            public static UserPairActionContext CreateDirect(int sourceUserId, int targetUserId, string actionName)
            {
                return new UserPairActionContext
                {
                    FirstUserId = sourceUserId,
                    SecondUserId = targetUserId,
                    SourceUserId = sourceUserId,
                    TargetUserId = targetUserId,
                    ActionName = actionName
                };
            }

            public static UserPairActionContext CreateReceiverOperation(int receiverUserId, int senderUserId,
                string actionName)
            {
                return new UserPairActionContext
                {
                    FirstUserId = receiverUserId,
                    SecondUserId = senderUserId,
                    SourceUserId = senderUserId,
                    TargetUserId = receiverUserId,
                    ActionName = actionName
                };
            }
        }
    }
}
