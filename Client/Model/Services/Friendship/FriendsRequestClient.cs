using System;
using System.Collections.Generic;
using System.ServiceModel;
using System.Threading.Tasks;
using Model.IFriendsRequestService;
using Model.Security;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Model.Services
{
    /// <summary>
    /// Manages client-side WCF request-reply communication for friend request operations.
    /// </summary>
    public sealed class FriendsRequestClient : IFriendsRequestClient
    {
        private const string EndpointConfigurationName = "NetTcpBinding_IFriendsRequestService";
        private const string GetPendingOperationName = "GetPendingFriendRequestByUserIdAsync";
        private const string GetSentOperationName = "GetSentFriendRequestByUserIdAsync";
        private const string SendRequestOperationName = "SendFriendRequestAsync";
        private const string AcceptRequestOperationName = "AcceptFriendRequestAsync";
        private const string RejectRequestOperationName = "RejectFriendRequestAsync";
        private const string CancelRequestOperationName = "CancelFriendRequestAsync";

        private readonly ILoggerService _logger;
        private readonly WcfFaultHandler _faultHandler;
        private FriendsRequestServiceClient _client;

        public FriendsRequestClient(ILoggerService logger)
        {
            _logger = logger;
            _faultHandler = new WcfFaultHandler(_logger, RaiseConnectionError);
            InitializeClient();
        }

        public event EventHandler<ConnectionErrorEventArgs> ConnectionErrorOccurred;

        public Task<IList<FriendRequest>> GetPendingFriendRequestByUserIdAsync(int userId)
        {
            return GetFriendRequestsAsync(() => _client.GetPendingFriendRequestByUserIdAsync(userId),
                GetPendingOperationName);
        }

        public Task<IList<FriendRequest>> GetSentFriendRequestByUserIdAsync(int userId)
        {
            return GetFriendRequestsAsync(() => _client.GetSentFriendRequestByUserIdAsync(userId),
                GetSentOperationName);
        }

        public Task<FriendshipOperationResult> SendFriendRequestAsync(int senderUserId, string targetUserName)
        {
            return ExecuteRequestAsync(() => _client.SendFriendRequestAsync(senderUserId, targetUserName),
                SendRequestOperationName);
        }

        public Task<FriendshipOperationResult> AcceptFriendRequestAsync(int receiverUserId, int senderUserId)
        {
            return ExecuteRequestAsync(() => _client.AcceptFriendRequestAsync(receiverUserId, senderUserId),
                AcceptRequestOperationName);
        }

        public Task<FriendshipOperationResult> RejectFriendRequestAsync(int receiverUserId, int senderUserId)
        {
            return ExecuteRequestAsync(() => _client.RejectFriendRequestAsync(receiverUserId, senderUserId),
                RejectRequestOperationName);
        }

        public Task<FriendshipOperationResult> CancelFriendRequestAsync(int senderUserId, int receiverUserId)
        {
            return ExecuteRequestAsync(() => _client.CancelFriendRequestAsync(senderUserId, receiverUserId),
                CancelRequestOperationName);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private async Task<IList<FriendRequest>> GetFriendRequestsAsync(Func<Task<FriendRequest[]>> request,
            string operationName)
        {
            FriendRequest[] serverRequests = await ExecuteRequestAsync(request, operationName);

            return new List<FriendRequest>(serverRequests ?? Array.Empty<FriendRequest>());
        }

        private Task<TResult> ExecuteRequestAsync<TResult>(Func<Task<TResult>> request, string operationName)
        {
            return _faultHandler.ExecuteAndCloseOnFaultAsync(
                () => WcfRequestRunner.RunAsync(EnsureClientIsOpen, request), operationName, () => _client);
        }

        private void InitializeClient()
        {
            EndpointAddress endpointAddress = ServerEndpointConfig.BuildEndpointAddress(
                ServerEndpointConfig.FriendsRequestServicePath);
            _client = new FriendsRequestServiceClient(EndpointConfigurationName, endpointAddress);
            _client.Endpoint.EndpointBehaviors.Add(new AccountSessionEndpointBehavior());
        }

        private void EnsureClientIsOpen()
        {
            bool shouldReinitialize = _client == null ||
                                      _client.State == CommunicationState.Faulted ||
                                      _client.State == CommunicationState.Closed;

            if (shouldReinitialize)
            {
                InitializeClient();
            }
        }

        private void Dispose(bool isDisposing)
        {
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
