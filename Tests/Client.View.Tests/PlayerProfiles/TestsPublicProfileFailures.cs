using System;
using System.Reflection;

using NSubstitute;
using NUnit.Framework;
using TrickTakingMissions.Logging.Abstractions.Ports;

namespace Client.View.Tests
{
    [TestFixture]
    public sealed class TestsPublicProfileFailures
    {
        private const int UserNotFoundMessageCode = 1051;

        [TestCase("es-MX", "No encontramos a ese usuario.")]
        [TestCase("en-US", "User not found.")]
        public void ResolveMessage_MissingUser_UsesSelectedLanguage(string cultureName, string expectedText)
        {
            Assembly viewAssembly = Assembly.Load("View");
            Type resourceType = viewAssembly.GetType("View.Properties.Langs.Resources", true);
            PropertyInfo cultureProperty = resourceType.GetProperty("Culture");
            object previousCulture = cultureProperty.GetValue(null);
            Type dialogType = viewAssembly.GetType("View.Services.WpfDialogService", true);
            object dialogs = Activator.CreateInstance(dialogType,
                new object[]
                {
                    Substitute.For<ILoggerService>()
                });
            string actualText;

            try
            {
                cultureProperty.SetValue(null, new System.Globalization.CultureInfo(cultureName));
                actualText = (string)dialogType.GetMethod("ResolveMessage", BindingFlags.Instance |
                    BindingFlags.NonPublic).Invoke(dialogs, new object[]
                    {
                        UserNotFoundMessageCode
                    });
            }
            finally
            {
                cultureProperty.SetValue(null, previousCulture);
            }

            Assert.That(actualText, Is.EqualTo(expectedText));
        }

        [Test]
        [Apartment(System.Threading.ApartmentState.STA)]
        public void Photo_CorruptBytes_DecoderReturnsDefaultWithoutThrowing()
        {
            Type converterType = Assembly.Load("View").GetType("View.Converters.ByteArrayToImageSourceConverter", true);
            object converter = Activator.CreateInstance(converterType);

            object image = converterType.GetMethod("Convert").Invoke(converter, new object[]
            {
                new byte[]
                {
                    1, 2, 3, 4
                },
                typeof(object),
                null,
                System.Globalization.CultureInfo.InvariantCulture
            });

            Assert.That(image, Is.Null);
        }
    }
}
