using Application.Ports;

namespace Application.Models
{
    /// <summary>
    /// Groups the image processing, storage, persistence, lookup, and identifier ports for profile image workflows.
    /// </summary>
    public sealed class ProfileImageDependencyContext
    {
        public IProfileImageProcessor ProfileImageProcessor { get; init; }

        public IProfileImageStorage ProfileImageStorage { get; init; }

        public IPlayerProfileRepository PlayerProfileRepository { get; init; }

        public IActiveProfileImageLookup ActiveProfileImageLookup { get; init; }

        public IIdentifierGenerator IdentifierGenerator { get; init; }
    }
}
