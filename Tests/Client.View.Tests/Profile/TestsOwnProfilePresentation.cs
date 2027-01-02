using System;
using System.IO;
using NUnit.Framework;
using View.Services;
using ViewModel.Models;

namespace Client.View.Tests.Profile
{
    [TestFixture]
    public sealed class TestsOwnProfilePresentation
    {
        [Test]
        public void Execute_ResourceReadFails_PreservesOriginalCause()
        {
            var original = new IOException("Resource unavailable.");

            ProfilePresentationException failure = null;
            try
            {
                ProfilePresentationBoundary.Execute<bool>(() => throw original);
            }
            catch (ProfilePresentationException ex)
            {
                failure = ex;
            }

            Assert.That(failure?.InnerException, Is.SameAs(original));
        }

        [Test]
        public void Execute_ProgrammingFault_DoesNotHideDefect()
        {
            var original = new NullReferenceException("Test defect.");

            TestDelegate action = () => ProfilePresentationBoundary.Execute<bool>(() => throw original);

            Assert.That(action, Throws.TypeOf<NullReferenceException>());
        }
    }
}
