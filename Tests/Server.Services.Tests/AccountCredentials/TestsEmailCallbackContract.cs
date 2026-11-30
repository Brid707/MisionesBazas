using System.Reflection;
using System.ServiceModel;

using NUnit.Framework;

namespace Server.Services.Tests
{
    [TestFixture]
    public sealed class TestsEmailCallbackContract
    {
        [Test]
        public void LoginResult_RenamedBoolean_PreservesPublishedParameterName()
        {
            ParameterInfo parameter = typeof(global::Services.Contracts.IUserLoginCallback)
                .GetMethod("LoginResult").GetParameters()[0];

            string wireName = parameter.GetCustomAttribute<MessageParameterAttribute>().Name;

            Assert.That(wireName, Is.EqualTo("success"));
        }
    }
}
