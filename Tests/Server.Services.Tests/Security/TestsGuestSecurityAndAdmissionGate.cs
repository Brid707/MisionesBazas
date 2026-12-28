using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.ServiceModel;
using Application.Models;
using NSubstitute;
using NUnit.Framework;
using Services.Contracts;
using Services.Security;
using Services.Services;

namespace Server.Services.Tests.Security
{
    [TestFixture]
    public sealed class TestsGuestSecurityAndAdmissionGate
    {
        private const string ServicesAssemblyName = "Services";
        private const string GuestCredentialsTypeName = "Services.Security.GuestParticipantCredentialRegistry";
        private const string AdmissionGateTypeName = "Services.Services.AccountCredentialAdmissionGate";
        private const string EnsureGuestAllowedMethodName = "EnsureGuestAllowed";
        private const string IsGuestCredentialValidMethodName = "IsGuestCredentialValid";
        private const string GetCredentialMethodName = "GetCredential";
        private const string HasAdmittedRequestMethodName = "HasAdmittedRequest";
        private const string CredentialsFieldName = "CredentialsByGuestId";
        private const string RoomCallbacksFieldName = "_roomCallbacks";
        private const string WindowStartedFieldName = "_windowStartedAtUtc";
        private const string ParticipantNotAllowedFault = "ParticipantNotAllowed";

        private const string LobbyCode = "GST11";
        private const string WrongCredential = "wrong-guest-credential";
        private const string EmptyCredential = "";

        private const int BaseGuestUserId = -71000;
        private const int RegisteredOwnerUserId = 401;
        private const int NonNegativeUserId = 10;
        private const int UnknownGuestUserId = -99999;
        private const int ExpectedCredentialByteLength = 32;
        private const int MaximumRequestsPerMinute = 120;
        private const int ZeroIndex = 0;
        private const int ExpiredWindowMinutesOffset = -2;
        private const int ExpiredGuestHoursOffset = -13;

        private readonly List<int> _registeredGuestIds = new List<int>();
        private static int _guestIdCounter = BaseGuestUserId;

        [TearDown]
        public void TearDown()
        {
            Dictionary<int, GuestParticipantCredential> credentials = GetGuestCredentialsDictionary();
            lock (credentials)
            {
                foreach (int guestUserId in _registeredGuestIds)
                {
                    credentials.Remove(guestUserId);
                }
            }
            _registeredGuestIds.Clear();
        }

        [Test]
        public void EnsureGuestAllowed_NewGuestUserId_IssuesThirtyTwoByteBase64Credential()
        {
            int guestUserId = AllocateGuestUserId();

            InvokeGuestCredentialsStatic(EnsureGuestAllowedMethodName, guestUserId);

            string issuedCredential = (string)InvokeGuestCredentialsStatic(GetCredentialMethodName, guestUserId);
            Assert.That(Convert.FromBase64String(issuedCredential).Length, Is.EqualTo(ExpectedCredentialByteLength));
        }

        [Test]
        public void EnsureGuestAllowed_ExistingGuestWithoutMatchingHeader_ThrowsParticipantNotAllowedFault()
        {
            int guestUserId = AllocateGuestUserId();
            InvokeGuestCredentialsStatic(EnsureGuestAllowedMethodName, guestUserId);

            TestDelegate reclaimWithoutCredential = () =>
                InvokeGuestCredentialsStatic(EnsureGuestAllowedMethodName, guestUserId);

            Assert.That(reclaimWithoutCredential,
                Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<FaultException>()
                .And.InnerException.Message.EqualTo(ParticipantNotAllowedFault));
        }

        [Test]
        public void EnsureGuestAllowed_ExpiredGuestIdentity_IssuesNewCredential()
        {
            int guestUserId = AllocateGuestUserId();
            string expiredCredential = IssueGuestCredential(guestUserId);
            ExpireGuestCredential(guestUserId);

            string renewedCredential = IssueGuestCredential(guestUserId);

            Assert.That(renewedCredential, Is.Not.EqualTo(expiredCredential));
        }

        [Test]
        public void EnsureGuestAllowed_NewGuestAfterAnotherExpired_ReleasesExpiredIdentity()
        {
            int expiredGuestUserId = AllocateGuestUserId();
            IssueGuestCredential(expiredGuestUserId);
            ExpireGuestCredential(expiredGuestUserId);

            IssueGuestCredential(AllocateGuestUserId());

            Assert.That(GetGuestCredentialsDictionary().ContainsKey(expiredGuestUserId), Is.False);
        }

        [Test]
        public void IsGuestCredentialValid_ExpiredCredential_ReturnsFalse()
        {
            int guestUserId = AllocateGuestUserId();
            string issuedCredential = IssueGuestCredential(guestUserId);
            ExpireGuestCredential(guestUserId);

            bool isValid = (bool)InvokeGuestCredentialsStatic(IsGuestCredentialValidMethodName, guestUserId,
                issuedCredential);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsGuestCredentialValid_MatchingGuestAndCredential_ReturnsTrue()
        {
            int guestUserId = AllocateGuestUserId();
            string issuedCredential = IssueGuestCredential(guestUserId);

            bool isValid = (bool)InvokeGuestCredentialsStatic(IsGuestCredentialValidMethodName, guestUserId,
                issuedCredential);

            Assert.That(isValid, Is.True);
        }

        [Test]
        public void IsGuestCredentialValid_NonNegativeUserId_ReturnsFalse()
        {
            int guestUserId = AllocateGuestUserId();
            string issuedCredential = IssueGuestCredential(guestUserId);

            bool isValid = (bool)InvokeGuestCredentialsStatic(IsGuestCredentialValidMethodName, NonNegativeUserId,
                issuedCredential);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsGuestCredentialValid_EmptyCredential_ReturnsFalse()
        {
            int guestUserId = AllocateGuestUserId();
            IssueGuestCredential(guestUserId);

            bool isValid = (bool)InvokeGuestCredentialsStatic(IsGuestCredentialValidMethodName, guestUserId,
                EmptyCredential);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsGuestCredentialValid_WrongCredential_ReturnsFalse()
        {
            int guestUserId = AllocateGuestUserId();
            IssueGuestCredential(guestUserId);

            bool isValid = (bool)InvokeGuestCredentialsStatic(IsGuestCredentialValidMethodName, guestUserId,
                WrongCredential);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void IsGuestCredentialValid_UnknownGuestUserId_ReturnsFalse()
        {
            int guestUserId = AllocateGuestUserId();
            string issuedCredential = IssueGuestCredential(guestUserId);

            bool isValid = (bool)InvokeGuestCredentialsStatic(IsGuestCredentialValidMethodName, UnknownGuestUserId,
                issuedCredential);

            Assert.That(isValid, Is.False);
        }

        [Test]
        public void CanViewProfile_ValidCredentialAndBothCallbacksOpenedInSameLobby_ReturnsTrue()
        {
            int guestUserId = AllocateGuestUserId();
            string issuedCredential = IssueGuestCredential(guestUserId);
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            RegisterCallback(registry, LobbyCode, guestUserId, CommunicationState.Opened);
            RegisterCallback(registry, LobbyCode, RegisteredOwnerUserId, CommunicationState.Opened);
            GuestLobbyProfileAccess policy = new GuestLobbyProfileAccess(registry);

            bool canView = policy.CanViewProfile(CreateProfileAccessRequest(guestUserId, issuedCredential));

            Assert.That(canView, Is.True);
        }

        [Test]
        public void CanViewProfile_InvalidGuestCredential_ReturnsFalse()
        {
            int guestUserId = AllocateGuestUserId();
            IssueGuestCredential(guestUserId);
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            RegisterCallback(registry, LobbyCode, guestUserId, CommunicationState.Opened);
            RegisterCallback(registry, LobbyCode, RegisteredOwnerUserId, CommunicationState.Opened);
            GuestLobbyProfileAccess policy = new GuestLobbyProfileAccess(registry);

            bool canView = policy.CanViewProfile(CreateProfileAccessRequest(guestUserId, WrongCredential));

            Assert.That(canView, Is.False);
        }

        [Test]
        public void CanViewProfile_ProfileOwnerMissingFromLobby_ReturnsFalse()
        {
            int guestUserId = AllocateGuestUserId();
            string issuedCredential = IssueGuestCredential(guestUserId);
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            RegisterCallback(registry, LobbyCode, guestUserId, CommunicationState.Opened);
            GuestLobbyProfileAccess policy = new GuestLobbyProfileAccess(registry);

            bool canView = policy.CanViewProfile(CreateProfileAccessRequest(guestUserId, issuedCredential));

            Assert.That(canView, Is.False);
        }

        [Test]
        public void CanViewProfile_ViewerChannelFaulted_ReturnsFalse()
        {
            int guestUserId = AllocateGuestUserId();
            string issuedCredential = IssueGuestCredential(guestUserId);
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            RegisterCallback(registry, LobbyCode, guestUserId, CommunicationState.Faulted);
            RegisterCallback(registry, LobbyCode, RegisteredOwnerUserId, CommunicationState.Opened);
            GuestLobbyProfileAccess policy = new GuestLobbyProfileAccess(registry);

            bool canView = policy.CanViewProfile(CreateProfileAccessRequest(guestUserId, issuedCredential));

            Assert.That(canView, Is.False);
        }

        [Test]
        public void CanViewProfile_OwnerChannelClosed_ReturnsFalse()
        {
            int guestUserId = AllocateGuestUserId();
            string issuedCredential = IssueGuestCredential(guestUserId);
            LobbyCallbackRegistry registry = new LobbyCallbackRegistry();
            RegisterCallback(registry, LobbyCode, guestUserId, CommunicationState.Opened);
            RegisterCallback(registry, LobbyCode, RegisteredOwnerUserId, CommunicationState.Closed);
            GuestLobbyProfileAccess policy = new GuestLobbyProfileAccess(registry);

            bool canView = policy.CanViewProfile(CreateProfileAccessRequest(guestUserId, issuedCredential));

            Assert.That(canView, Is.False);
        }

        [Test]
        public void HasAdmittedRequest_RequestsWithinMinuteBudget_AcceptsAllUpToLimit()
        {
            object admissionGate = CreateAdmissionGate();
            bool hasAcceptedAll = true;

            for (int requestIndex = ZeroIndex; requestIndex < MaximumRequestsPerMinute; requestIndex++)
            {
                hasAcceptedAll = hasAcceptedAll && InvokeHasAdmittedRequest(admissionGate);
            }

            Assert.That(hasAcceptedAll, Is.True);
        }

        [Test]
        public void HasAdmittedRequest_ExceedingMinuteBudget_RejectsExcessRequest()
        {
            object admissionGate = CreateAdmissionGate();
            for (int requestIndex = ZeroIndex; requestIndex < MaximumRequestsPerMinute; requestIndex++)
            {
                InvokeHasAdmittedRequest(admissionGate);
            }

            bool isExcessAccepted = InvokeHasAdmittedRequest(admissionGate);

            Assert.That(isExcessAccepted, Is.False);
        }

        [Test]
        public void HasAdmittedRequest_AfterMinuteWindowExpires_ResetsBudgetAndAcceptsRequest()
        {
            object admissionGate = CreateAdmissionGate();
            for (int requestIndex = ZeroIndex; requestIndex < MaximumRequestsPerMinute; requestIndex++)
            {
                InvokeHasAdmittedRequest(admissionGate);
            }
            FieldInfo windowField = admissionGate.GetType().GetField(WindowStartedFieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            windowField.SetValue(admissionGate, DateTime.UtcNow.AddMinutes(ExpiredWindowMinutesOffset));

            bool isAcceptedAfterReset = InvokeHasAdmittedRequest(admissionGate);

            Assert.That(isAcceptedAfterReset, Is.True);
        }

        private int AllocateGuestUserId()
        {
            int guestUserId = --_guestIdCounter;
            _registeredGuestIds.Add(guestUserId);
            return guestUserId;
        }

        private static string IssueGuestCredential(int guestUserId)
        {
            InvokeGuestCredentialsStatic(EnsureGuestAllowedMethodName, guestUserId);
            return (string)InvokeGuestCredentialsStatic(GetCredentialMethodName, guestUserId);
        }

        private static void ExpireGuestCredential(int guestUserId)
        {
            GetGuestCredentialsDictionary()[guestUserId].LastUsedAtUtc =
                DateTime.UtcNow.AddHours(ExpiredGuestHoursOffset);
        }

        private static GuestLobbyProfileAccessRequest CreateProfileAccessRequest(int guestUserId, string sessionToken)
        {
            return new GuestLobbyProfileAccessRequest
            {
                LobbyCode = LobbyCode,
                GuestViewerUserId = guestUserId,
                GuestSessionToken = sessionToken,
                ProfileOwnerUserId = RegisteredOwnerUserId
            };
        }

        private static void RegisterCallback(LobbyCallbackRegistry registry, string lobbyCode, int participantUserId,
            CommunicationState channelState)
        {
            ILobbyCallback callback = Substitute.For<ILobbyCallback, ICommunicationObject>();
            ((ICommunicationObject)callback).State.Returns(channelState);
            FieldInfo roomsField = typeof(LobbyCallbackRegistry).GetField(RoomCallbacksFieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            ConcurrentDictionary<string, ConcurrentDictionary<int, ILobbyCallback>> rooms =
                (ConcurrentDictionary<string, ConcurrentDictionary<int, ILobbyCallback>>)roomsField.GetValue(registry);
            ConcurrentDictionary<int, ILobbyCallback> participants = rooms.GetOrAdd(lobbyCode,
                _ => new ConcurrentDictionary<int, ILobbyCallback>());
            participants[participantUserId] = callback;
        }

        private static Dictionary<int, GuestParticipantCredential> GetGuestCredentialsDictionary()
        {
            Type credentialsType = Assembly.Load(ServicesAssemblyName).GetType(GuestCredentialsTypeName, true);
            FieldInfo field = credentialsType.GetField(CredentialsFieldName,
                BindingFlags.Static | BindingFlags.NonPublic);
            return (Dictionary<int, GuestParticipantCredential>)field.GetValue(null);
        }

        private static object InvokeGuestCredentialsStatic(string methodName, params object[] arguments)
        {
            Type credentialsType = Assembly.Load(ServicesAssemblyName).GetType(GuestCredentialsTypeName, true);
            MethodInfo method = credentialsType.GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic);
            return method.Invoke(null, arguments);
        }

        private static object CreateAdmissionGate()
        {
            Type gateType = Assembly.Load(ServicesAssemblyName).GetType(AdmissionGateTypeName, true);
            return Activator.CreateInstance(gateType, true);
        }

        private static bool InvokeHasAdmittedRequest(object admissionGate)
        {
            MethodInfo method = admissionGate.GetType().GetMethod(HasAdmittedRequestMethodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            return (bool)method.Invoke(admissionGate, null);
        }
    }
}
