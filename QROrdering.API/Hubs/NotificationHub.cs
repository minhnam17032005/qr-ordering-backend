using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace QROrdering.API.Hubs
{
    [Authorize]
    public class NotificationHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            var userType =
                Context.User?.FindFirst("user_type")?.Value;

            var userId =
                Context.User?.FindFirst("userId")?.Value;

            if (userType != "restaurant_user" ||
                !Guid.TryParse(userId, out _))
            {
                Context.Abort();
                return;
            }

            await base.OnConnectedAsync();
        }
    }
}