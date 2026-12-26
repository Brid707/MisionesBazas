using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using Application.Models;
using Application.Ports;
using Domain;
using TrickTakingMissions.Rules.Enums;
using TrickTakingMissions.Rules.Models;
using TrickTakingMissions.Rules.Rules;

namespace Infrastructure.Gameplay
{
    /// <summary>Uses unpredictable draws; neither a clock seed nor the future deck leaves the server.</summary>
    public sealed class SecureMissionDeckDealer : IMissionDeckDealer
    {
        private const int ThreePlayerMatchParticipantCount = 3;
        private const int InitialSeatIndex = 0;
        private const int FirstByteOffset = 0;
        private const string DeckDealEntropyFailureMessage =
            "Cryptographic random generation failed while dealing mission cards.";

        public MissionDeal CreateMissionDeal(int participantCount)
        {
            MissionDeal missionDeal;
            try
            {
                missionDeal = CreateMissionDealCore(participantCount);
            }
            catch (CryptographicException ex)
            {
                throw new MatchDeckDealException(DeckDealEntropyFailureMessage, ex);
            }

            return missionDeal;
        }

        public IReadOnlyList<MissionObjective> CreateMissionObjectives(MissionDefinition definition)
        {
            IReadOnlyList<MissionObjective> objectives;
            try
            {
                objectives = CreateMissionObjectivesCore(definition);
            }
            catch (CryptographicException ex)
            {
                throw new MatchDeckDealException(DeckDealEntropyFailureMessage, ex);
            }

            return objectives;
        }

        private static MissionDeal CreateMissionDealCore(int participantCount)
        {
            var shuffledCards = new List<Card>(DeckRuleSet.CreateStandardDeck());
            int firstSpecialCardReceivingSeat = InitialSeatIndex;
            using (RandomNumberGenerator randomGenerator = RandomNumberGenerator.Create())
            {
                if (participantCount == ThreePlayerMatchParticipantCount)
                {
                    firstSpecialCardReceivingSeat = GetUnbiasedIndex(randomGenerator, participantCount);
                }
                ShuffleCards(shuffledCards, randomGenerator);
            }
            return DeckDealRuleSet.DealCards(shuffledCards.AsReadOnly(), participantCount,
                firstSpecialCardReceivingSeat);
        }

        private static IReadOnlyList<MissionObjective> CreateMissionObjectivesCore(MissionDefinition definition)
        {
            var shuffledCards = new List<Card>(DeckRuleSet.CreateStandardDeck());
            using (RandomNumberGenerator randomGenerator = RandomNumberGenerator.Create())
            {
                ShuffleCards(shuffledCards, randomGenerator);
            }
            return MissionObjectiveDealRuleSet.CreateObjectives(definition,
                shuffledCards.FindAll(card => card.Suit != CardSuit.Special).ConvertAll(card => card.IdCard));
        }

        private static void ShuffleCards(List<Card> shuffledCards, RandomNumberGenerator randomGenerator)
        {
            for (int cardIndex = shuffledCards.Count - 1; cardIndex > InitialSeatIndex; cardIndex--)
            {
                int swapIndex = GetUnbiasedIndex(randomGenerator, cardIndex + 1);
                Card displacedCard = shuffledCards[cardIndex];
                shuffledCards[cardIndex] = shuffledCards[swapIndex];
                shuffledCards[swapIndex] = displacedCard;
            }
        }

        private static int GetUnbiasedIndex(RandomNumberGenerator randomGenerator, int exclusiveMaximum)
        {
            var randomBytes = new byte[sizeof(uint)];
            uint randomValue;
            uint acceptedLimit = uint.MaxValue - (uint.MaxValue % (uint)exclusiveMaximum);
            do
            {
                randomGenerator.GetBytes(randomBytes);
                randomValue = BitConverter.ToUInt32(randomBytes, FirstByteOffset);
            }
            while (randomValue >= acceptedLimit);
            return (int)(randomValue % exclusiveMaximum);
        }
    }
}
