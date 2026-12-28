namespace Services.Services
{
    /// <summary>Registers profile image subscribers and publishes changes to them.</summary>
    public interface IProfileImageSubscriptionHub
    {
        void Publish(int profileOwnerUserId);

        void Subscribe(int[] profileOwnerUserIds);
    }
}
