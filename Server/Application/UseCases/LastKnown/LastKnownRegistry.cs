using System;
using System.Collections.Generic;
using System.Linq;

namespace Application.UseCases
{
    /// <summary>
    /// Keeps the latest values read from storage so that they remain available during a storage outage.
    /// </summary>
    /// <typeparam name="TValue">The only kind of value that the registry accepts.</typeparam>
    /// <remarks>
    /// Every registry must belong to <see cref="LastKnownAccountDataRegistry"/>, which erases the deleted accounts.
    /// Each registry holds 256 entries, twice the 128 concurrent sessions that the profile image host accepts.
    /// When it is full, the entry saved longest ago is discarded and is read from storage the next time.
    /// </remarks>
    internal sealed class LastKnownRegistry<TValue> where TValue : class
    {
        private const int MaximumEntries = 256;

        private readonly object _gate = new object();
        private readonly Dictionary<int, TValue> _valuesByKey = new Dictionary<int, TValue>();
        private readonly List<int> _keysBySaveOrder = new List<int>();
        private long _revision;

        internal long ReadRevision()
        {
            lock (_gate)
            {
                return _revision;
            }
        }

        /// <summary>Stores a value unless stored data changed after the given revision was observed.</summary>
        /// <param name="key">The account, or the list size of a leaderboard, that identifies the value.</param>
        /// <param name="value">The value read from storage, or null when storage no longer has it.</param>
        /// <param name="observedRevision">The revision read before querying storage.</param>
        internal void Save(int key, TValue value, long observedRevision)
        {
            lock (_gate)
            {
                // A read that overlaps a write may still contain the previous data.
                if (observedRevision == _revision)
                {
                    RemoveEntry(key);
                    if (value != null)
                    {
                        AddEntry(key, value);
                    }
                }
            }
        }

        internal TValue Find(int key)
        {
            lock (_gate)
            {
                _valuesByKey.TryGetValue(key, out TValue value);
                return value;
            }
        }

        internal TValue FindFirst(Func<TValue, bool> isMatch)
        {
            lock (_gate)
            {
                return _valuesByKey.Values.FirstOrDefault(isMatch);
            }
        }

        internal void Remove(int key)
        {
            lock (_gate)
            {
                _revision++;
                RemoveEntry(key);
            }
        }

        internal void ReviseAll(Func<int, TValue, TValue> reviseValue)
        {
            lock (_gate)
            {
                _revision++;
                foreach (int key in _keysBySaveOrder)
                {
                    _valuesByKey[key] = reviseValue(key, _valuesByKey[key]);
                }
            }
        }

        private void AddEntry(int key, TValue value)
        {
            if (_keysBySaveOrder.Count == MaximumEntries)
            {
                RemoveEntry(_keysBySaveOrder[0]);
            }

            _valuesByKey.Add(key, value);
            _keysBySaveOrder.Add(key);
        }

        private void RemoveEntry(int key)
        {
            _valuesByKey.Remove(key);
            _keysBySaveOrder.Remove(key);
        }
    }
}
