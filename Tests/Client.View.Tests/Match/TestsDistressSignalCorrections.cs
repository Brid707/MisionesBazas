using System.Collections.Generic;
using System.Globalization;
using System.ServiceModel;
using System;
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
            foreach (Contract.DistressSignalFailureReason failure in
                Enum.GetValues(typeof(Contract.DistressSignalFailureReason)))
            {
                if (failure != Contract.DistressSignalFailureReason.None)
                {
                    foreach (string languageCode in new[] { "es-MX", "en-US" })
                    {
                        yield return new TestCaseData(failure, languageCode);
                    }
                }
            }
        }

        [TestCaseSource(nameof(LocalizedFailureCases))]
        public void DistressRejection_HasExplicitTranslation(Contract.DistressSignalFailureReason failure,
            string languageCode)
        {
            string resourceKey = DistressFailurePrefix + failure;
            var culture = CultureInfo.GetCultureInfo(languageCode);
            var resources = Resources.ResourceManager.GetResourceSet(culture, true, false);
            Assert.That(resources, Is.Not.Null);
            Assert.That(resources.GetString(resourceKey), Is.Not.Null.And.Not.Empty);
            Assert.That(Resources.ResourceManager.GetString(resourceKey, culture),
                Is.EqualTo(resources.GetString(resourceKey)));
        }
    }
}
