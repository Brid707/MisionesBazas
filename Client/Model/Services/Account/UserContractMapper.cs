using UserContract = Model.GameServices.User;

namespace Model.Services
{
    /// <summary>Translates the identity contract issued by the login service to its client model.</summary>
    internal static class UserContractMapper
    {
        public static User MapUser(UserContract user)
        {
            User mappedUser = null;
            if (user != null)
            {
                mappedUser = new User
                {
                    IdUser = user.IdUser,
                    Username = user.Username,
                    Email = user.Email,
                    AccountSessionToken = user.AccountSessionToken,
                    ChatAccountBanNotice = LobbyChatContractMapper.MapAccountBanNotice(user.ChatAccountBanNotice)
                };
            }
            return mappedUser;
        }
    }
}
