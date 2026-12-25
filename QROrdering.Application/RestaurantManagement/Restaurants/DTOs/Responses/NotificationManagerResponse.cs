namespace QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Responses
{
    public class NotificationManagerResponse
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}
