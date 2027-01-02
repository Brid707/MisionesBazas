using System.ServiceModel;
using Model.Services;
using NUnit.Framework;
using FriendsFault = Model.IFriendShipService.FriendshipOperationResult;
using FriendsReason = Model.IFriendShipService.FriendshipFailureReason;
using RequestsFault = Model.IFriendsRequestService.FriendshipOperationResult;
using RequestsReason = Model.IFriendsRequestService.FriendshipFailureReason;

namespace Client.Model.Tests.Friendship
{
    /// <summary>Verifies typed storage faults and exact legacy identifiers at the client boundary.</summary>
    [TestFixture]
    public sealed class TestsSocialStorageFaults
    {
        [Test]
        public void TryHandleFault_RequestsStorageFault_TranslatesStorageFailure()
        {
            var result = new RequestsFault
            {
                IsSuccess = false,
                FailureReason = RequestsReason.PersistenceFailure
            };
            var fault = new FaultException<RequestsFault>(result);

            Assert.That(() => SocialServiceFaultHandler.TryHandleFault(fault),
                Throws.TypeOf<SocialQueryUnavailableException>().With.InnerException.SameAs(fault));
        }

        [Test]
        public void TryHandleFault_LegacyRequestsUnavailable_TranslatesStorageFailure()
        {
            var fault = new FaultException("FriendRequestsUnavailable");

            Assert.That(() => SocialServiceFaultHandler.TryHandleFault(fault),
                Throws.TypeOf<SocialQueryUnavailableException>());
        }

        [TestCase("FriendRequestsUnavailable extra")]
        [TestCase("AnotherFailure")]
        public void TryHandleFault_UnrelatedLegacyFault_DoesNotRecognize(string message)
        {
            var fault = new FaultException(message);

            bool isRecognized = SocialServiceFaultHandler.TryHandleFault(fault);

            Assert.That(isRecognized, Is.False);
        }

        [Test]
        public void TryHandleFault_SuccessfulResult_DoesNotRecognizeStorageFailure()
        {
            var result = new FriendsFault
            {
                IsSuccess = true,
                FailureReason = FriendsReason.PersistenceFailure
            };

            bool isRecognized = SocialServiceFaultHandler.TryHandleFault(new FaultException<FriendsFault>(result));

            Assert.That(isRecognized, Is.False);
        }
    }
}
