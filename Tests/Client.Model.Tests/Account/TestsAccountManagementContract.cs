using System.Linq;
using System.ServiceModel.Description;
using Model.Services;
using NUnit.Framework;

namespace Client.Model.Tests.Account
{
    [TestFixture]
    public sealed class TestsAccountManagementContract
    {
        private const string PublishedContractName = "IAccountManagementService";
        private const string ConfiguredContractName = "Model.Services.IAccountManagementService";
        private ContractDescription _contract;

        [SetUp]
        public void SetUp()
        {
            _contract = ContractDescription.GetContract(typeof(IAccountManagementServiceChannel));
        }

        [Test]
        public void GetContract_ChannelInterface_KeepsPublishedName()
        {
            Assert.That(_contract.Name, Is.EqualTo(PublishedContractName));
        }

        [Test]
        public void GetContract_ChannelInterface_MatchesConfiguredEndpoint()
        {
            Assert.That(_contract.ConfigurationName, Is.EqualTo(ConfiguredContractName));
        }

        [Test]
        public void GetContract_ChannelInterface_KeepsPublishedOperations()
        {
            Assert.That(_contract.Operations.Select(operation => operation.Name).Distinct(),
                Is.EquivalentTo(new[] { "DeleteOwnAccount", "RegisterUser" }));
        }
    }
}
