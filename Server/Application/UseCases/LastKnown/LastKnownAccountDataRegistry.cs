using System.Linq;
using Application.Models;
using Application.Models.Friendship;

namespace Application.UseCases
{
    /// <summary>
    /// Groups the latest account data read from storage so that a deleted account is forgotten in one place.
    /// </summary>
    public sealed class LastKnownAccountDataRegistry
    {
        internal LastKnownRegistry<OwnPlayerProfile> OwnProfiles { get; } = new LastKnownRegistry<OwnPlayerProfile>();

        internal LastKnownRegistry<PlayerLevelRankingEntry[]> Leaderboards { get; } =
            new LastKnownRegistry<PlayerLevelRankingEntry[]>();

        internal LastKnownRegistry<PlayerProfileImageData> ProfileImages { get; } =
            new LastKnownRegistry<PlayerProfileImageData>();

        internal LastKnownRegistry<EquippedCardSkinData> EquippedCardSkins { get; } =
            new LastKnownRegistry<EquippedCardSkinData>();

        internal LastKnownRegistry<FriendSummaryData[]> FriendLists { get; } =
            new LastKnownRegistry<FriendSummaryData[]>();

        internal LastKnownRegistry<FriendRequestData[]> PendingRequests { get; } =
            new LastKnownRegistry<FriendRequestData[]>();

        internal LastKnownRegistry<FriendRequestData[]> SentRequests { get; } =
            new LastKnownRegistry<FriendRequestData[]>();

        internal void RemoveFriendship(int firstUserId, int secondUserId)
        {
            RemoveFriend(firstUserId, secondUserId);
            RemoveFriend(secondUserId, firstUserId);
        }

        internal void RemoveFriendRequests(int firstUserId, int secondUserId)
        {
            PendingRequests.Remove(firstUserId);
            PendingRequests.Remove(secondUserId);
            SentRequests.Remove(firstUserId);
            SentRequests.Remove(secondUserId);
        }

        internal void RemoveAccount(int accountUserId)
        {
            OwnProfiles.Remove(accountUserId);
            ProfileImages.Remove(accountUserId);
            EquippedCardSkins.Remove(accountUserId);
            FriendLists.Remove(accountUserId);
            PendingRequests.Remove(accountUserId);
            SentRequests.Remove(accountUserId);

            Leaderboards.ReviseAll((_, entries) => entries.Where(entry => entry.IdUser != accountUserId).ToArray());
            FriendLists.ReviseAll((_, friends) => ExcludeFriend(friends, accountUserId));
            PendingRequests.ReviseAll((_, requests) => ExcludeParticipant(requests, accountUserId));
            SentRequests.ReviseAll((_, requests) => ExcludeParticipant(requests, accountUserId));
        }

        private void RemoveFriend(int ownerUserId, int friendUserId)
        {
            FriendLists.ReviseAll((id, friends) => id == ownerUserId ? ExcludeFriend(friends, friendUserId) : friends);
        }

        private static FriendSummaryData[] ExcludeFriend(FriendSummaryData[] friends, int friendUserId)
        {
            return friends.Where(friend => friend.IdUser != friendUserId).ToArray();
        }

        private static FriendRequestData[] ExcludeParticipant(FriendRequestData[] requests, int accountUserId)
        {
            return requests.Where(request => !IsParticipant(request, accountUserId)).ToArray();
        }

        private static bool IsParticipant(FriendRequestData request, int accountUserId)
        {
            return request.SenderIdUser == accountUserId || request.ReceiverIdUser == accountUserId;
        }
    }
}
