
namespace QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Responses
{
    public class CreateRestaurantRegistrationResponse
    {
        public Guid Id { get; set; }

        public string RestaurantName { get; set; } = null!;

        public string Status { get; set; } = null!;

        public DateTime CreatedAt { get; set; }
    }
}
