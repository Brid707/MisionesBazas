using System.Threading.Tasks;
using Model.GameServices;

namespace Model.Services
{
    /// <summary>Requests guest identities from the server without WPF dependencies.</summary>
    public interface IGuestSessionClient
    {
        /// <summary>
        /// Requests the guest identity that the player will use until the session ends.
        /// </summary>
        /// <returns>
        /// The identifier and session token of the guest, or null when the server did not answer or rejected the
        /// request.
        /// </returns>
        Task<User> StartGuestSessionAsync();
    }
}
