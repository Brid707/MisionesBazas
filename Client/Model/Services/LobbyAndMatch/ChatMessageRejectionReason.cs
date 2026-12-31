namespace Model.Services
{
    /// <summary>Classifies the reasons for not publishing a chat message.</summary>
    public enum ChatMessageRejectionReason
    {
        None,
        InvalidChatMessage,
        ChatAuthenticationRequired,
        ChatParticipantNotInLobby,
        ChatStorageUnavailable,
        ChatModerationUnavailable,
        ConflictingChatMessageIdentifier,
        ChatAccountBanned,
        ChatDeliveryUnknown
    }
}
