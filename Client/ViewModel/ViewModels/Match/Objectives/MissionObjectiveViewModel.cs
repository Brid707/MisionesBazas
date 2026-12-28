using System;
using System.Collections.Generic;
using Model.GameServices;
using ViewModel.Models;

namespace ViewModel.ViewModels
{
    public sealed class MissionObjectiveViewModel
    {
        private const string ObjectiveStatusPrefix = "MissionEvaluation_Status_Objective";

        private static readonly IReadOnlyDictionary<MissionObjectiveToken, MissionObjectiveTokenKind>
            TokenKindsByToken = new Dictionary<MissionObjectiveToken, MissionObjectiveTokenKind>
            {
                [MissionObjectiveToken.OrderOne] = MissionObjectiveTokenKind.OrderOne,
                [MissionObjectiveToken.OrderTwo] = MissionObjectiveTokenKind.OrderTwo,
                [MissionObjectiveToken.OrderThree] = MissionObjectiveTokenKind.OrderThree,
                [MissionObjectiveToken.OrderFour] = MissionObjectiveTokenKind.OrderFour,
                [MissionObjectiveToken.OrderFive] = MissionObjectiveTokenKind.OrderFive,
                [MissionObjectiveToken.ArrowOne] = MissionObjectiveTokenKind.ArrowOne,
                [MissionObjectiveToken.ArrowTwo] = MissionObjectiveTokenKind.ArrowTwo,
                [MissionObjectiveToken.ArrowThree] = MissionObjectiveTokenKind.ArrowThree,
                [MissionObjectiveToken.ArrowFour] = MissionObjectiveTokenKind.ArrowFour,
                [MissionObjectiveToken.Omega] = MissionObjectiveTokenKind.Omega
            };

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
            return TokenKindsByToken.TryGetValue(token, out MissionObjectiveTokenKind tokenKind)
                ? tokenKind
                : MissionObjectiveTokenKind.None;
        }
    }
}
