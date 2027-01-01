using System;

namespace Application.Models
{
    /// <summary>Indicates that storage evaluated an experience grant and will never accept it.</summary>
    public sealed class MissionExperienceRejectedException : InvalidOperationException
    {
        public MissionExperienceRejectedException()
        {
        }

        public MissionExperienceRejectedException(string message) : base(message)
        {
        }

        public MissionExperienceRejectedException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
