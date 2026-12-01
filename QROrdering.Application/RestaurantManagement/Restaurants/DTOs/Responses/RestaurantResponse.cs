namespace QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Responses
{
    public class RestaurantResponse
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = null!;

        public string Address { get; set; } = null!;

        public string PhoneNumber { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string? Description { get; set; }

        public string? LogoUrl { get; set; }

        public bool IsActive { get; set; }

        public NotificationManagerCandidateResponse? NotificationManager { get; set; }
    }
}