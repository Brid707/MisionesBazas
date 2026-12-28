namespace Model.Session
{
    /// <summary>Resolves identity details shared by every consumer of the active user session.</summary>
    public static class UserSessionExtension
    {
        private const int UnauthenticatedUserId = 0;

        /// <summary>Gets the signed-in user identifier without creating a guest identity.</summary>
        /// <param name="userSession">The active client user session.</param>
        /// <returns>The identifier of the signed-in user, or zero when nobody is authenticated.</returns>
        public static int GetAuthenticatedUserId(this IUserSession userSession)
        {
            int userId = UnauthenticatedUserId;

            if (userSession.IsAuthenticated && userSession.CurrentUser != null)
            {
                userId = userSession.CurrentUser.IdUser;
            }

            return userId;
        }
    }
}
