namespace Model.Services
{
    /// <summary>Describes the evaluation of a mission attempt.</summary>
    public sealed class MissionEvaluationSnapshot
    {
        public int MissionAttemptId { get; set; }

        public MissionAttemptEvaluationStatus MissionAttemptStatus { get; set; }

        public MissionEvaluationFailureReason MissionFailureReason { get; set; }

        public int EarnedXp { get; set; }

        public bool HasExperienceStorageIssue { get; set; }
    }
}
