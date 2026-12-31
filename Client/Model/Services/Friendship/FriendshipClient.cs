using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.IFriendShipService;
using Model.Security;
using TrickTakingMissions.Logging.Abstractions.Ports;
using FriendContract = Model.IFriendShipService.Friend;
using FriendRequestContract = Model.IFriendShipService.FriendRequest;
using FriendshipOperationResultContract = Model.IFriendShipService.FriendshipOperationResult;
using GameInvitationContract = Model.IFriendShipService.GameInvitation;

namespace Model.Services
{
    /// <summary>
    /// Manages client-side WCF duplex communication for social operations and handles server push callbacks.
    /// </summary>
    [CallbackBehavior(ConcurrencyMode = ConcurrencyMode.Multiple, UseSynchronizationContext = false)]
    public sealed class FriendshipClient : IFriendshipClient, Model.Session.IAccountDeletionNotifications,
        IFriendshipServiceCallback
    {
        private const string EndpointConfigurationName = "NetTcpBinding_IFriendshipService";
        private const string SubscribeOperationName = "SubscribeSocialEventsAsync";
        private const string UnsubscribeOperationName = "UnsubscribeSocialEventsAsync";
        private const string GetFriendsOperationName = "GetFriendsListByUserIdAsync";
        private const string RemoveFriendOperationName = "RemoveFriendAsync";
        private const string BlockPlayerOperationName = "BlockPlayerAsync";
        private const string UnblockPlayerOperationName = "UnblockPlayerAsync";
        private const string SendInvitationOperationName = "SendGameInvitationAsync";

        private readonly ILoggerService _logger;
        private readonly WcfFaultHandler _faultHandler;
        private FriendshipServiceClient _client;
        private int _subscribedUserId;
        private bool _isDisposed;

        public FriendshipClient(ILoggerService logger)
        {
            _logger = logger;
            _faultHandler = new WcfFaultHandler(_logger, RaiseConnectionError);
            InitializeClient();
        }

        public event EventHandler<FriendRequestReceivedEventArgs> FriendRequestReceived;

        public event EventHandler<FriendStatusChangedEventArgs> FriendStatusChanged;

        public event EventHandler<FriendRemovedEventArgs> FriendRemoved;

        public event EventHandler<GameInvitationReceivedEventArgs> GameInvitationReceived;

        public event EventHandler<ConnectionErrorEventArgs> ConnectionErrorOccurred;

        public event EventHandler<Model.Session.AccountDeletedEventArgs> AccountDeleted;

        public Task SubscribeSocialEventsAsync(int userId)
        {
            return ExecuteCommandAsync(() => RegisterSubscriptionAsync(userId), SubscribeOperationName);
        }

        public Task UnsubscribeSocialEventsAsync(int userId)
        {
            return ExecuteCommandAsync(() => RemoveSubscriptionAsync(userId), UnsubscribeOperationName);
        }

        public async Task<IList<Friend>> GetFriendsListByUserIdAsync(int userId)
        {
            FriendContract[] friends = await ExecuteRequestAsync(() => _client.GetFriendsListByUserIdAsync(userId),
                GetFriendsOperationName);

            return FriendshipContractMapper.MapFriends(friends);
        }

        public Task<FriendshipOperationResult> RemoveFriendAsync(int userId, int friendUserId)
        {
            return ExecuteOperationAsync(() => _client.RemoveFriendAsync(userId, friendUserId),
                RemoveFriendOperationName);
        }

        public Task<FriendshipOperationResult> BlockPlayerAsync(int blockerUserId, int targetUserId)
        {
            return ExecuteOperationAsync(() => _client.BlockPlayerAsync(blockerUserId, targetUserId),
                BlockPlayerOperationName);
        }

        public Task<FriendshipOperationResult> UnblockPlayerAsync(int blockerUserId, int targetUserId)
        {
            return ExecuteOperationAsync(() => _client.UnblockPlayerAsync(blockerUserId, targetUserId),
                UnblockPlayerOperationName);
        }

        public Task<bool> IsGameInvitationSentAsync(GameInvitation gameInvitation)
        {
            return ExecuteRequestAsync(
                () => IsGameInvitationDispatchedAsync(FriendshipContractMapper.MapToContract(gameInvitation)),
                SendInvitationOperationName);
        }

        public void OnReceiveFriendRequest(FriendRequestContract friendRequest)
        {
            FriendRequestReceived?.Invoke(this, new FriendRequestReceivedEventArgs(
                FriendshipContractMapper.MapFriendRequest(friendRequest)));
        }

        public void OnFriendStatusChanged(int friendUserId, bool isOnline)
        {
            FriendStatusChanged?.Invoke(this, new FriendStatusChangedEventArgs(friendUserId, isOnline));
        }

        public void OnAccountDeleted(int accountUserId)
        {
            AccountDeleted?.Invoke(this, new Model.Session.AccountDeletedEventArgs(accountUserId));
        }

        public void OnFriendRemoved(int friendUserId)
        {
            FriendRemoved?.Invoke(this, new FriendRemovedEventArgs(friendUserId));
        }

        public void OnReceiveGameInvitation(GameInvitationContract gameInvitation)
        {
            GameInvitationReceived?.Invoke(this, new GameInvitationReceivedEventArgs(
                FriendshipContractMapper.MapGameInvitation(gameInvitation)));
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private async Task RegisterSubscriptionAsync(int userId)
        {
            if (_subscribedUserId != userId || _client.State != CommunicationState.Opened)
            {
                await _client.SubscribeSocialEventsAsync(userId);
                _subscribedUserId = userId;
            }
        }

        private async Task RemoveSubscriptionAsync(int userId)
        {
            await _client.UnsubscribeSocialEventsAsync(userId);
            _subscribedUserId = 0;
        }

        private Task<bool> IsGameInvitationDispatchedAsync(GameInvitationContract gameInvitation)
        {
            return WcfRequestRunner.IsCompletedAsync(() => _client.SendGameInvitationAsync(gameInvitation));
        }

        private async Task<FriendshipOperationResult> ExecuteOperationAsync(
            Func<Task<FriendshipOperationResultContract>> request, string operationName)
        {
            FriendshipOperationResultContract operationResult = await ExecuteRequestAsync(request, operationName);

            return FriendshipContractMapper.MapOperationResult(operationResult);
        }

        private Task ExecuteCommandAsync(Func<Task> command, string operationName)
        {
            return ExecuteRequestAsync(() => WcfRequestRunner.IsCompletedAsync(command), operationName);
        }

        private Task<TResult> ExecuteRequestAsync<TResult>(Func<Task<TResult>> request, string operationName)
        {
            return _faultHandler.ExecuteAndCloseOnFaultAsync(
                () => WcfRequestRunner.RunAsync(EnsureClientIsOpen, request), operationName, () => _client);
        }

        private void InitializeClient()
        {
            InstanceContext instanceContext = new InstanceContext(this);
            EndpointAddress endpointAddress = ServerEndpointConfig.BuildEndpointAddress(
                ServerEndpointConfig.FriendshipServicePath);
            _subscribedUserId = 0;
            _client = new FriendshipServiceClient(instanceContext, EndpointConfigurationName, endpointAddress);
            _client.Endpoint.EndpointBehaviors.Add(new AccountSessionEndpointBehavior());
            _client.InnerChannel.Faulted += HandleFriendshipChannelDisconnected;
            _client.InnerChannel.Closed += HandleFriendshipChannelDisconnected;
        }

        private void HandleFriendshipChannelDisconnected(object sender, EventArgs e)
        {
            if (!_isDisposed)
            {
                RaiseConnectionError(AuthenticationErrorType.CommunicationError);
            }
        }

        private void EnsureClientIsOpen()
        {
            bool shouldReinitialize = _client == null || _client.State == CommunicationState.Faulted
                || _client.State == CommunicationState.Closed;

            if (shouldReinitialize)
            {
                InitializeClient();
            }
        }

        private void Dispose(bool isDisposing)
        {
            _isDisposed = true;
            if (isDisposing && _client != null)
            {
                GameChannelCloser.CloseChannel(_client, _logger);
                _client = null;
            }
        }

        private void RaiseConnectionError(AuthenticationErrorType errorType)
        {
            ConnectionErrorOccurred?.Invoke(this, new ConnectionErrorEventArgs(errorType));
        }
    }
}
