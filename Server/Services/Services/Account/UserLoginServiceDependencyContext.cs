using Application.Ports;
using Services.Security;

namespace Services.Services
{
    /// <summary>Groups the collaborators that every login service instance shares.</summary>
    public sealed class UserLoginServiceDependencyContext
    {
        public IUserLoginUseCase UserLoginUseCase { get; set; }

        public IGuestParticipantCredentialRegistry GuestCredentialRegistry { get; set; }
    }
}
