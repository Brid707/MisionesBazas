using Application.Models;

namespace Application.Ports
{
    /// <summary>Loads editable moderation catalogs and maintains the last validated backup.</summary>
    public interface IChatModerationCatalogBackup
    {
        ChatModerationPreparation LoadEditableCatalog();

        ChatModerationPreparation LoadValidatedBackup();

        void SaveValidatedBackup(ChatModerationPreparation moderationPreparation);
    }
}
