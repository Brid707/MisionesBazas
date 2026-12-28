using System.Data.Common;

namespace Persistence.Entities
{
    /// <summary>
    /// Extends the EF6 EDMX-generated <see cref="TrickTakingMissionsBDEntities"/> partial DbContext
    /// (Rule 6.1 justified partial extension) to expose isolated <see cref="DbConnection"/> injection
    /// without modifying the auto-generated <c>TrickTakingMissionsModel.Context.cs</c> T4 output.
    /// </summary>
    public partial class TrickTakingMissionsBDEntities
    {
        public TrickTakingMissionsBDEntities(DbConnection connection, bool isConnectionOwned)
            : base(connection, isConnectionOwned)
        {
        }
    }
}
