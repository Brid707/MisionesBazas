using System;
using System.Globalization;
using System.Reflection;
using System.Threading;
using NUnit.Framework;

namespace Client.View.Tests
{
    [TestFixture]
    public sealed class TestsByteArrayToImageSourceConverter
    {
        [Test]
        [Apartment(ApartmentState.STA)]
        public void Convert_CorruptBytes_ReturnsNullWithoutThrowing()
        {
            Type converterType = Assembly.Load("View").GetType("View.Converters.ByteArrayToImageSourceConverter", true);
            object converter = Activator.CreateInstance(converterType);

            object image = converterType.GetMethod("Convert").Invoke(converter, new object[]
            {
                new byte[] { 1, 2, 3, 4 }, typeof(object), null, CultureInfo.InvariantCulture
            });

            Assert.That(image, Is.Null);
        }
    }
}
