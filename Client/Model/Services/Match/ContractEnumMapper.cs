using System;
using System.Collections.Generic;

namespace Model.Services
{
    /// <summary>Translates the enumerations of the service contracts and the client models by member name.</summary>
    /// <remarks>
    /// Every mapper defines the value for unknown members, so a newer server does not interrupt a match in progress.
    /// </remarks>
    internal static class ContractEnumMapper
    {
        /// <summary>Finds the member of the target enumeration that has the same name as the given value.</summary>
        /// <param name="sourceValue">The value to translate.</param>
        /// <param name="fallbackValue">The value to use when the target enumeration has no such member.</param>
        /// <returns>The member with the same name, or the fallback value.</returns>
        public static TTarget Map<TSource, TTarget>(TSource sourceValue, TTarget fallbackValue)
            where TSource : struct, Enum
            where TTarget : struct, Enum
        {
            return MemberTable<TSource, TTarget>.TargetsBySource.TryGetValue(sourceValue, out TTarget targetValue)
                ? targetValue
                : fallbackValue;
        }

        private static class MemberTable<TSource, TTarget>
            where TSource : struct, Enum
            where TTarget : struct, Enum
        {
            internal static readonly IReadOnlyDictionary<TSource, TTarget> TargetsBySource = CreateTargets();

            private static IReadOnlyDictionary<TSource, TTarget> CreateTargets()
            {
                var targets = new Dictionary<TSource, TTarget>();
                foreach (TSource sourceValue in Enum.GetValues(typeof(TSource)))
                {
                    if (Enum.TryParse(sourceValue.ToString(), out TTarget targetValue))
                    {
                        targets.Add(sourceValue, targetValue);
                    }
                }
                return targets;
            }
        }
    }
}
