using System.Data.Common;

namespace Persistence.Entities
{
    /// <summary>Allows isolated context connections without editing the generated EDMX context.</summary>
    public partial class TrickTakingMissionsBDEntities
    {
        public TrickTakingMissionsBDEntities(DbConnection connection, bool isConnectionOwned)
            : base(connection, isConnectionOwned)
        {
        }
    }
}
