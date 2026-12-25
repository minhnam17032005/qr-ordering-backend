using Microsoft.EntityFrameworkCore;
using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Responses;
using QROrdering.Application.RestaurantManagement.Restaurants.Interfaces;
using QROrdering.Domain.Entities.RestaurantManagement;
using QROrdering.Infrastructure.Persistence;

namespace QROrdering.Infrastructure.RestaurantManagement.Restaurants
{
    public class RestaurantRepository : IRestaurantRepository
    {
        private readonly QROrderingDbContext _context;

        public RestaurantRepository(QROrderingDbContext context)
        {
            _context = context;
        }

        // ============================================================
        // GET RESTAURANT BY ID
        // ============================================================

        public async Task<RestaurantResponse?> GetByIdAsync(
    Guid restaurantId)
        {
            return await _context.Restaurants
                .AsNoTracking()
                .Where(x => x.Id == restaurantId)
                .Select(x => new RestaurantResponse
                {
                    Id = x.Id,
                    Name = x.Name,
                    Address = x.Address,
                    PhoneNumber = x.PhoneNumber,
                    Email = x.Email,
                    Description = x.Description,
                    LogoUrl = x.LogoUrl,
                    IsActive = x.IsActive,

                    NotificationManager = x.NotificationManager == null
                        ? null
                        : new NotificationManagerResponse
                        {
                            UserId = x.NotificationManager.Id,
                            FullName = x.NotificationManager.FullName,
                            Email = x.NotificationManager.Email
                        }
                })
                .FirstOrDefaultAsync();
        }

        // ============================================================
        // GET TRACKED RESTAURANT ENTITY
        // ============================================================

        public async Task<Restaurant?> GetEntityByIdAsync(
            Guid restaurantId)
        {
            return await _context.Restaurants
                .FirstOrDefaultAsync(x => x.Id == restaurantId);
        }

        // ============================================================
        // GET NOTIFICATION MANAGER CANDIDATES
        // ============================================================

        public async Task<List<NotificationManagerCandidateResponse>>
            GetNotificationManagerCandidatesAsync(Guid restaurantId)
        {
            var assignedUserId = await _context.Restaurants
                .AsNoTracking()
                .Where(x => x.Id == restaurantId)
                .Select(x => x.NotificationManagerUserId)
                .FirstOrDefaultAsync();

            return await _context.RestaurantMembers
                .AsNoTracking()
                .Where(x =>
                    x.RestaurantId == restaurantId &&
                    x.IsActive &&
                    x.User.IsActive)
                .OrderBy(x => x.User.FullName)
                .ThenBy(x => x.User.Id)
                .Select(x => new NotificationManagerCandidateResponse
                {
                    UserId = x.UserId,
                    FullName = x.User.FullName,
                    Username = x.User.Username,
                    Email = x.User.Email,
                    PhoneNumber = x.User.PhoneNumber,
                    AvatarUrl = x.User.AvatarUrl,
                    IsAssigned = assignedUserId.HasValue &&
                                 assignedUserId.Value == x.UserId
                })
                .ToListAsync();
        }

        // ============================================================
        // CHECK NOTIFICATION MANAGER ELIGIBILITY
        // ============================================================

        public async Task<bool> IsEligibleNotificationManagerAsync(
            Guid restaurantId,
            Guid userId)
        {
            return await _context.RestaurantMembers
                .AsNoTracking()
                .AnyAsync(x =>
                    x.RestaurantId == restaurantId &&
                    x.UserId == userId &&
                    x.IsActive &&
                    x.User.IsActive);
        }

        public async Task<bool> IsActiveMemberAsync(
            Guid userId,
            Guid restaurantId)
        {
            return await _context.RestaurantMembers
                .AsNoTracking()
                .AnyAsync(rm =>
                    rm.UserId == userId &&
                    rm.RestaurantId == restaurantId &&
                    rm.IsActive &&
                    rm.User.IsActive);
        }
    }
}