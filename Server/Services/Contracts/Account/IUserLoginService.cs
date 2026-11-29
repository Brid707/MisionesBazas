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
    }
}
