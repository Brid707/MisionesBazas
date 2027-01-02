using Application.Ports;

namespace Services.Services
{
    /// <summary>Groups the collaborators required by <see cref="PlayerProfileService"/>.</summary>
    public sealed class PlayerProfileServiceDependencyContext
    {
        public IPlayerProfileUseCase PlayerProfileUseCase { get; set; }

        public ICardSkinUseCase CardSkinUseCase { get; set; }

        public IAccountAccessPolicy AccountAccessPolicy { get; set; }

        public IGuestLobbyProfileAccess GuestLobbyProfileAccess { get; set; }
    }
}
