namespace QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Responses
{
    public class NotificationManagerCandidateResponse
    {
        public Guid UserId { get; set; }

        public string FullName { get; set; } = null!;

        public string Username { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string? PhoneNumber { get; set; }

        public string? AvatarUrl { get; set; }

        public bool IsAssigned { get; set; }
    }
}