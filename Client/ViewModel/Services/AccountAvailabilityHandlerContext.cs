using System;
using System.Threading.Tasks;
using Model.Session;

namespace ViewModel.Services
{
    /// <summary>Groups the view reactions to deleted accounts and to periodic refreshes.</summary>
    public sealed class AccountAvailabilityHandlerContext
    {
        public IUserSession UserSession { get; set; }

        public Action InvalidateSession { get; set; }

        public Action<int> InvalidateAccount { get; set; }

        public Func<Task> RefreshAsync { get; set; }
    }
}
