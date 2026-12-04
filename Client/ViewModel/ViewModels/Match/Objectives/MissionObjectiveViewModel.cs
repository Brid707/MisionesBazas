using System;

using Model.GameServices;
using ViewModel.Models;

namespace ViewModel.ViewModels
{
    public sealed class MissionObjectiveViewModel
    {
        private const string ObjectiveStatusPrefix = "MissionEvaluation_Objective_";

        public MissionObjectiveViewModel(MissionObjectiveSnapshot objective)
        {
            MissionObjectiveId = objective.MissionObjectiveId;
            CardId = objective.CardId;
            Token = MapTokenKind(objective.Token);
            Status = objective.Status;
            CompletedAtTrickNumber = objective.CompletedAtTrickNumber;
        }

        public Guid MissionObjectiveId { get; }

        public int? CardId { get; }

        public MissionObjectiveTokenKind Token { get; }

        public MissionObjectiveStatus Status { get; }

        public int? CompletedAtTrickNumber { get; }

        public bool IsCompleted => Status == MissionObjectiveStatus.Completed;

        public bool IsFailed => Status == MissionObjectiveStatus.Failed;

        public string ObjectiveStatusResourceKey => ObjectiveStatusPrefix + Status;

        private static MissionObjectiveTokenKind MapTokenKind(MissionObjectiveToken token)
        {
            MissionObjectiveTokenKind tokenKind;
            switch (token)
            {
                case MissionObjectiveToken.OrderOne:
                    tokenKind = MissionObjectiveTokenKind.OrderOne;
                    break;
                case MissionObjectiveToken.OrderTwo:
                    tokenKind = MissionObjectiveTokenKind.OrderTwo;
                    break;
                case MissionObjectiveToken.OrderThree:
                    tokenKind = MissionObjectiveTokenKind.OrderThree;
                    break;
                case MissionObjectiveToken.OrderFour:
                    tokenKind = MissionObjectiveTokenKind.OrderFour;
                    break;
                case MissionObjectiveToken.OrderFive:
                    tokenKind = MissionObjectiveTokenKind.OrderFive;
                    break;
                case MissionObjectiveToken.ArrowOne:
                    tokenKind = MissionObjectiveTokenKind.ArrowOne;
                    break;
                case MissionObjectiveToken.ArrowTwo:
                    tokenKind = MissionObjectiveTokenKind.ArrowTwo;
                    break;
                case MissionObjectiveToken.ArrowThree:
                    tokenKind = MissionObjectiveTokenKind.ArrowThree;
                    break;
                case MissionObjectiveToken.ArrowFour:
                    tokenKind = MissionObjectiveTokenKind.ArrowFour;
                    break;
                case MissionObjectiveToken.Omega:
                    tokenKind = MissionObjectiveTokenKind.Omega;
                    break;
                default:
                    tokenKind = MissionObjectiveTokenKind.None;
                    break;
            }

            return tokenKind;
        }
    }
}
