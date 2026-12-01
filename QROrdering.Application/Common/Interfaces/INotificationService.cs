using QROrdering.Application.Common.Notifications;

namespace QROrdering.Application.Common.Interfaces
{
    public interface INotificationService
    {
        Task NotifyRestaurantManagerAsync(
            NotificationMessage notification,
            CancellationToken cancellationToken = default);
    }
}