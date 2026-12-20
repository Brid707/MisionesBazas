using System.Collections.Generic;
using System.Linq;
using TrickTakingMissions.Rules.Models;

namespace TrickTakingMissions.Rules.Rules
{
    /// <summary>
    /// Resolves the lead card play for the current trick based on play order.
    /// </summary>
    public static class LeadCardResolver
    {
        public static TrickCardPlay GetLeadPlay(IReadOnlyList<TrickCardPlay> trickPlays)
        {
            TrickCardPlay leadPlay = null;

            if (trickPlays != null)
            {
                foreach (TrickCardPlay trickPlay in trickPlays)
                {
                    if (leadPlay is null || trickPlay.PlayOrder < leadPlay.PlayOrder)
                    {
                        leadPlay = trickPlay;
                    }
                }
            }

            return leadPlay;
        }
    }
}
