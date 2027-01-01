using System.Globalization;
using Model.Services;
using ViewModel.Base;

namespace ViewModel.ViewModels
{
    public sealed class MatchEvaluationViewModel : ViewModelBase
    {
        private const string MissionEvaluationInProgressKey = "MissionEvaluation_Label_InProgress";
        private const string MissionEvaluationSucceededKey = "MissionEvaluation_Label_Succeeded";
        private const string MissionEvaluationErrorPrefix = "MissionEvaluation_Error_";
        private const string MatchAccessUnavailableKey = "Match_Error_AccessUnavailable";
        private const string MissionDraftRequestLimitKey = "MissionDraft_Error_RequestLimitReached";
        private const string MissionEvaluationUnavailableKey = "MissionEvaluation_Error_Unavailable";
        private const string MissionRetryPreparationUnavailableKey = "MissionRetry_Error_PreparationUnavailable";
        private const string RadioErrorPrefix = "Radio_Error_";
        private const string MissionPreparationUnavailableKey = "MissionPreparation_Error_OperationUnavailable";
        private const string XpGainDisplayFormat = "+{0} XP";

        private MissionAttemptEvaluationStatus? _status;
        private string _failureReason;
        private bool _isPreparationComplete;
        private int _earnedXp;
        private bool _hasExperienceStorageIssue;

        public bool IsMissionAttemptFinished => IsMissionAttemptSucceeded || IsMissionAttemptFailed;

        public bool IsMissionAttemptSucceeded => _status == MissionAttemptEvaluationStatus.Succeeded;

        public bool IsMissionAttemptFailed => _status == MissionAttemptEvaluationStatus.Failed;

        public bool IsTrickTurnVisible => _isPreparationComplete && !IsMissionAttemptFinished;

        public int EarnedXp => _earnedXp;

        public bool HasMissionEarnedXp => IsMissionAttemptSucceeded && _earnedXp > 0;

        public bool IsExperienceStorageWarningVisible => HasMissionEarnedXp && _hasExperienceStorageIssue;

        public string MissionEarnedXpDisplay => HasMissionEarnedXp
            ? string.Format(CultureInfo.InvariantCulture, XpGainDisplayFormat, _earnedXp)
            : string.Empty;

        public string MissionEvaluationFeedbackResourceKey
        {
            get
            {
                string feedbackResourceKey = MissionEvaluationInProgressKey;
                if (IsMissionAttemptSucceeded)
                {
                    feedbackResourceKey = MissionEvaluationSucceededKey;
                }
                else if (IsMissionAttemptFailed)
                {
                    feedbackResourceKey = MissionEvaluationErrorPrefix + _failureReason;
                }
                return feedbackResourceKey;
            }
        }

        public void ApplyEvaluation(MissionEvaluationSnapshot evaluation, bool isPreparationComplete)
        {
            _status = evaluation?.MissionAttemptStatus;
            _failureReason = evaluation?.MissionFailureReason != null
                ? evaluation.MissionFailureReason.ToString()
                : null;
            _isPreparationComplete = isPreparationComplete;
            _earnedXp = evaluation?.MissionAttemptStatus == MissionAttemptEvaluationStatus.Succeeded
                ? evaluation.EarnedXp
                : 0;
            _hasExperienceStorageIssue = evaluation?.HasExperienceStorageIssue ?? false;
            NotifyMissionEvaluationProperties();
        }

        public string GetMatchFaultFeedback(MatchAccessFault matchAccessFault, bool hasPendingRadio,
            bool hasPendingPreparation)
        {
            if (hasPendingPreparation)
            {
                return MissionPreparationUnavailableKey;
            }

            if (matchAccessFault == null)
            {
                return MatchAccessUnavailableKey;
            }

            return ResolveAccessFailureFeedback(matchAccessFault.FailureReason, hasPendingRadio);
        }

        private static string ResolveAccessFailureFeedback(MatchAccessFailureReason failureReason,
            bool hasPendingRadio)
        {
            if (hasPendingRadio && (failureReason == MatchAccessFailureReason.OperationUnavailable ||
                failureReason == MatchAccessFailureReason.RequestLimitReached))
            {
                return RadioErrorPrefix + failureReason;
            }

            switch (failureReason)
            {
                case MatchAccessFailureReason.RequestLimitReached:
                    return MissionDraftRequestLimitKey;
                case MatchAccessFailureReason.MissionEvaluationUnavailable:
                    return MissionEvaluationUnavailableKey;
                case MatchAccessFailureReason.MissionRetryPreparationUnavailable:
                    return MissionRetryPreparationUnavailableKey;
                default:
                    return MatchAccessUnavailableKey;
            }
        }

        public void NotifyMissionEvaluationProperties()
        {
            OnPropertyChanged(nameof(IsMissionAttemptFinished));
            OnPropertyChanged(nameof(IsMissionAttemptSucceeded));
            OnPropertyChanged(nameof(IsMissionAttemptFailed));
            OnPropertyChanged(nameof(IsTrickTurnVisible));
            OnPropertyChanged(nameof(EarnedXp));
            OnPropertyChanged(nameof(HasMissionEarnedXp));
            OnPropertyChanged(nameof(IsExperienceStorageWarningVisible));
            OnPropertyChanged(nameof(MissionEarnedXpDisplay));
            OnPropertyChanged(nameof(MissionEvaluationFeedbackResourceKey));
        }
    }
}
