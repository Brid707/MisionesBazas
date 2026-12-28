using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.IFriendShipService;
using Model.Security;
using TrickTakingMissions.Logging.Abstractions.Ports;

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

        public async Task SubscribeSocialEventsAsync(int userId)
        {
            try
            {
                EnsureClientIsOpen();
                if (_subscribedUserId != userId || _client.State != CommunicationState.Opened)
                {
                    await _client.SubscribeSocialEventsAsync(userId);
                    _subscribedUserId = userId;
                }
            }
            catch (EndpointNotFoundException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, SubscribeOperationName, _client);
            }
            catch (TimeoutException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, SubscribeOperationName, _client);
            }
            catch (CommunicationException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, SubscribeOperationName, _client);
            }
        }

        public async Task UnsubscribeSocialEventsAsync(int userId)
        {
            try
            {
                EnsureClientIsOpen();
                await _client.UnsubscribeSocialEventsAsync(userId);
                _subscribedUserId = 0;
            }
            catch (EndpointNotFoundException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, UnsubscribeOperationName, _client);
            }
            catch (TimeoutException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, UnsubscribeOperationName, _client);
            }
            catch (CommunicationException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, UnsubscribeOperationName, _client);
            }
        }

        public async Task<IList<Friend>> GetFriendsListByUserIdAsync(int userId)
        {
            IList<Friend> friendsList = new List<Friend>();

            try
            {
                EnsureClientIsOpen();
                Friend[] serverFriends = await _client.GetFriendsListByUserIdAsync(userId);

                if (serverFriends != null)
                {
                    friendsList = new List<Friend>(serverFriends);
                }
            }
            catch (EndpointNotFoundException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, GetFriendsOperationName, _client);
            }
            catch (TimeoutException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, GetFriendsOperationName, _client);
            }
            catch (CommunicationException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, GetFriendsOperationName, _client);
            }

            return friendsList;
        }

        public async Task<OperationResult> RemoveFriendAsync(int userId, int friendUserId)
        {
            OperationResult result = null;

            try
            {
                EnsureClientIsOpen();
                result = await _client.RemoveFriendAsync(userId, friendUserId);
            }
            catch (EndpointNotFoundException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, RemoveFriendOperationName, _client);
            }
            catch (TimeoutException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, RemoveFriendOperationName, _client);
            }
            catch (CommunicationException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, RemoveFriendOperationName, _client);
            }

            return result;
        }

        public async Task<OperationResult> BlockPlayerAsync(int blockerUserId, int targetUserId)
        {
            OperationResult result = null;

            try
            {
                EnsureClientIsOpen();
                result = await _client.BlockPlayerAsync(blockerUserId, targetUserId);
            }
            catch (EndpointNotFoundException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, BlockPlayerOperationName, _client);
            }
            catch (TimeoutException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, BlockPlayerOperationName, _client);
            }
            catch (CommunicationException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, BlockPlayerOperationName, _client);
            }

            return result;
        }

        public async Task<OperationResult> UnblockPlayerAsync(int blockerUserId, int targetUserId)
        {
            OperationResult result = null;

            try
            {
                EnsureClientIsOpen();
                result = await _client.UnblockPlayerAsync(blockerUserId, targetUserId);
            }
            catch (EndpointNotFoundException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, UnblockPlayerOperationName, _client);
            }
            catch (TimeoutException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, UnblockPlayerOperationName, _client);
            }
            catch (CommunicationException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, UnblockPlayerOperationName, _client);
            }

            return result;
        }

        public async Task SendGameInvitationAsync(GameInvitation gameInvitation)
        {
            try
            {
                EnsureClientIsOpen();
                await _client.SendGameInvitationAsync(gameInvitation);
            }
            catch (EndpointNotFoundException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, SendInvitationOperationName, _client);
            }
            catch (TimeoutException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, SendInvitationOperationName, _client);
            }
            catch (CommunicationException ex)
            {
                _faultHandler.ReportFaultAndClose(ex, SendInvitationOperationName, _client);
            }
        }

        public void OnReceiveFriendRequest(FriendRequest friendRequest)
        {
            FriendRequestReceived?.Invoke(this, new FriendRequestReceivedEventArgs(friendRequest));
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

        public void OnReceiveGameInvitation(GameInvitation gameInvitation)
        {
            GameInvitationReceived?.Invoke(this, new GameInvitationReceivedEventArgs(gameInvitation));
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void InitializeClient()
        {
            InstanceContext instanceContext = new InstanceContext(this);
            EndpointAddress endpointAddress = ServerEndpointConfig.BuildEndpointAddress(
                ServerEndpointConfig.FriendshipServicePath);
            _subscribedUserId = 0;
            _client = new FriendshipServiceClient(instanceContext, EndpointConfigurationName, endpointAddress);
            _client.Endpoint.EndpointBehaviors.Add(new AccountSessionEndpointBehavior());
            _client.InnerChannel.Faulted += OnFriendshipChannelDisconnected;
            _client.InnerChannel.Closed += OnFriendshipChannelDisconnected;
        }

        private void OnFriendshipChannelDisconnected(object sender, EventArgs e)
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
