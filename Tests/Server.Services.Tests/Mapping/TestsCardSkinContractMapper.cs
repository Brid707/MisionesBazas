using System;
using System.Collections.Generic;
using System.Linq;
using Application.Models;
using NUnit.Framework;
using Services.DataContracts;
using Services.Mapping;
using TestSupport;

namespace Server.Services.Tests.Mapping
{
    [TestFixture]
    public sealed class TestsCardSkinContractMapper
    {
        private static IEnumerable<CardSkinChangeStatus> RejectedStatuses =>
            Enum.GetValues(typeof(CardSkinChangeStatus)).Cast<CardSkinChangeStatus>()
                .Where(status => status != CardSkinChangeStatus.Changed);

        [TestCaseSource(nameof(RejectedStatuses))]
        public void MapFailureReason_RejectedStatus_ReturnsDeclaredReason(CardSkinChangeStatus status)
        {
            PlayerProfileFailureReason failureReason = CardSkinContractMapper.MapFailureReason(status);

            Assert.That(Enum.IsDefined(typeof(PlayerProfileFailureReason), failureReason), Is.True);
        }

        [Test]
        public void MapFailureReason_ConfirmedChange_RejectsValue()
        {
            ArgumentOutOfRangeException failure = ExceptionCapture.Capture<ArgumentOutOfRangeException>(
                () => CardSkinContractMapper.MapFailureReason(CardSkinChangeStatus.Changed));

            Assert.That(failure, Is.Not.Null);
        }
    }
}
