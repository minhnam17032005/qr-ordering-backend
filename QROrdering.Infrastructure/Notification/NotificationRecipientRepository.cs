using Microsoft.EntityFrameworkCore;
using QROrdering.Application.Common.Interfaces;
using QROrdering.Domain.Entities.RestaurantManagement;
using QROrdering.Infrastructure.Persistence;

namespace QROrdering.Infrastructure.Notification
{
    public class NotificationRecipientRepository
        : INotificationRecipientRepository
    {
        private readonly QROrderingDbContext _context;

        public NotificationRecipientRepository(
            QROrderingDbContext context)
        {
            _context = context;
        }

        public async Task<Guid?> GetManagerUserIdAsync(
            Guid restaurantId,
            CancellationToken cancellationToken = default)
        {
            return await _context.Set<Restaurant>()
                .AsNoTracking()
                .Where(r =>
                    r.Id == restaurantId &&
                    r.NotificationManagerUserId.HasValue &&
                    r.RestaurantMembers.Any(m =>
                        m.UserId == r.NotificationManagerUserId.Value &&
                        m.IsActive &&
                        m.User.IsActive))
                .Select(r => r.NotificationManagerUserId)
                .SingleOrDefaultAsync(cancellationToken);
        }
    }
}