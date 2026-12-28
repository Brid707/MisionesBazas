using Application.Ports;

namespace Services.Services
{
    /// <summary>Groups the collaborators required by <see cref="ProfileImageService"/>.</summary>
    public sealed class ProfileImageServiceDependencyContext
    {
        public IProfileImageUseCase ProfileImageUseCase { get; set; }

        public IAccountAccessPolicy AccountAccessPolicy { get; set; }

        public IProfileImageSubscriptionHub SubscriptionHub { get; set; }
    }
}
