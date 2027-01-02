using System.Linq;
using Application.Models;
using Application.Ports;
using Domain;

namespace Application.UseCases
{
    /// <summary>
    /// Equips unlocked card skins outside a match. While storage is unavailable, it returns the last skins read.
    /// </summary>
    public sealed class CardSkinUseCase : ICardSkinUseCase
    {
        private const int MinimumAccountUserId = 1;

        private readonly IPlayerProfileRepository _playerProfileRepository;
        private readonly IAccountOperationLock _accountOperations;
        private readonly IAccountParticipationGuard _participation;
        private readonly LastKnownAccountDataRegistry _lastKnownAccountData;

        public CardSkinUseCase(CardSkinDependencyContext dependencies)
        {
            _playerProfileRepository = dependencies.PlayerProfileRepository;
            _accountOperations = dependencies.AccountOperations;
            _participation = dependencies.Participation;
            _lastKnownAccountData = dependencies.LastKnownAccountData;
        }

        public CardSkinChangeStatus ChangeOwnCardSkin(int authenticatedAccountUserId, CardSkin cardSkin)
        {
            CardSkinChangeStatus status = CardSkinChangeStatus.UnknownCardSkin;
            if (CardSkinUnlockPolicy.IsKnown(cardSkin))
            {
                status = _accountOperations.ExecuteUnderAccountLock(authenticatedAccountUserId,
                    () => ChangeCardSkinUnderAccountLock(authenticatedAccountUserId, cardSkin));
            }

            return status;
        }

        public EquippedCardSkinData[] GetEquippedCardSkins(int[] participantUserIds)
        {
            int[] accountUserIds = participantUserIds.Where(userId => userId >= MinimumAccountUserId)
                .Distinct().ToArray();
            EquippedCardSkinData[] equippedCardSkins = accountUserIds.Length == 0
                ? new EquippedCardSkinData[0]
                : ReadEquippedCardSkins(accountUserIds);
            return participantUserIds.Distinct().Select(userId =>
                equippedCardSkins.FirstOrDefault(equipped => equipped.ProfileOwnerUserId == userId) ??
                CreateEquippedCardSkin(userId, CardSkin.Default)).ToArray();
        }

        private CardSkinChangeStatus ChangeCardSkinUnderAccountLock(int accountUserId, CardSkin cardSkin)
        {
            CardSkinChangeStatus status = CardSkinChangeStatus.MatchInProgress;
            if (!_participation.HasActiveMatch(accountUserId))
            {
                status = ValidateAccountLevel(accountUserId, cardSkin);
                if (status == CardSkinChangeStatus.Changed)
                {
                    SaveEquippedCardSkin(accountUserId, cardSkin);
                }
            }

            return status;
        }

        private CardSkinChangeStatus ValidateAccountLevel(int accountUserId, CardSkin cardSkin)
        {
            CardSkinChangeStatus status = CardSkinChangeStatus.Changed;
            OwnPlayerProfile profile = _playerProfileRepository.GetOwnProfile(accountUserId);
            if (profile == null)
            {
                status = CardSkinChangeStatus.AccountNotFound;
            }
            else if (!CardSkinUnlockPolicy.IsUnlocked(cardSkin, profile.Level.GetValueOrDefault()))
            {
                status = CardSkinChangeStatus.LevelRequired;
            }

            return status;
        }

        private void SaveEquippedCardSkin(int accountUserId, CardSkin cardSkin)
        {
            try
            {
                _playerProfileRepository.UpdateEquippedCardSkin(accountUserId, cardSkin);
            }
            finally
            {
                _lastKnownAccountData.OwnProfiles.Remove(accountUserId);
                _lastKnownAccountData.EquippedCardSkins.Remove(accountUserId);
            }

            _lastKnownAccountData.EquippedCardSkins.Save(accountUserId,
                CreateEquippedCardSkin(accountUserId, cardSkin),
                _lastKnownAccountData.EquippedCardSkins.ReadRevision());
        }

        private EquippedCardSkinData[] ReadEquippedCardSkins(int[] accountUserIds)
        {
            EquippedCardSkinData[] equippedCardSkins;
            long observedRevision = _lastKnownAccountData.EquippedCardSkins.ReadRevision();
            try
            {
                equippedCardSkins = _playerProfileRepository.GetEquippedCardSkins(accountUserIds);
                foreach (EquippedCardSkinData equipped in equippedCardSkins)
                {
                    _lastKnownAccountData.EquippedCardSkins.Save(equipped.ProfileOwnerUserId, equipped,
                        observedRevision);
                }
            }
            catch (PlayerProfileUnavailableException)
            {
                equippedCardSkins = accountUserIds.Select(_lastKnownAccountData.EquippedCardSkins.Find)
                    .Where(equipped => equipped != null).ToArray();
            }

            return equippedCardSkins;
        }

        private static EquippedCardSkinData CreateEquippedCardSkin(int userId, CardSkin cardSkin)
        {
            return new EquippedCardSkinData { ProfileOwnerUserId = userId, CardSkin = cardSkin };
        }
    }
}
