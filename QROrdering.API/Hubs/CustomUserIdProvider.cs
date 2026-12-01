using Microsoft.AspNetCore.SignalR;

namespace QROrdering.API.Hubs
{
    public class CustomUserIdProvider : IUserIdProvider
    {
        public string? GetUserId(HubConnectionContext connection)
        {
            return connection.User?
                .FindFirst("userId")?.Value;
        }
    }
} 