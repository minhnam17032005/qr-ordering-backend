
using QROrdering.Domain.Entities.Authorization.Default;

namespace QROrdering.Application.Authorization.Interfaces
{
    public interface IRoleDefinitionRepository
    {
        Task<List<RoleDefinition>> GetActiveWithPermissionsAsync();
    }
}
