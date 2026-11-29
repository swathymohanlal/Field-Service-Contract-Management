using FieldService.Web.Data;
using FieldService.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace FieldService.Web.Security;

public record Principal(string Id);

// Replaceable identity abstraction: swap this for OIDC (e.g. Microsoft Entra ID) later.
// It only answers "who is calling". Tenant and roles are NEVER read from the client.
public interface IIdentityProvider
{
    Principal? Authenticate(HttpContext ctx);
}

public class DevIdentityProvider : IIdentityProvider
{
    public Principal? Authenticate(HttpContext ctx)
    {
        var id = ctx.Request.Headers["X-Dev-User"].ToString().Trim();
        return id.Length == 0 ? null : new Principal(id);
    }
}

public enum Permission { Read, Write, ReadAudit }

public class ScopeService(AppDbContext db)
{
    static readonly Dictionary<Permission, RoleName[]> Allowed = new()
    {
        [Permission.Read] = new[] { RoleName.TenantAdmin, RoleName.ServiceCoordinator, RoleName.Auditor, RoleName.CustomerUser, RoleName.Technician },
        [Permission.Write] = new[] { RoleName.TenantAdmin, RoleName.ServiceCoordinator },
        [Permission.ReadAudit] = new[] { RoleName.TenantAdmin, RoleName.Auditor },
    };

    public static bool Allows(Permission perm, RoleName role) => Allowed[perm].Contains(role);

    public async Task<List<RoleGrant>> ActiveGrants(Principal p) =>
        await db.RoleGrants.Where(g => g.PrincipalId == p.Id && g.RevokedAt == null).ToListAsync();

    // True when an ACTIVE grant of an allowed role covers this tenant/customer/site.
    public static bool Covers(IEnumerable<RoleGrant> grants, Permission perm, Guid tenantId, Guid? customerId, Guid? siteId) =>
        grants.Any(g => g.TenantId == tenantId && Allows(perm, g.Role) && (g.ScopeType switch
        {
            ScopeType.Tenant => true,
            ScopeType.Customer => customerId != null && g.CustomerAccountId == customerId,
            ScopeType.Site => customerId != null && siteId != null && g.CustomerAccountId == customerId && g.SiteId == siteId,
            _ => false
        }));
}

public class AuditWriter(AppDbContext db)
{
    // Added to the same SaveChanges as the business change, so both commit or neither does.
    public void Add(Guid tenantId, string actor, string action, string entityType, string entityId,
                    int? version, Guid? customerId, Guid? siteId, string reason, string correlationId) =>
        db.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(), TenantId = tenantId, OccurredAt = DateTimeOffset.UtcNow, Actor = actor,
            Action = action, EntityType = entityType, EntityId = entityId, EntityVersion = version,
            CustomerAccountId = customerId, SiteId = siteId, Reason = reason, CorrelationId = correlationId
        });
}
