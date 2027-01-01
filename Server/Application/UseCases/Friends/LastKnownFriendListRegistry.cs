using System.Collections.Generic;
using System.Linq;
using Application.Models.Friendship;

namespace Application.UseCases
{
    /// <summary>
    /// Keeps the latest friends list read for each account so that it remains available during a storage outage.
    /// </summary>
    /// <remarks>Each account holds a single list, which is replaced by every successful read.</remarks>
    internal sealed class LastKnownFriendListRegistry
    {
        private readonly object _gate = new object();
        private readonly Dictionary<int, FriendSummaryData[]> _friendsByUserId =
            new Dictionary<int, FriendSummaryData[]>();
        private long _removalVersion;

        internal long ReadRemovalVersion()
        {
            lock (_gate)
            {
                return _removalVersion;
            }
        }

        /// <summary>Stores a list unless a friendship was removed after the given version was observed.</summary>
        /// <param name="userId">The account that owns the list.</param>
        /// <param name="friends">The friends read from storage.</param>
        /// <param name="observedRemovalVersion">The removal version read before querying storage.</param>
        internal void Save(int userId, IEnumerable<FriendSummaryData> friends, long observedRemovalVersion)
        {
            lock (_gate)
            {
                // A read that overlaps a removal may still contain the removed friend.
                if (observedRemovalVersion == _removalVersion)
                {
                    _friendsByUserId[userId] = friends.ToArray();
                }
            }
        }

        internal List<FriendSummaryData> Find(int userId)
        {
            lock (_gate)
            {
                return _friendsByUserId.TryGetValue(userId, out FriendSummaryData[] friends)
                    ? new List<FriendSummaryData>(friends)
                    : new List<FriendSummaryData>();
            }
        }

        internal void RemoveFriendship(int firstUserId, int secondUserId)
        {
            lock (_gate)
            {
                _removalVersion++;
                RemoveFriend(firstUserId, secondUserId);
                RemoveFriend(secondUserId, firstUserId);
            }
        }

        private void RemoveFriend(int userId, int friendUserId)
        {
            if (_friendsByUserId.TryGetValue(userId, out FriendSummaryData[] friends))
            {
                _friendsByUserId[userId] = friends.Where(friend => friend.IdUser != friendUserId).ToArray();
            }
        }
    }
}
