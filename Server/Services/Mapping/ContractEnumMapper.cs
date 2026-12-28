using System;
using System.Collections.Generic;

namespace Services.Mapping
{
    /// <summary>Resolves explicit enum conversions shared by the WCF contract mappers.</summary>
    internal static class ContractEnumMapper
    {
        /// <summary>Returns the mapped value and rejects source values without an explicit conversion.</summary>
        internal static TTarget MapEnum<TSource, TTarget>(TSource sourceValue,
            IReadOnlyDictionary<TSource, TTarget> mappings) where TSource : struct, Enum where TTarget : struct, Enum
        {
            if (!mappings.TryGetValue(sourceValue, out TTarget mappedValue))
            {
                throw new ArgumentOutOfRangeException(nameof(sourceValue));
            }

            return mappedValue;
        }
    }
}
