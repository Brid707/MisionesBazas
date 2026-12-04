using System;

namespace Application.Ports
{
    /// <summary>Checks that an image is still referenced by an active account before serving its bytes.</summary>
    public interface IActiveProfileImageLookup
    {
        bool IsProfileImageAvailable(Guid profileImageId);
    }
}
