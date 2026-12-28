using System.ServiceModel;
using Services.DataContracts;

namespace Services.Contracts
{
    /// <summary>
    /// Callback contract defining duplex response operations for user authentication.
    /// </summary>
    public interface IUserLoginCallback
    {
        /// <summary>
        /// Notifies the client of the outcome of a login attempt.
        /// </summary>
        /// <param name="isSuccessful">Indicates whether the authentication attempt succeeded.</param>
        /// <param name="message">A descriptive response message regarding the login result.</param>
        /// <param name="user">The authenticated user data transfer object if successful; otherwise, null.</param>
        [OperationContract(Name = "LoginResult")]
        void NotifyLoginResult([MessageParameter(Name = "success")] bool isSuccessful, string message, User user);
    }
}
