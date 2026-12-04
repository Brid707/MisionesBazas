using System.Linq;
using System.ServiceModel;

using Application.Ports;
using NSubstitute;
using NUnit.Framework;
using Services.Contracts.Friendship;
using Services.Services;
using TrickTakingMissions.Logging.Abstractions.Ports;

using ApplicationStatus = Application.Models.AccountDeletionStatus;
using DeletionRequest = global::Services.DataContracts.AccountDeletionRequest;
using WireStatus = Services.DataContracts.AccountDeletionStatus;

namespace Server.Services.Tests
{
    [TestFixture]
    public sealed class TestsAccountDeletionContract
    {
        [TestCase(ApplicationStatus.Unavailable, WireStatus.Unavailable)]
        [TestCase(ApplicationStatus.Deleted, WireStatus.Deleted)]
        [TestCase(ApplicationStatus.AuthenticationRequired, WireStatus.AuthenticationRequired)]
        [TestCase(ApplicationStatus.InvalidPassword, WireStatus.InvalidPassword)]
        [TestCase(ApplicationStatus.ActiveParticipation, WireStatus.ActiveParticipation)]
        [TestCase(ApplicationStatus.InvalidRequest, WireStatus.InvalidRequest)]
        [TestCase(ApplicationStatus.ResultUnconfirmed, WireStatus.ResultUnconfirmed)]
        [TestCase((ApplicationStatus)999, WireStatus.Unavailable)]
        public void DeleteOwnAccount_ApplicationResult_MapsExplicitWireStatus(ApplicationStatus status,
            WireStatus expectedStatus)
        {
            IAccountDeletionUseCase deletion = Substitute.For<IAccountDeletionUseCase>();
            deletion.DeleteOwnAccount(Arg.Any<Application.Models.AccountDeletionRequest>()).Returns(status);
            var service = new AccountManagementService(Substitute.For<IAccountManagementUseCase>(),
                Substitute.For<ILoggerService>(), deletion);

            WireStatus result = service.DeleteOwnAccount(new DeletionRequest());

            Assert.That(result, Is.EqualTo(expectedStatus));
        }

        [Test]
        public void AccountDeletionRequest_TransportContract_DoesNotAcceptTargetAccount()
        {
            string[] expectedProperties =
            {
                "AccountSessionToken", "CurrentPasswordHash"
            };

            string[] properties = typeof(DeletionRequest).GetProperties()
                .Select(property => property.Name).OrderBy(name => name).ToArray();

            Assert.That(properties, Is.EqualTo(expectedProperties));
        }

        [Test]
        public void OnAccountDeleted_CallbackContract_IsOneWay()
        {
            System.Reflection.MethodInfo method = typeof(IFriendshipServiceCallback).GetMethod("OnAccountDeleted");

            var operation = (OperationContractAttribute)method.GetCustomAttributes(typeof(OperationContractAttribute),
                false).Single();

            Assert.That(operation.IsOneWay, Is.True);
        }
    }
}
