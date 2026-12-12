namespace QROrdering.Domain.Entities.Authorization.Default
{
    public class RoleDefinitionPermission
    {
        public Guid RoleDefinitionId { get; set; }

        public Guid PermissionId { get; set; }

        // Navigation Properties
        public RoleDefinition RoleDefinition { get; set; } = null!;

        public Permission Permission { get; set; } = null!;
    }
}