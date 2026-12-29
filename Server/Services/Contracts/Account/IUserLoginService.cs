using System.ServiceModel;
using Services.DataContracts;

namespace Services.Contracts
{
    /// <summary>
    /// Service contract defining user authentication and login operations.
    /// </summary>
    [ServiceContract(Name = "IUserLogin", CallbackContract = typeof(IUserLoginCallback))]
    public interface IUserLoginService
    {
        /// <summary>
        /// Initiates a user login attempt asynchronously with the provided credentials.
        /// </summary>
        /// <param name="email">The email address of the user attempting to log in.</param>
        /// <param name="password">The hashed password of the user.</param>
        [OperationContract(IsOneWay = true)]
        void Login(string email, string password);

        /// <summary>
        /// Issues a guest identity, or recovers the one that owns the session token attached to the request.
        /// </summary>
        /// <returns>The guest identifier and its session token; the account details are not assigned.</returns>
        /// <exception cref="FaultException{GuestSessionFault}">
        /// Thrown when no more guest identities can be issued.
        /// </exception>
        [OperationContract]
        [FaultContract(typeof(GuestSessionFault))]
        User StartGuestSession();
    }
}
