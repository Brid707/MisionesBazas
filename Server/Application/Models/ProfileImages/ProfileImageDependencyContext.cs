using Application.Ports;
using Application.UseCases;

namespace Application.Models
{
    /// <summary>
    /// Groups the image ports and the last data read that profile image workflows use.
    /// </summary>
    public sealed class ProfileImageDependencyContext
    {
        public IProfileImageProcessor ProfileImageProcessor { get; init; }

        public IProfileImageStorage ProfileImageStorage { get; init; }

        public IPlayerProfileRepository PlayerProfileRepository { get; init; }

        public IActiveProfileImageLookup ActiveProfileImageLookup { get; init; }

        public IIdentifierGenerator IdentifierGenerator { get; init; }

        public LastKnownAccountDataRegistry LastKnownAccountData { get; init; }
    }
}
