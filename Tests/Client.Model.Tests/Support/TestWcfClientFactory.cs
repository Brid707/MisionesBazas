using System;
using System.Reflection;
using System.Runtime.Serialization;
using System.ServiceModel;
using System.ServiceModel.Channels;

using Model.GameServices;
using Model.IFriendShipService;
using Model.IFriendsRequestService;
using Model.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.Model.Tests.Support
{
    internal static class TestWcfClientFactory
    {
        private const string DummyEndpointUri = "net.tcp://localhost:1/test";
        private const string ChannelFieldName = "channel";
        private const string LoggerFieldName = "_logger";
        private const string FaultHandlerFieldName = "_faultHandler";
        private const string ClientFieldName = "_client";
        private const string MatchClientFieldName = "_matchClient";
        private const string RaiseConnectionErrorMethodName = "RaiseConnectionError";
        private const string MatchStateChangedEventName = "MatchStateChanged";

        private static readonly BindingFlags NonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        internal static TProxy CreateOpenProxy<TProxy, TChannel>(TChannel mockChannel, object callbackInstance = null)
            where TProxy : ClientBase<TChannel>
            where TChannel : class
        {
            Binding binding = new NetTcpBinding(SecurityMode.None);
            EndpointAddress address = new EndpointAddress(DummyEndpointUri);
            TProxy proxy = callbackInstance != null
                ? (TProxy)Activator.CreateInstance(
                    typeof(TProxy), new InstanceContext(callbackInstance), binding, address)
                : (TProxy)Activator.CreateInstance(typeof(TProxy), binding, address);

            typeof(ClientBase<TChannel>).GetField(ChannelFieldName, NonPublicInstance).SetValue(proxy, mockChannel);

            return proxy;
        }

        internal static LobbyClient CreateLobbyClient(ILobbyService mockChannel, ILoggerService logger)
        {
            LobbyClient client = (LobbyClient)FormatterServices.GetUninitializedObject(typeof(LobbyClient));
            LobbyServiceClient proxy = CreateOpenProxy<LobbyServiceClient, ILobbyService>(mockChannel, client);
            Action<AuthenticationErrorType> raiseError = CreateRaiseErrorDelegate(client);
            WcfFaultHandler faultHandler = new WcfFaultHandler(logger, raiseError);
            LobbyMatchClient matchClient = new LobbyMatchClient(() => proxy, () => { }, logger);

            typeof(LobbyClient).GetField(LoggerFieldName, NonPublicInstance).SetValue(client, logger);
            typeof(LobbyClient).GetField(FaultHandlerFieldName, NonPublicInstance).SetValue(client, faultHandler);
            typeof(LobbyClient).GetField(ClientFieldName, NonPublicInstance).SetValue(client, proxy);
            typeof(LobbyClient).GetField(MatchClientFieldName, NonPublicInstance).SetValue(client, matchClient);

            matchClient.MatchStateChanged += (_, args) =>
            {
                FieldInfo eventField = typeof(LobbyClient).GetField(MatchStateChangedEventName, NonPublicInstance);
                EventHandler<MatchStateChangedEventArgs> handler =
                    (EventHandler<MatchStateChangedEventArgs>)eventField.GetValue(client);
                handler?.Invoke(client, args);
            };

            return client;
        }

        internal static FriendshipClient CreateFriendshipClient(IFriendshipService mockChannel, ILoggerService logger)
        {
            FriendshipClient client = (FriendshipClient)FormatterServices
                .GetUninitializedObject(typeof(FriendshipClient));
            FriendshipServiceClient proxy =
                CreateOpenProxy<FriendshipServiceClient, IFriendshipService>(mockChannel, client);
            Action<AuthenticationErrorType> raiseError = CreateRaiseErrorDelegate(client);
            WcfFaultHandler faultHandler = new WcfFaultHandler(logger, raiseError);

            typeof(FriendshipClient).GetField(LoggerFieldName, NonPublicInstance).SetValue(client, logger);
            typeof(FriendshipClient).GetField(FaultHandlerFieldName, NonPublicInstance).SetValue(client, faultHandler);
            typeof(FriendshipClient).GetField(ClientFieldName, NonPublicInstance).SetValue(client, proxy);

            return client;
        }

        internal static FriendsRequestClient CreateFriendsRequestClient(
            IFriendsRequestService mockChannel, ILoggerService logger)
        {
            FriendsRequestServiceClient proxy =
                CreateOpenProxy<FriendsRequestServiceClient, IFriendsRequestService>(mockChannel);
            FriendsRequestClient client = (FriendsRequestClient)FormatterServices
                .GetUninitializedObject(typeof(FriendsRequestClient));
            Action<AuthenticationErrorType> raiseError = CreateRaiseErrorDelegate(client);
            WcfFaultHandler faultHandler = new WcfFaultHandler(logger, raiseError);

            typeof(FriendsRequestClient).GetField(LoggerFieldName, NonPublicInstance).SetValue(client, logger);
            typeof(FriendsRequestClient).GetField(FaultHandlerFieldName, NonPublicInstance)
                .SetValue(client, faultHandler);
            typeof(FriendsRequestClient).GetField(ClientFieldName, NonPublicInstance).SetValue(client, proxy);

            return client;
        }

        internal static void AttachAuthProxy(AuthenticationClient client, IUserLogin mockChannel)
        {
            UserLoginClient proxy = CreateOpenProxy<UserLoginClient, IUserLogin>(mockChannel, client);
            typeof(AuthenticationClient).GetField(ClientFieldName, NonPublicInstance).SetValue(client, proxy);
        }

        private static Action<AuthenticationErrorType> CreateRaiseErrorDelegate(object target)
        {
            MethodInfo method = target.GetType().GetMethod(RaiseConnectionErrorMethodName, NonPublicInstance);

            return (Action<AuthenticationErrorType>)Delegate.CreateDelegate(
                typeof(Action<AuthenticationErrorType>), target, method);
        }
    }
}
