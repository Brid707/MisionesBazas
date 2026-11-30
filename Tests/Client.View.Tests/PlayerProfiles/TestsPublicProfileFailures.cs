using System.Configuration;
using System.Reflection;
using System.ServiceModel;
using System.Threading.Tasks;
using System;
using Model.PlayerProfileService;
using Model.Services;
using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.View.Tests
{
    [TestFixture]
    public sealed class TestsPublicProfileFailures
    {
        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void Photo_CorruptBytes_DecoderReturnsDefaultWithoutThrowing()
        {
            Type converterType = Assembly.Load("View").GetType("View.Converters.ByteArrayToImageSourceConverter", true);
            object converter = Activator.CreateInstance(converterType);
            object image = converterType.GetMethod("Convert").Invoke(converter, new object[]
            {
                new byte[] { 1, 2, 3, 4 }, typeof(object), null, System.Globalization.CultureInfo.InvariantCulture
            });
            Assert.That(image, Is.Null);
        }
    }
}
