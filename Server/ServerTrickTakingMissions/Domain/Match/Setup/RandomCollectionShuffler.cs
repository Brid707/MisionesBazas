using System;
using System.Collections.Generic;

namespace Domain
{
    /// <summary>
    /// Applies in-place Fisher-Yates shuffling over mutable indexed collections.
    /// </summary>
    internal static class RandomCollectionShuffler
    {
        internal static void Shuffle<T>(IList<T> items, Random randomGenerator)
        {
            for (int currentIndex = items.Count - 1; currentIndex > 0; currentIndex--)
            {
                int swapIndex = randomGenerator.Next(currentIndex + 1);
                T displacedItem = items[currentIndex];
                items[currentIndex] = items[swapIndex];
                items[swapIndex] = displacedItem;
            }
        }
    }
}
