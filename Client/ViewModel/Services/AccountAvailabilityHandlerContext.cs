using System;
using System.Threading.Tasks;

namespace ViewModel.Services
{
    /// <summary>Groups the view reactions to deleted accounts and to periodic refreshes.</summary>
    public sealed class AccountAvailabilityHandlerContext
    {
        public Action<int> InvalidateAccount { get; set; }

        public Func<Task> RefreshAsync { get; set; }
    }
}
