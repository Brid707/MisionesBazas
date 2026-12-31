using System;

namespace Model.Services
{
    /// <summary>Describes the account restriction applied after chat infractions.</summary>
    public sealed class ChatAccountBanNotice
    {
        public ChatAccountBanType ChatAccountBanType { get; set; }

        public DateTime? ChatAccountBanEndsAtUtc { get; set; }

        public DateTime EvaluatedAtUtc { get; set; }
    }
}
