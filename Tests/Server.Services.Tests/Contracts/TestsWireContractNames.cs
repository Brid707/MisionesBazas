using System;
using System.Linq;
using System.Runtime.Serialization;
using System.ServiceModel.Description;
using NUnit.Framework;
using Services.Contracts;
using Services.DataContracts;

namespace Server.Services.Tests.Contracts
{
    [TestFixture]
    public sealed class TestsWireContractNames
    {
        private const string LoginResultOperationName = "LoginResult";
        private const string StartGuestSessionOperationName = "StartGuestSession";

        [TestCase(typeof(UserRegistration), "UserRegister")]
        [TestCase(typeof(LobbyConfigurationRequest), "LobbySettings")]
        public void GetSchemaTypeName_RenamedContract_KeepsPublishedName(Type contractType, string publishedName)
        {
            string schemaTypeName = new XsdDataContractExporter().GetSchemaTypeName(contractType).Name;

            Assert.That(schemaTypeName, Is.EqualTo(publishedName));
        }

        [Test]
        public void GetContract_UserLoginCallback_KeepsPublishedOperationName()
        {
            ContractDescription loginContract = ContractDescription.GetContract(typeof(IUserLoginService));

            Assert.That(loginContract.Operations.Select(operation => operation.Name),
                Has.Member(LoginResultOperationName));
        }

        [Test]
        public void GetContract_UserLoginService_PublishesGuestSessionOperation()
        {
            ContractDescription loginContract = ContractDescription.GetContract(typeof(IUserLoginService));

            Assert.That(loginContract.Operations.Select(operation => operation.Name),
                Has.Member(StartGuestSessionOperationName));
        }
    }
}
