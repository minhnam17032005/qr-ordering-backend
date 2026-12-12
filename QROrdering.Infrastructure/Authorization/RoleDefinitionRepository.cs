using Microsoft.EntityFrameworkCore;
using QROrdering.Application.Authorization.Interfaces;
using QROrdering.Domain.Entities.Authorization.Default;
using QROrdering.Infrastructure.Persistence;

namespace QROrdering.Infrastructure.Authorization
{
    public class RoleDefinitionRepository
        : IRoleDefinitionRepository
    {
        private readonly QROrderingDbContext _context;

        public RoleDefinitionRepository(
            QROrderingDbContext context)
        {
            _context = context;
        }

        public async Task<List<RoleDefinition>> GetActiveWithPermissionsAsync()
        {
            return await _context.RoleDefinitions
                .AsNoTracking()
                .Where(x => x.IsActive)
                .Include(x => x.RoleDefinitionPermissions)
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Id)
                .ToListAsync();
        }
    }
}