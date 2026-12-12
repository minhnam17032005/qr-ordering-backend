
using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Requests;
using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Responses;

namespace QROrdering.Application.RestaurantManagement.Restaurants.Interfaces
{
    public interface IRestaurantRegistrationService
    {
        Task<CreateRestaurantRegistrationResponse> CreateAsync(
            CreateRestaurantRegistrationRequest request);
    }
}
