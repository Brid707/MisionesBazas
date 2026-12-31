using System;

namespace Model.Services
{
    /// <summary>Confirms that the server published a radio communication.</summary>
    public sealed class RadioCommunicationConfirmation
    {
        public Guid RadioCommunicationSubmissionId { get; set; }
    }
}
