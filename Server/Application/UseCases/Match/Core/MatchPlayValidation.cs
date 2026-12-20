using System;
using System.Linq;
using Application.Models;
using Domain;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Application.UseCases
{
    /// <summary>Validates a participant play against the authoritative hand and public trick.</summary>
    internal static class MatchPlayValidation
    {
        internal static MatchRejectionReason GetRejection(MatchState matchState, CardPlaySubmission cardPlaySubmission,
            int participantSeat)
        {
            MatchRejectionReason playRejectionReason = MatchRejectionReason.None;
            if (matchState.MissionAttempt?.Phase == MissionAttemptPhase.Finished)
            {
                playRejectionReason = MatchRejectionReason.MissionAttemptFinished;
            }
            else if (matchState.MissionAttempt?.Phase !=
                Domain.MissionAttemptPhase.PlayingTricks)
            {
                playRejectionReason = MatchRejectionReason.MissionPreparationRequired;
            }
            if (playRejectionReason == MatchRejectionReason.None)
            {
                bool isDistressActive = (matchState.DistressStep !=
                    Domain.DistressSignalStep.None &&
                    matchState.DistressStep !=
                    Domain.DistressSignalStep.Completed) ||
                    matchState.PendingDistressPassCardIdsBySeat.Count > 0;
                if (isDistressActive)
                {
                    playRejectionReason = MatchRejectionReason.InvalidSubmission;
                }
                else
                {
                    playRejectionReason = GetActivePlayRejection(matchState, cardPlaySubmission, participantSeat);
                }
            }
            return playRejectionReason;
        }

        private static MatchRejectionReason GetActivePlayRejection(MatchState matchState,
            CardPlaySubmission cardPlaySubmission, int participantSeat)
        {
            MatchRejectionReason playRejectionReason = MatchRejectionReason.None;
            if (matchState.IsDealCompleted)
            {
                playRejectionReason = MatchRejectionReason.DealCompleted;
            }
            else if (cardPlaySubmission.ExpectedMatchStateVersion != matchState.MatchStateVersion)
            {
                playRejectionReason = MatchRejectionReason.StaleMatchState;
            }
            else
            {
                playRejectionReason = GetTurnAndHandRejection(matchState, cardPlaySubmission, participantSeat);
            }
            return playRejectionReason;
        }

        private static MatchRejectionReason GetTurnAndHandRejection(MatchState matchState,
            CardPlaySubmission cardPlaySubmission, int participantSeat)
        {
            MatchRejectionReason playRejectionReason = MatchRejectionReason.None;
            if (participantSeat != matchState.CurrentTurnPlayerSeat)
            {
                playRejectionReason = MatchRejectionReason.NotPlayerTurn;
            }
            else if (cardPlaySubmission.CardId < DeckRuleSet.MinimumCardId ||
                cardPlaySubmission.CardId > DeckRuleSet.TotalDeckSize ||
                !matchState.PlayerHandCardIdsBySeat[participantSeat].Contains(cardPlaySubmission.CardId))
            {
                playRejectionReason = MatchRejectionReason.CardNotInHand;
            }
            else
            {
                playRejectionReason = GetRuleRejection(matchState, cardPlaySubmission.CardId, participantSeat);
            }
            return playRejectionReason;
        }

        private static MatchRejectionReason GetRuleRejection(MatchState matchState, int candidateCardId,
            int participantSeat)
        {
            TrickPlayContext playContext = new TrickPlayContext
            {
                PlayerSeat = (byte)participantSeat,
                CurrentTurnSeat = (byte)matchState.CurrentTurnPlayerSeat,
                PlayerCount = matchState.ParticipantUserIds.Length,
                PlayerHandCards = matchState.PlayerHandCardIdsBySeat[participantSeat]
                    .Select(DeckRuleSet.GetCardById).ToArray(),
                CandidateCard = DeckRuleSet.GetCardById(candidateCardId),
                CurrentTrickPlayedCards = matchState.CurrentTrickCardPlays.Select((play, playOrder) => new TrickCardPlay
                {
                    PlayOrder = (byte)playOrder,
                    Seat = (byte)Array.IndexOf(matchState.ParticipantUserIds, play.PlayerUserId),
                    Card = DeckRuleSet.GetCardById(play.CardId)
                }).ToArray()
            };
            TrickPlayValidationResult validation = TrickFollowSuitRuleSet.ValidatePlay(playContext);
            return validation.IsLegal ? MatchRejectionReason.None : MatchRejectionReason.MustFollowLeadSuit;
        }
    }
}
