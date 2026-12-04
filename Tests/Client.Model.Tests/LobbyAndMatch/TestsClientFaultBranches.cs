using System;
using System.ServiceModel;
using System.Threading.Tasks;

using Client.Model.Tests.Support;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;
using FriendsReqProxy = global::Model.IFriendsRequestService;
using FriendshipProxy = global::Model.IFriendShipService;
using GameProxy = global::Model.GameServices;

namespace Client.Model.Tests.LobbyAndMatch
{
    [TestFixture]
    public sealed class TestsClientFaultBranches
    {
        private const string LobbyCode = "FLT01";
        private const string TargetUsername = "target_player";
        private const string ChatText = "hello";
        private const string EndpointNotFoundKind = "endpoint";
        private const string TimeoutKind = "timeout";
        private const string CommunicationKind = "communication";

        private const int HostUserId = 101;
        private const int TargetUserId = 102;
        private const int ZeroCount = 0;
        private const int NineLobbyOperations = 9;
        private const int SevenFriendshipOperations = 7;
        private const int SixRequestOperations = 6;

        private ILoggerService _logger;

        [SetUp]
        public void SetUp()
        {
            _logger = Substitute.For<ILoggerService>();
        }

        [TestCase(EndpointNotFoundKind, AuthenticationErrorType.ConnectionFailed)]
        [TestCase(TimeoutKind, AuthenticationErrorType.Timeout)]
        [TestCase(CommunicationKind, AuthenticationErrorType.CommunicationError)]
        public async Task LobbyClient_AllOperationsWithTransportFault_ReportExpectedErrorForEveryOperation(
            string faultKind, AuthenticationErrorType expectedError)
        {
            GameProxy.ILobbyService channel = Substitute.For<GameProxy.ILobbyService, IClientChannel>();
            ((IClientChannel)channel).State.Returns(CommunicationState.Opened);
            Exception failure = CreateTransportException(faultKind);
            channel.CreateLobbyAsync(HostUserId, Arg.Any<GameProxy.LobbySettings>())
                .Returns(Task.FromException<GameProxy.LobbyResult>(failure));
            channel.UpdateLobbySettingsAsync(LobbyCode, HostUserId, Arg.Any<GameProxy.LobbySettings>())
                .Returns(Task.FromException<GameProxy.LobbyResult>(failure));
            channel.AuthorizeKickedPlayerReentryAsync(LobbyCode, HostUserId, TargetUserId)
                .Returns(Task.FromException<GameProxy.LobbyResult>(failure));
            channel.JoinLobbyByCodeAsync(LobbyCode, TargetUserId)
                .Returns(Task.FromException<GameProxy.LobbyResult>(failure));
            channel.LeaveLobbyAsync(LobbyCode, TargetUserId).Returns(Task.FromException(failure));
            channel.KickPlayerByUserIdAsync(LobbyCode, HostUserId, TargetUserId).Returns(Task.FromException(failure));
            channel.SetPlayerReadyStatusAsync(LobbyCode, TargetUserId, true).Returns(Task.FromException(failure));
            channel.SendLobbyChatMessageAsync(Arg.Any<GameProxy.LobbyChatMessageSubmission>())
                .Returns(Task.FromException<GameProxy.LobbyChatMessageSubmissionOutcome>(failure));
            channel.StartGameFromLobbyAsync(LobbyCode, HostUserId).Returns(Task.FromException(failure));

            int matchingErrors = ZeroCount;
            using (LobbyClient client = TestWcfClientFactory.CreateLobbyClient(channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, args) =>
                {
                    if (args.ErrorType == expectedError)
                    {
                        matchingErrors++;
                    }
                };
                await client.CreateLobbyAsync(HostUserId, new GameProxy.LobbySettings());
                await client.UpdateLobbySettingsAsync(LobbyCode, HostUserId, new GameProxy.LobbySettings());
                await client.AuthorizeKickedPlayerReentryAsync(LobbyCode, HostUserId, TargetUserId);
                await client.JoinLobbyByCodeAsync(LobbyCode, TargetUserId);
                await client.LeaveLobbyAsync(LobbyCode, TargetUserId);
                await client.KickPlayerAsync(LobbyCode, HostUserId, TargetUserId);
                await client.SetPlayerReadyStatusAsync(LobbyCode, TargetUserId, true);
                await client.SendLobbyChatMessageAsync(new GameProxy.LobbyChatMessageSubmission
                {
                    LobbyCode = LobbyCode,
                    OriginalChatMessageText = ChatText
                });
                await client.IsGameStartedFromLobbyAsync(LobbyCode, HostUserId);
            }

            Assert.That(matchingErrors, Is.EqualTo(NineLobbyOperations));
        }

        [TestCase(EndpointNotFoundKind, AuthenticationErrorType.ConnectionFailed)]
        [TestCase(TimeoutKind, AuthenticationErrorType.Timeout)]
        [TestCase(CommunicationKind, AuthenticationErrorType.CommunicationError)]
        public async Task FriendshipClient_AllOperationsWithTransportFault_ReportExpectedErrorForEveryOperation(
            string faultKind, AuthenticationErrorType expectedError)
        {
            FriendshipProxy.IFriendshipService channel =
                Substitute.For<FriendshipProxy.IFriendshipService, IClientChannel>();
            ((IClientChannel)channel).State.Returns(CommunicationState.Opened);
            Exception failure = CreateTransportException(faultKind);
            channel.SubscribeSocialEventsAsync(HostUserId).Returns(Task.FromException(failure));
            channel.UnsubscribeSocialEventsAsync(HostUserId).Returns(Task.FromException(failure));
            channel.GetFriendsListByUserIdAsync(HostUserId)
                .Returns(Task.FromException<FriendshipProxy.Friend[]>(failure));
            channel.RemoveFriendAsync(HostUserId, TargetUserId)
                .Returns(Task.FromException<FriendshipProxy.OperationResult>(failure));
            channel.BlockPlayerAsync(HostUserId, TargetUserId)
                .Returns(Task.FromException<FriendshipProxy.OperationResult>(failure));
            channel.UnblockPlayerAsync(HostUserId, TargetUserId)
                .Returns(Task.FromException<FriendshipProxy.OperationResult>(failure));
            channel.SendGameInvitationAsync(Arg.Any<FriendshipProxy.GameInvitation>())
                .Returns(Task.FromException(failure));

            int matchingErrors = ZeroCount;
            using (FriendshipClient client = TestWcfClientFactory.CreateFriendshipClient(channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, args) =>
                {
                    if (args.ErrorType == expectedError)
                    {
                        matchingErrors++;
                    }
                };
                await client.SubscribeSocialEventsAsync(HostUserId);
                await client.UnsubscribeSocialEventsAsync(HostUserId);
                await client.GetFriendsListByUserIdAsync(HostUserId);
                await client.RemoveFriendAsync(HostUserId, TargetUserId);
                await client.BlockPlayerAsync(HostUserId, TargetUserId);
                await client.UnblockPlayerAsync(HostUserId, TargetUserId);
                await client.SendGameInvitationAsync(new FriendshipProxy.GameInvitation { LobbyCode = LobbyCode });
            }

            Assert.That(matchingErrors, Is.EqualTo(SevenFriendshipOperations));
        }

        [TestCase(EndpointNotFoundKind, AuthenticationErrorType.ConnectionFailed)]
        [TestCase(TimeoutKind, AuthenticationErrorType.Timeout)]
        [TestCase(CommunicationKind, AuthenticationErrorType.CommunicationError)]
        public async Task FriendsRequestClient_AllOperationsWithTransportFault_ReportExpectedErrorForEveryOperation(
            string faultKind, AuthenticationErrorType expectedError)
        {
            FriendsReqProxy.IFriendsRequestService channel =
                Substitute.For<FriendsReqProxy.IFriendsRequestService, IClientChannel>();
            ((IClientChannel)channel).State.Returns(CommunicationState.Opened);
            Exception failure = CreateTransportException(faultKind);
            channel.GetPendingFriendRequestByUserIdAsync(HostUserId)
                .Returns(Task.FromException<FriendsReqProxy.FriendRequest[]>(failure));
            channel.GetSentFriendRequestByUserIdAsync(HostUserId)
                .Returns(Task.FromException<FriendsReqProxy.FriendRequest[]>(failure));
            channel.SendFriendRequestAsync(HostUserId, TargetUsername)
                .Returns(Task.FromException<FriendsReqProxy.OperationResult>(failure));
            channel.AcceptFriendRequestAsync(HostUserId, TargetUserId)
                .Returns(Task.FromException<FriendsReqProxy.OperationResult>(failure));
            channel.RejectFriendRequestAsync(HostUserId, TargetUserId)
                .Returns(Task.FromException<FriendsReqProxy.OperationResult>(failure));
            channel.CancelFriendRequestAsync(HostUserId, TargetUserId)
                .Returns(Task.FromException<FriendsReqProxy.OperationResult>(failure));

            int matchingErrors = ZeroCount;
            using (FriendsRequestClient client = TestWcfClientFactory.CreateFriendsRequestClient(channel, _logger))
            {
                client.ConnectionErrorOccurred += (_, args) =>
                {
                    if (args.ErrorType == expectedError)
                    {
                        matchingErrors++;
                    }
                };
                await client.GetPendingFriendRequestByUserIdAsync(HostUserId);
                await client.GetSentFriendRequestByUserIdAsync(HostUserId);
                await client.SendFriendRequestAsync(HostUserId, TargetUsername);
                await client.AcceptFriendRequestAsync(HostUserId, TargetUserId);
                await client.RejectFriendRequestAsync(HostUserId, TargetUserId);
                await client.CancelFriendRequestAsync(HostUserId, TargetUserId);
            }

            Assert.That(matchingErrors, Is.EqualTo(SixRequestOperations));
        }

        private static Exception CreateTransportException(string faultKind)
        {
            Exception failure;
            switch (faultKind)
            {
                case EndpointNotFoundKind:
                    failure = new EndpointNotFoundException();
                    break;
                case TimeoutKind:
                    failure = new TimeoutException();
                    break;
                default:
                    failure = new CommunicationException();
                    break;
            }

            return failure;
        }
    }
}
