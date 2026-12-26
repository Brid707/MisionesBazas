using System;

namespace Application.Models
{
    /// <summary>Contains TransactionalEmailMessage data without transport or persistence dependencies.</summary>
    public sealed class TransactionalEmailMessage
    {
        public bool ShouldSuppressDelivery { get; set; }

        public string RecipientAddress { get; set; }

        public string EmailCultureName { get; set; }

        public byte Purpose { get; set; }

        public string VerificationCode { get; set; }
    }
}
