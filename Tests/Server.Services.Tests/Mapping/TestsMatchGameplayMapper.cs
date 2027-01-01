using NUnit.Framework;
using Services.Mapping;
using AppModels = Application.Models;
using Contract = Services.DataContracts;

namespace Server.Services.Tests.Mapping
{
    [TestFixture]
    public sealed class TestsMatchGameplayMapper
    {
        [TestCase(true)]
        [TestCase(false)]
        public void MapSnapshot_MissionEvaluation_PreservesExperienceStorageIssue(bool hasStorageIssue)
        {
            var snapshot = new AppModels.PlayerMatchSnapshot
            {
                MissionEvaluation = new AppModels.MissionEvaluationSnapshot
                {
                    HasExperienceStorageIssue = hasStorageIssue
                }
            };

            Contract.PlayerMatchSnapshot mappedSnapshot = MatchGameplayMapper.MapSnapshot(snapshot);

            Assert.That(mappedSnapshot.MissionEvaluation.HasExperienceStorageIssue, Is.EqualTo(hasStorageIssue));
        }
    }
}
