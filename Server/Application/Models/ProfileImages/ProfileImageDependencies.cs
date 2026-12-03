using Application.Ports;

namespace Application.Models
{
    public sealed class ProfileImageDependencies
    {
        public IProfileImageProcessor ProfileImageProcessor { get; set; }

        public IProfileImageStorage ProfileImageStorage { get; set; }

        public IPlayerProfileRepository PlayerProfileRepository { get; set; }

        public IIdentifierGenerator IdentifierGenerator { get; set; }
    }
}
