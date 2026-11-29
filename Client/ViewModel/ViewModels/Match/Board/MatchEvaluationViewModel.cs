using Model.GameServices;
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
        private const string MissionEvaluationUnavailableCode = "MissionEvaluationUnavailable";
        private const string MissionEvaluationUnavailableKey = "MissionEvaluation_Error_Unavailable";
        private const string MissionRetryPreparationUnavailableCode = "MissionRetryPreparationUnavailable";
        private const string MissionRetryPreparationUnavailableKey = "MissionRetry_Error_PreparationUnavailable";
        private const string RadioErrorPrefix = "Radio_Error_";
        private const string MissionPreparationUnavailableKey = "MissionPreparation_Error_OperationUnavailable";

        private MissionAttemptEvaluationStatus? _status;
        private string _failureReason;
        private bool _isPreparationComplete;

        public bool IsMissionAttemptFinished => IsMissionAttemptSucceeded || IsMissionAttemptFailed;

        public bool IsMissionAttemptSucceeded => _status == MissionAttemptEvaluationStatus.Succeeded;

        public bool IsMissionAttemptFailed => _status == MissionAttemptEvaluationStatus.Failed;

        public bool IsTrickTurnVisible => _isPreparationComplete && !IsMissionAttemptFinished;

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
            NotifyMissionEvaluationProperties();
        }

        public string GetMatchFaultFeedback(MatchAccessFault matchAccessFault, bool hasPendingRadio,
            bool hasPendingPreparation)
        {
            string feedbackResourceKey = MatchAccessUnavailableKey;
            if (matchAccessFault?.FailureCode == nameof(MissionObjectiveDraftRejectionReason.RequestLimitReached))
            {
                feedbackResourceKey = MissionDraftRequestLimitKey;
            }
            else if (matchAccessFault?.FailureCode == MissionEvaluationUnavailableCode)
            {
                feedbackResourceKey = MissionEvaluationUnavailableKey;
            }
            if (matchAccessFault?.FailureCode == MissionRetryPreparationUnavailableCode)
            {
                feedbackResourceKey = MissionRetryPreparationUnavailableKey;
            }
            if (hasPendingRadio &&
                (matchAccessFault?.FailureCode == nameof(RadioCommunicationFailureReason.OperationUnavailable) ||
                    matchAccessFault?.FailureCode == nameof(RadioCommunicationFailureReason.RequestLimitReached)))
            {
                feedbackResourceKey = RadioErrorPrefix + matchAccessFault.FailureCode;
            }
            if (hasPendingPreparation)
            {
                feedbackResourceKey = MissionPreparationUnavailableKey;
            }
            return feedbackResourceKey;
        }

        public void NotifyMissionEvaluationProperties()
        {
            OnPropertyChanged(nameof(IsMissionAttemptFinished));
            OnPropertyChanged(nameof(IsMissionAttemptSucceeded));
            OnPropertyChanged(nameof(IsMissionAttemptFailed));
            OnPropertyChanged(nameof(IsTrickTurnVisible));
            OnPropertyChanged(nameof(MissionEvaluationFeedbackResourceKey));
        }
    }
}
