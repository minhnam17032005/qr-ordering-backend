using QROrdering.Application.Common.Notifications;

namespace QROrdering.Application.Common.Interfaces
{
    public interface INotificationSender
    {
        Task SendToUserAsync(
            Guid userId,
            NotificationMessage notification,
            CancellationToken cancellationToken = default);
    }
}