using Model.Services;
using NUnit.Framework;
using DepartureResolutionFailureReasonContract = Model.GameServices.DepartureResolutionFailureReason;
using DepartureResolutionFaultContract = Model.GameServices.DepartureResolutionFault;
using DistressSignalFailureReasonContract = Model.GameServices.DistressSignalFailureReason;
using DistressSignalFaultContract = Model.GameServices.DistressSignalFault;
using MatchAccessFailureReasonContract = Model.GameServices.MatchAccessFailureReason;
using MatchAccessFaultContract = Model.GameServices.MatchAccessFault;
using MissionPreparationFailureReasonContract = Model.GameServices.MissionPreparationFailureReason;
using MissionPreparationFaultContract = Model.GameServices.MissionPreparationFault;
using RadioCommunicationFailureReasonContract = Model.GameServices.RadioCommunicationFailureReason;
using RadioCommunicationFaultContract = Model.GameServices.RadioCommunicationFault;

namespace Client.Model.Tests.Match
{
    [TestFixture]
    public sealed class TestsMatchFailureContractMapper
    {
        private const int UnknownValue = int.MaxValue;

        [Test]
        public void MapAccessFault_MissingDetail_ReturnsNull()
        {
            MatchAccessFault accessFault = MatchFailureContractMapper.MapAccessFault(null);

            Assert.That(accessFault, Is.Null);
        }

        [Test]
        public void MapAccessFault_UnknownReason_ReturnsSafeReason()
        {
            var fault = new MatchAccessFaultContract
            {
                FailureReason = (MatchAccessFailureReasonContract)UnknownValue
            };

            MatchAccessFault accessFault = MatchFailureContractMapper.MapAccessFault(fault);

            Assert.That(accessFault.FailureReason, Is.EqualTo(MatchAccessFailureReason.OperationUnavailable));
        }

        [Test]
        public void MapRadioFailure_MissingDetail_ReturnsNull()
        {
            RadioCommunicationFailureReason? failureReason = MatchFailureContractMapper.MapRadioFailure(null);

            Assert.That(failureReason, Is.Null);
        }

        [Test]
        public void MapRadioFailure_UnknownReason_ReturnsSafeReason()
        {
            var fault = new RadioCommunicationFaultContract
            {
                FailureReason = (RadioCommunicationFailureReasonContract)UnknownValue
            };

            RadioCommunicationFailureReason? failureReason = MatchFailureContractMapper.MapRadioFailure(fault);

            Assert.That(failureReason, Is.EqualTo(RadioCommunicationFailureReason.InvalidSubmission));
        }

        [Test]
        public void MapPreparationFailure_MissingDetail_ReturnsNull()
        {
            MissionPreparationFailureReason? failureReason = MatchFailureContractMapper.MapPreparationFailure(null);

            Assert.That(failureReason, Is.Null);
        }

        [Test]
        public void MapPreparationFailure_UnknownReason_ReturnsSafeReason()
        {
            var fault = new MissionPreparationFaultContract
            {
                FailureReason = (MissionPreparationFailureReasonContract)UnknownValue
            };

            MissionPreparationFailureReason? failureReason = MatchFailureContractMapper.MapPreparationFailure(fault);

            Assert.That(failureReason, Is.EqualTo(MissionPreparationFailureReason.InvalidSubmission));
        }

        [Test]
        public void MapDistressFailure_MissingDetail_ReturnsNull()
        {
            DistressSignalFailureReason? failureReason = MatchFailureContractMapper.MapDistressFailure(null);

            Assert.That(failureReason, Is.Null);
        }

        [Test]
        public void MapDistressFailure_UnknownReason_ReturnsSafeReason()
        {
            var fault = new DistressSignalFaultContract
            {
                FailureReason = (DistressSignalFailureReasonContract)UnknownValue
            };

            DistressSignalFailureReason? failureReason = MatchFailureContractMapper.MapDistressFailure(fault);

            Assert.That(failureReason, Is.EqualTo(DistressSignalFailureReason.OperationUnavailable));
        }

        [Test]
        public void MapDepartureFailure_MissingDetail_ReturnsNull()
        {
            DepartureResolutionFailureReason? failureReason = MatchFailureContractMapper.MapDepartureFailure(null);

            Assert.That(failureReason, Is.Null);
        }

        [Test]
        public void MapDepartureFailure_UnknownReason_ReturnsSafeReason()
        {
            var fault = new DepartureResolutionFaultContract
            {
                FailureReason = (DepartureResolutionFailureReasonContract)UnknownValue
            };

            DepartureResolutionFailureReason? failureReason = MatchFailureContractMapper.MapDepartureFailure(fault);

            Assert.That(failureReason, Is.EqualTo(DepartureResolutionFailureReason.OperationUnavailable));
        }
    }
}
