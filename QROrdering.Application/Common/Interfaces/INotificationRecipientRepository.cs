namespace QROrdering.Application.Common.Interfaces
{
    public interface INotificationRecipientRepository
    {
        Task<Guid?> GetManagerUserIdAsync(
            Guid restaurantId,
            CancellationToken cancellationToken = default);
    }
}