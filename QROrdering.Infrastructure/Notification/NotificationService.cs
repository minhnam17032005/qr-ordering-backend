using Microsoft.Extensions.Logging;
using QROrdering.Application.Common.Interfaces;
using QROrdering.Application.Common.Notifications;

namespace QROrdering.Infrastructure.Notification
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRecipientRepository
            _recipientRepository;

        private readonly INotificationSender _notificationSender;

        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            INotificationRecipientRepository recipientRepository,
            INotificationSender notificationSender,
            ILogger<NotificationService> logger)
        {
            _recipientRepository = recipientRepository;
            _notificationSender = notificationSender;
            _logger = logger;
        }

        public async Task NotifyRestaurantManagerAsync(
            NotificationMessage notification,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var managerUserId =
                    await _recipientRepository.GetManagerUserIdAsync(
                        notification.RestaurantId,
                        cancellationToken);

                if (!managerUserId.HasValue)
                {
                    _logger.LogWarning(
                        "No notification manager found for Restaurant {RestaurantId}",
                        notification.RestaurantId);

                    return;
                }

                notification.CreatedAt = DateTime.UtcNow;

                await _notificationSender.SendToUserAsync(
                    managerUserId.Value,
                    notification,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                // Notification không được làm thất bại
                // nghiệp vụ Order hoặc Payment đã commit.

                _logger.LogError(
                    ex,
                    "Failed to send notification for Restaurant {RestaurantId}",
                    notification.RestaurantId);
            }
        }
    }
}