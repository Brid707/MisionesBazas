using System;
using System.Reflection;
using System.Runtime.Serialization;
using System.ServiceModel;
using System.ServiceModel.Channels;

using NSubstitute;

namespace Server.Services.Tests.Support
{
    internal static class TestOperationContextScope
    {
        private const string ServiceChannelTypeName = "System.ServiceModel.Channels.ServiceChannel";
        private const string DuplexChannelBinderTypeName = "System.ServiceModel.Dispatcher.DuplexChannelBinder";
        private const string ProxyFieldName = "proxy";
        private const string BinderFieldName = "binder";
        private const string HasSessionFieldName = "hasSession";
        private const string BinderChannelFieldName = "channel";
        private const string BinderIsSessionFieldName = "isSession";
        private const string OperationChannelFieldName = "channel";
        private const string OperationRequestFieldName = "request";
        private const string TestSoapAction = "urn:test";
        private const string AccountSessionHeaderName = "AccountSessionToken";
        private const string AccountSessionHeaderNamespace = "urn:misiones-bazas:account-session";

        private static readonly BindingFlags NonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly Assembly ServiceModelAssembly = typeof(OperationContext).Assembly;
        private static readonly Type ServiceChannelType = ServiceModelAssembly.GetType(ServiceChannelTypeName);
        private static readonly Type DuplexChannelBinderType =
            ServiceModelAssembly.GetType(DuplexChannelBinderTypeName);

        internal static OperationContextScope Create(
            IContextChannel callbackChannel,
            string sessionId = null,
            string accountSessionToken = null)
        {
            object serviceChannel = FormatterServices.GetUninitializedObject(ServiceChannelType);
            ServiceChannelType.GetField(ProxyFieldName, NonPublicInstance).SetValue(serviceChannel, callbackChannel);

            if (!string.IsNullOrEmpty(sessionId))
            {
                AttachSessionBinder(serviceChannel, sessionId);
            }

            Message requestMessage = Message.CreateMessage(MessageVersion.Default, TestSoapAction);
            if (!string.IsNullOrEmpty(accountSessionToken))
            {
                requestMessage.Headers.Add(MessageHeader.CreateHeader(
                    AccountSessionHeaderName, AccountSessionHeaderNamespace, accountSessionToken));
            }

            OperationContext context = (OperationContext)FormatterServices
                .GetUninitializedObject(typeof(OperationContext));
            typeof(OperationContext).GetField(OperationChannelFieldName, NonPublicInstance)
                .SetValue(context, serviceChannel);
            typeof(OperationContext).GetField(OperationRequestFieldName, NonPublicInstance)
                .SetValue(context, requestMessage);

            return new OperationContextScope(context);
        }

        private static void AttachSessionBinder(object serviceChannel, string sessionId)
        {
            IDuplexSession duplexSession = Substitute.For<IDuplexSession>();
            duplexSession.Id.Returns(sessionId);
            IDuplexSessionChannel sessionChannel = Substitute.For<IDuplexSessionChannel>();
            sessionChannel.Session.Returns(duplexSession);

            object binder = FormatterServices.GetUninitializedObject(DuplexChannelBinderType);
            DuplexChannelBinderType.GetField(BinderChannelFieldName, NonPublicInstance)
                .SetValue(binder, sessionChannel);
            DuplexChannelBinderType.GetField(BinderIsSessionFieldName, NonPublicInstance)
                .SetValue(binder, true);

            ServiceChannelType.GetField(BinderFieldName, NonPublicInstance).SetValue(serviceChannel, binder);
            ServiceChannelType.GetField(HasSessionFieldName, NonPublicInstance).SetValue(serviceChannel, true);
        }
    }
}
