using FieldService.Web.Data;
using FieldService.Web.Domain;
using FieldService.Web.Security;
using Microsoft.EntityFrameworkCore;

namespace FieldService.Web.Endpoints;

public record CreateAsset(Guid CustomerAccountId, Guid SiteId, string ExternalTag, string EquipmentType, string? Serial, string? Reason);
public record MoveAsset(Guid SiteId, string? Reason, int ExpectedVersion);
public record RetireAsset(string? Reason, int ExpectedVersion);
public record RevokeGrant(string? Reason);

public static class P01Endpoints
{
    static IResult Forbidden() => Results.StatusCode(StatusCodes.Status403Forbidden);
    static string Corr(HttpContext c) => c.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
    static object Dto(ServiceAsset a) => new { a.Id, a.TenantId, a.CustomerAccountId, a.ExternalTag, a.EquipmentType, a.Serial, siteId = a.CurrentSiteId, status = a.Status.ToString(), a.Version };

    static Guid G(long n) => new($"00000000-0000-0000-0000-{n:D12}");
    static CustomerAccount C(long id, long t, string n) => new() { Id = G(id), TenantId = G(t), Name = n, CreatedAt = DateTimeOffset.UtcNow };
    static Site S(long id, long t, long c, string n) => new() { Id = G(id), TenantId = G(t), CustomerAccountId = G(c), Name = n, TimeZone = "Asia/Kolkata", CreatedAt = DateTimeOffset.UtcNow };
    static RoleGrant Gr(long id, long t, string who, RoleName r, ScopeType s, long? cust = null, long? site = null, long? tech = null, bool revoked = false) => new()
    {
        Id = G(id), TenantId = G(t), PrincipalId = who, Role = r, ScopeType = s,
        CustomerAccountId = cust is null ? null : G(cust.Value),
        SiteId = site is null ? null : G(site.Value),
        TechnicianId = tech is null ? null : G(tech.Value),
        GrantedAt = DateTimeOffset.UtcNow, GrantedBy = "seed",
        RevokedAt = revoked ? DateTimeOffset.UtcNow : null, RevokedBy = revoked ? "seed" : null
    };

    public static void MapP01Endpoints(this WebApplication app)
    {
        app.MapPost("/api/v1/assets", async (CreateAsset req, HttpContext ctx, AppDbContext db, IIdentityProvider idp, ScopeService scope, AuditWriter audit) =>
        {
            var who = idp.Authenticate(ctx);
            if (who is null) return Results.Unauthorized();
            if (string.IsNullOrWhiteSpace(req.ExternalTag) || string.IsNullOrWhiteSpace(req.EquipmentType))
                return Results.BadRequest(new { error = "externalTag and equipmentType are required" });
            var site = await db.Sites.FirstOrDefaultAsync(s => s.Id == req.SiteId && s.CustomerAccountId == req.CustomerAccountId);
            if (site is null) return Results.NotFound();
            var grants = await scope.ActiveGrants(who);
            if (!ScopeService.Covers(grants, Permission.Read, site.TenantId, site.CustomerAccountId, site.Id)) return Results.NotFound();
            if (!ScopeService.Covers(grants, Permission.Write, site.TenantId, site.CustomerAccountId, site.Id)) return Forbidden();
            if (await db.Assets.AnyAsync(x => x.TenantId == site.TenantId && x.CustomerAccountId == site.CustomerAccountId && x.ExternalTag == req.ExternalTag))
                return Results.Conflict(new { error = "external tag already exists for this customer" });

            var now = DateTimeOffset.UtcNow;
            var a = new ServiceAsset
            {
                Id = Guid.NewGuid(), TenantId = site.TenantId, CustomerAccountId = site.CustomerAccountId,
                ExternalTag = req.ExternalTag, EquipmentType = req.EquipmentType, Serial = req.Serial,
                CurrentSiteId = site.Id, Status = AssetStatus.Active, Version = 1, CreatedAt = now
            };
            var reason = string.IsNullOrWhiteSpace(req.Reason) ? "registered" : req.Reason!;
            db.Assets.Add(a);
            db.AssetLocationHistory.Add(new AssetLocationHistory { Id = Guid.NewGuid(), TenantId = a.TenantId, AssetId = a.Id, SiteId = site.Id, ValidFrom = now, Reason = reason, Actor = who.Id });
            db.AssetStatusHistory.Add(new AssetStatusHistory { Id = Guid.NewGuid(), TenantId = a.TenantId, AssetId = a.Id, Status = AssetStatus.Active, ValidFrom = now, Reason = "registered", Actor = who.Id });
            audit.Add(a.TenantId, who.Id, "asset.create", "ServiceAsset", a.Id.ToString(), a.Version, a.CustomerAccountId, site.Id, reason, Corr(ctx));
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException) { return Results.Conflict(new { error = "external tag already exists for this customer" }); }
            return Results.Created($"/api/v1/assets/{a.Id}", Dto(a));
        });

        app.MapGet("/api/v1/assets/{id:guid}", async (Guid id, HttpContext ctx, AppDbContext db, IIdentityProvider idp, ScopeService scope) =>
        {
            var who = idp.Authenticate(ctx);
            if (who is null) return Results.Unauthorized();
            var a = await db.Assets.FirstOrDefaultAsync(x => x.Id == id);
            if (a is null) return Results.NotFound();
            var grants = await scope.ActiveGrants(who);
            if (!ScopeService.Covers(grants, Permission.Read, a.TenantId, a.CustomerAccountId, a.CurrentSiteId)) return Results.NotFound();
            return Results.Ok(Dto(a));
        });

        app.MapGet("/api/v1/assets", async (HttpContext ctx, AppDbContext db, IIdentityProvider idp, ScopeService scope) =>
        {
            var who = idp.Authenticate(ctx);
            if (who is null) return Results.Unauthorized();
            var grants = await scope.ActiveGrants(who);
            var tenantIds = grants.Select(g => g.TenantId).Distinct().ToList();
            var all = await db.Assets.Where(x => tenantIds.Contains(x.TenantId)).ToListAsync();
            var visible = all.Where(a => ScopeService.Covers(grants, Permission.Read, a.TenantId, a.CustomerAccountId, a.CurrentSiteId)).Select(Dto);
            return Results.Ok(visible);
        });

        app.MapGet("/api/v1/assets/{id:guid}/history", async (Guid id, HttpContext ctx, AppDbContext db, IIdentityProvider idp, ScopeService scope) =>
        {
            var who = idp.Authenticate(ctx);
            if (who is null) return Results.Unauthorized();
            var a = await db.Assets.FirstOrDefaultAsync(x => x.Id == id);
            if (a is null) return Results.NotFound();
            var grants = await scope.ActiveGrants(who);
            if (!ScopeService.Covers(grants, Permission.Read, a.TenantId, a.CustomerAccountId, a.CurrentSiteId)) return Results.NotFound();
            var loc = await db.AssetLocationHistory.Where(h => h.TenantId == a.TenantId && h.AssetId == a.Id).OrderBy(h => h.ValidFrom).ToListAsync();
            var st = await db.AssetStatusHistory.Where(h => h.TenantId == a.TenantId && h.AssetId == a.Id).OrderBy(h => h.ValidFrom).ToListAsync();
            return Results.Ok(new
            {
                asset = Dto(a),
                locations = loc.Select(h => new { h.SiteId, h.ValidFrom, h.ValidTo, h.Reason, h.Actor }),
                statuses = st.Select(h => new { status = h.Status.ToString(), h.ValidFrom, h.ValidTo, h.Reason, h.Actor })
            });
        });

        app.MapPost("/api/v1/assets/{id:guid}/move", async (Guid id, MoveAsset req, HttpContext ctx, AppDbContext db, IIdentityProvider idp, ScopeService scope, AuditWriter audit) =>
        {
            var who = idp.Authenticate(ctx);
            if (who is null) return Results.Unauthorized();
            var a = await db.Assets.FirstOrDefaultAsync(x => x.Id == id);
            if (a is null) return Results.NotFound();
            var grants = await scope.ActiveGrants(who);
            if (!ScopeService.Covers(grants, Permission.Read, a.TenantId, a.CustomerAccountId, a.CurrentSiteId)) return Results.NotFound();
            if (!ScopeService.Covers(grants, Permission.Write, a.TenantId, a.CustomerAccountId, a.CurrentSiteId)) return Forbidden();
            if (string.IsNullOrWhiteSpace(req.Reason)) return Results.BadRequest(new { error = "reason is required" });
            if (a.Status == AssetStatus.Retired) return Results.Conflict(new { error = "asset is retired" });
            if (req.ExpectedVersion != a.Version) return Results.Conflict(new { error = "stale version", currentVersion = a.Version });
            var to = await db.Sites.FirstOrDefaultAsync(s => s.Id == req.SiteId && s.TenantId == a.TenantId && s.CustomerAccountId == a.CustomerAccountId);
            if (to is null) return Results.NotFound();
            if (!ScopeService.Covers(grants, Permission.Write, a.TenantId, a.CustomerAccountId, to.Id)) return Forbidden();

            var now = DateTimeOffset.UtcNow;
            var open = await db.AssetLocationHistory.Where(h => h.TenantId == a.TenantId && h.AssetId == a.Id && h.ValidTo == null).ToListAsync();
            foreach (var h in open) h.ValidTo = now;
            db.AssetLocationHistory.Add(new AssetLocationHistory { Id = Guid.NewGuid(), TenantId = a.TenantId, AssetId = a.Id, SiteId = to.Id, ValidFrom = now, Reason = req.Reason!, Actor = who.Id });
            a.CurrentSiteId = to.Id;
            a.Version++;
            audit.Add(a.TenantId, who.Id, "asset.move", "ServiceAsset", a.Id.ToString(), a.Version, a.CustomerAccountId, to.Id, req.Reason!, Corr(ctx));
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException) { return Results.Conflict(new { error = "concurrent change, retry" }); }
            return Results.Ok(Dto(a));
        });

        app.MapPost("/api/v1/assets/{id:guid}/retire", async (Guid id, RetireAsset req, HttpContext ctx, AppDbContext db, IIdentityProvider idp, ScopeService scope, AuditWriter audit) =>
        {
            var who = idp.Authenticate(ctx);
            if (who is null) return Results.Unauthorized();
            var a = await db.Assets.FirstOrDefaultAsync(x => x.Id == id);
            if (a is null) return Results.NotFound();
            var grants = await scope.ActiveGrants(who);
            if (!ScopeService.Covers(grants, Permission.Read, a.TenantId, a.CustomerAccountId, a.CurrentSiteId)) return Results.NotFound();
            if (!ScopeService.Covers(grants, Permission.Write, a.TenantId, a.CustomerAccountId, a.CurrentSiteId)) return Forbidden();
            if (string.IsNullOrWhiteSpace(req.Reason)) return Results.BadRequest(new { error = "reason is required" });
            if (a.Status == AssetStatus.Retired) return Results.Conflict(new { error = "asset already retired" });
            if (req.ExpectedVersion != a.Version) return Results.Conflict(new { error = "stale version", currentVersion = a.Version });

            var now = DateTimeOffset.UtcNow;
            var open = await db.AssetStatusHistory.Where(h => h.TenantId == a.TenantId && h.AssetId == a.Id && h.ValidTo == null).ToListAsync();
            foreach (var h in open) h.ValidTo = now;
            db.AssetStatusHistory.Add(new AssetStatusHistory { Id = Guid.NewGuid(), TenantId = a.TenantId, AssetId = a.Id, Status = AssetStatus.Retired, ValidFrom = now, Reason = req.Reason!, Actor = who.Id });
            a.Status = AssetStatus.Retired;
            a.Version++;
            audit.Add(a.TenantId, who.Id, "asset.retire", "ServiceAsset", a.Id.ToString(), a.Version, a.CustomerAccountId, a.CurrentSiteId, req.Reason!, Corr(ctx));
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException) { return Results.Conflict(new { error = "concurrent change, retry" }); }
            return Results.Ok(Dto(a));
        });

        app.MapGet("/api/v1/audit", async (string? entityId, HttpContext ctx, AppDbContext db, IIdentityProvider idp, ScopeService scope) =>
        {
            var who = idp.Authenticate(ctx);
            if (who is null) return Results.Unauthorized();
            var grants = (await scope.ActiveGrants(who)).Where(g => ScopeService.Allows(Permission.ReadAudit, g.Role)).ToList();
            if (grants.Count == 0) return Forbidden();
            var tenantIds = grants.Select(g => g.TenantId).Distinct().ToList();
            var events = await db.AuditEvents
                .Where(e => tenantIds.Contains(e.TenantId) && (entityId == null || e.EntityId == entityId))
                .OrderByDescending(e => e.OccurredAt).Take(500).ToListAsync();
            var visible = events.Where(e => grants.Any(g => g.TenantId == e.TenantId && (g.ScopeType switch
            {
                ScopeType.Tenant => true,
                ScopeType.Customer => e.CustomerAccountId == g.CustomerAccountId,
                ScopeType.Site => e.CustomerAccountId == g.CustomerAccountId && e.SiteId == g.SiteId,
                _ => false
            }))).Select(e => new { e.OccurredAt, e.Actor, e.Action, e.EntityType, e.EntityId, e.EntityVersion, e.CustomerAccountId, e.SiteId, e.Reason, e.CorrelationId });
            return Results.Ok(visible);
        });

        app.MapPost("/api/v1/grants/{id:guid}/revoke", async (Guid id, RevokeGrant? req, HttpContext ctx, AppDbContext db, IIdentityProvider idp, ScopeService scope, AuditWriter audit) =>
        {
            var who = idp.Authenticate(ctx);
            if (who is null) return Results.Unauthorized();
            var target = await db.RoleGrants.FirstOrDefaultAsync(g => g.Id == id);
            if (target is null) return Results.NotFound();
            var grants = await scope.ActiveGrants(who);
            if (!grants.Any(g => g.TenantId == target.TenantId)) return Results.NotFound();
            if (!grants.Any(g => g.TenantId == target.TenantId && g.Role == RoleName.TenantAdmin && g.ScopeType == ScopeType.Tenant)) return Forbidden();
            if (target.RevokedAt != null) return Results.Conflict(new { error = "already revoked" });
            target.RevokedAt = DateTimeOffset.UtcNow;
            target.RevokedBy = who.Id;
            var reason = string.IsNullOrWhiteSpace(req?.Reason) ? "revoked" : req!.Reason!;
            audit.Add(target.TenantId, who.Id, "grant.revoke", "RoleGrant", target.Id.ToString(), null, target.CustomerAccountId, target.SiteId, reason, Corr(ctx));
            await db.SaveChangesAsync();
            return Results.Ok(new { revoked = true });
        });

        // Test-only seed + reset. Only mapped when FS_DEV_SEED=1 (never in a real deployment).
        if (Environment.GetEnvironmentVariable("FS_DEV_SEED") == "1")
        {
            app.MapPost("/api/v1/dev/seed", async (bool? reset, AppDbContext db) =>
            {
                if (reset == true)
                    await db.Database.ExecuteSqlRawAsync("TRUNCATE TABLE \"AuditEvents\",\"RoleGrants\",\"TeamMembers\",\"Teams\",\"Technicians\",\"AssetExternalReferences\",\"AssetLocationHistory\",\"AssetStatusHistory\",\"Assets\",\"Sites\",\"CustomerAccounts\",\"Tenants\" CASCADE");
                if (await db.Tenants.AnyAsync()) return Results.Ok(new { seeded = false, note = "already seeded" });
                var now = DateTimeOffset.UtcNow;
                db.Tenants.AddRange(new Tenant { Id = G(1), Name = "SVC-A", CreatedAt = now }, new Tenant { Id = G(2), Name = "SVC-B", CreatedAt = now });
                await db.SaveChangesAsync();
                db.CustomerAccounts.AddRange(C(11, 1, "Northwind Campus"), C(12, 1, "Fabrikam Plant"), C(21, 2, "Contoso Towers"));
                await db.SaveChangesAsync();
                db.Sites.AddRange(S(111, 1, 11, "Block 1"), S(112, 1, 11, "Block 2"), S(121, 1, 12, "Main Hall"), S(211, 2, 21, "Tower East"));
                db.Technicians.Add(new Technician { Id = G(301), TenantId = G(1), Name = "Tech One", PrincipalId = "tech-a1", CreatedAt = now });
                db.Teams.Add(new Team { Id = G(311), TenantId = G(1), Name = "Team Alpha", CreatedAt = now });
                await db.SaveChangesAsync();
                db.TeamMembers.Add(new TeamMember { TenantId = G(1), TeamId = G(311), TechnicianId = G(301) });
                db.RoleGrants.AddRange(
                    Gr(401, 1, "admin-a", RoleName.TenantAdmin, ScopeType.Tenant),
                    Gr(402, 1, "coord-a", RoleName.ServiceCoordinator, ScopeType.Tenant),
                    Gr(403, 1, "auditor-a", RoleName.Auditor, ScopeType.Tenant),
                    Gr(404, 1, "cust1-user", RoleName.CustomerUser, ScopeType.Customer, cust: 11),
                    Gr(405, 2, "admin-b", RoleName.TenantAdmin, ScopeType.Tenant),
                    Gr(406, 1, "revoked-user", RoleName.ServiceCoordinator, ScopeType.Tenant, revoked: true),
                    Gr(407, 1, "coord-temp", RoleName.ServiceCoordinator, ScopeType.Tenant),
                    Gr(408, 1, "tech-a1", RoleName.Technician, ScopeType.Technician, tech: 301));
                foreach (var t in new[] { 1L, 2L })
                    db.AuditEvents.Add(new AuditEvent { Id = Guid.NewGuid(), TenantId = G(t), OccurredAt = now, Actor = "seed", Action = "seed.completed", EntityType = "Tenant", EntityId = G(t).ToString(), Reason = "test fixture", CorrelationId = "seed" });
                await db.SaveChangesAsync();
                return Results.Ok(new { seeded = true });
            });
        }
    }
}
