using System;
using System.Collections.Generic;
using System.Globalization;
using System.Resources;
using System.ServiceModel;

using NSubstitute;
using NUnit.Framework;

using Contract = Model.GameServices;
using Resources = View.Properties.Langs.Resources;

namespace Client.View.Tests
{
    [TestFixture]
    public sealed class TestsDistressSignalCorrections
    {
        private const string DistressFailurePrefix = "Distress_Error_";
        public static IEnumerable<TestCaseData> LocalizedFailureCases()
        {
            foreach (Contract.DistressSignalFailureReason failure in Enum.GetValues(typeof(Contract
                .DistressSignalFailureReason)))
            {
                if (failure != Contract.DistressSignalFailureReason.None)
                {
                    foreach (string languageCode in new[]
                    {
                        "es-MX",
                        "en-US"
                    })
                    {
                        yield return new TestCaseData(failure, languageCode);
                    }
                }
            }
        }

        [TestCaseSource(nameof(LocalizedFailureCases))]
        public void GetResourceSet_SupportedLanguage_ReturnsResources(Contract.DistressSignalFailureReason failure,
            string languageCode)
        {
            string resourceKey = DistressFailurePrefix + failure;
            CultureInfo culture = CultureInfo.GetCultureInfo(languageCode);

            ResourceSet resources = Resources.ResourceManager.GetResourceSet(culture, true, false);

            Assert.That(resources, Is.Not.Null);
        }

        [TestCaseSource(nameof(LocalizedFailureCases))]
        public void GetString_DistressRejection_ReturnsExplicitTranslation(
            Contract.DistressSignalFailureReason failure, string languageCode)
        {
            string resourceKey = DistressFailurePrefix + failure;
            CultureInfo culture = CultureInfo.GetCultureInfo(languageCode);

            ResourceSet resources = Resources.ResourceManager.GetResourceSet(culture, true, false);

            Assert.That(resources.GetString(resourceKey), Is.Not.Null.And.Not.Empty);
        }

        [TestCaseSource(nameof(LocalizedFailureCases))]
        public void GetString_DistressRejection_UsesSelectedLanguage(Contract.DistressSignalFailureReason failure,
            string languageCode)
        {
            string resourceKey = DistressFailurePrefix + failure;
            CultureInfo culture = CultureInfo.GetCultureInfo(languageCode);

            ResourceSet resources = Resources.ResourceManager.GetResourceSet(culture, true, false);

            Assert.That(Resources.ResourceManager.GetString(resourceKey, culture),
                Is.EqualTo(resources.GetString(resourceKey)));
        }
    }
}
