using Microsoft.AspNetCore.SignalR;
using QROrdering.Application.Common.Interfaces;
using QROrdering.Application.Common.Notifications;

namespace QROrdering.API.Hubs
{
    public class SignalRNotificationSender : INotificationSender
    {
        private readonly IHubContext<NotificationHub> _hubContext;

        public SignalRNotificationSender(
            IHubContext<NotificationHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public Task SendToUserAsync(
            Guid userId,
            NotificationMessage notification,
            CancellationToken cancellationToken = default)
        {
            return _hubContext.Clients
                .User(userId.ToString())
                .SendAsync(
                    "ReceiveNotification",
                    notification,
                    cancellationToken);
        }
    }
}