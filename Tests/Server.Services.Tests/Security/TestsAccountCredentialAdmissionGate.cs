using System;
using System.Reflection;
using NUnit.Framework;

namespace Server.Services.Tests.Security
{
    [TestFixture]
    public sealed class TestsAccountCredentialAdmissionGate
    {
        private const string ServicesAssemblyName = "Services";
        private const string AdmissionGateTypeName = "Services.Services.AccountCredentialAdmissionGate";
        private const string HasAdmittedRequestMethodName = "HasAdmittedRequest";
        private const string WindowStartedFieldName = "_windowStartedAtUtc";
        private const int MaximumRequestsPerMinute = 120;
        private const int ZeroIndex = 0;
        private const int ExpiredWindowMinutesOffset = -2;

        [Test]
        public void HasAdmittedRequest_RequestsWithinMinuteBudget_AcceptsAllUpToLimit()
        {
            object admissionGate = CreateAdmissionGate();
            bool hasAcceptedAll = true;

            for (int requestIndex = ZeroIndex; requestIndex < MaximumRequestsPerMinute; requestIndex++)
            {
                hasAcceptedAll = hasAcceptedAll && HasAdmittedRequest(admissionGate);
            }

            Assert.That(hasAcceptedAll, Is.True);
        }

        [Test]
        public void HasAdmittedRequest_ExceedingMinuteBudget_RejectsExcessRequest()
        {
            object admissionGate = CreateAdmissionGate();
            ExhaustRequestBudget(admissionGate);

            bool isExcessAccepted = HasAdmittedRequest(admissionGate);

            Assert.That(isExcessAccepted, Is.False);
        }

        [Test]
        public void HasAdmittedRequest_AfterMinuteWindowExpires_ResetsBudgetAndAcceptsRequest()
        {
            object admissionGate = CreateAdmissionGate();
            ExhaustRequestBudget(admissionGate);
            FieldInfo windowField = admissionGate.GetType().GetField(WindowStartedFieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            windowField.SetValue(admissionGate, DateTime.UtcNow.AddMinutes(ExpiredWindowMinutesOffset));

            bool isAcceptedAfterReset = HasAdmittedRequest(admissionGate);

            Assert.That(isAcceptedAfterReset, Is.True);
        }

        private static object CreateAdmissionGate()
        {
            Type gateType = Assembly.Load(ServicesAssemblyName).GetType(AdmissionGateTypeName, true);
            return Activator.CreateInstance(gateType, true);
        }

        private static void ExhaustRequestBudget(object admissionGate)
        {
            for (int requestIndex = ZeroIndex; requestIndex < MaximumRequestsPerMinute; requestIndex++)
            {
                HasAdmittedRequest(admissionGate);
            }
        }

        private static bool HasAdmittedRequest(object admissionGate)
        {
            MethodInfo method = admissionGate.GetType().GetMethod(HasAdmittedRequestMethodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            return (bool)method.Invoke(admissionGate, null);
        }
    }
}
