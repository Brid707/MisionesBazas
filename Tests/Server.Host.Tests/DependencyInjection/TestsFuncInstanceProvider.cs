using System;

using Host.DependencyInjection;
using NUnit.Framework;

namespace Server.Host.Tests.DependencyInjection
{
    [TestFixture]
    public sealed class TestsFuncInstanceProvider
    {
        private const int ZeroCount = 0;
        private const int SingleInvocationCount = 1;

        [Test]
        public void GetInstance_WithoutMessage_InvokesFactoryAndReturnsInstance()
        {
            DummyService expectedService = new DummyService();
            FuncInstanceProvider<DummyService> provider = new FuncInstanceProvider<DummyService>(() => expectedService);

            object resolvedInstance = provider.GetInstance(null);

            Assert.That(resolvedInstance, Is.SameAs(expectedService));
        }

        [Test]
        public void GetInstance_WithNullMessage_InvokesFactoryAndReturnsInstance()
        {
            int invocationCount = ZeroCount;
            FuncInstanceProvider<DummyService> provider = new FuncInstanceProvider<DummyService>(() =>
            {
                invocationCount++;
                return new DummyService();
            });

            object resolvedInstance = provider.GetInstance(null, null);

            Assert.That(resolvedInstance is DummyService && invocationCount == SingleInvocationCount, Is.True);
        }

        [Test]
        public void ReleaseInstance_DisposableInstance_CallsDispose()
        {
            DisposableDummyService service = new DisposableDummyService();
            FuncInstanceProvider<DisposableDummyService> provider =
                new FuncInstanceProvider<DisposableDummyService>(() => service);

            provider.ReleaseInstance(null, service);

            Assert.That(service.IsDisposed, Is.True);
        }

        [Test]
        public void ReleaseInstance_NonDisposableInstance_DoesNotThrow()
        {
            DummyService service = new DummyService();
            FuncInstanceProvider<DummyService> provider = new FuncInstanceProvider<DummyService>(() => service);

            TestDelegate releaseInstance = () => provider.ReleaseInstance(null, service);

            Assert.That(releaseInstance, Throws.Nothing);
        }

        [Test]
        public void ReleaseInstance_NullInstance_DoesNotThrow()
        {
            FuncInstanceProvider<DummyService> provider =
                new FuncInstanceProvider<DummyService>(() => new DummyService());

            TestDelegate releaseInstance = () => provider.ReleaseInstance(null, null);

            Assert.That(releaseInstance, Throws.Nothing);
        }

        private sealed class DummyService
        {
        }

        private sealed class DisposableDummyService : IDisposable
        {
            public bool IsDisposed { get; private set; }

            public void Dispose()
            {
                IsDisposed = true;
            }
        }
    }
}
