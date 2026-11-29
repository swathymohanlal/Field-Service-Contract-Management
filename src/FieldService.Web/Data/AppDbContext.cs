using FieldService.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace FieldService.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<CustomerAccount> CustomerAccounts => Set<CustomerAccount>();
    public DbSet<Site> Sites => Set<Site>();
    public DbSet<ServiceAsset> Assets => Set<ServiceAsset>();
    public DbSet<AssetExternalReference> AssetExternalReferences => Set<AssetExternalReference>();
    public DbSet<AssetLocationHistory> AssetLocationHistory => Set<AssetLocationHistory>();
    public DbSet<AssetStatusHistory> AssetStatusHistory => Set<AssetStatusHistory>();
    public DbSet<Technician> Technicians => Set<Technician>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<RoleGrant> RoleGrants => Set<RoleGrant>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Tenant>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
        });

        b.Entity<CustomerAccount>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Site>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasAlternateKey(x => new { x.TenantId, x.CustomerAccountId, x.Id });
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.TimeZone).HasMaxLength(64).IsRequired();
            e.HasOne<CustomerAccount>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.CustomerAccountId })
                .HasPrincipalKey(c => new { c.TenantId, c.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ServiceAsset>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
            e.Property(x => x.ExternalTag).HasMaxLength(100).IsRequired();
            e.Property(x => x.EquipmentType).HasMaxLength(100).IsRequired();
            e.Property(x => x.Serial).HasMaxLength(100);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasIndex(x => new { x.TenantId, x.CustomerAccountId, x.ExternalTag }).IsUnique();
            e.HasOne<CustomerAccount>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.CustomerAccountId })
                .HasPrincipalKey(c => new { c.TenantId, c.Id })
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Site>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.CustomerAccountId, x.CurrentSiteId })
                .HasPrincipalKey(s => new { s.TenantId, s.CustomerAccountId, s.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AssetExternalReference>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.System).HasMaxLength(100).IsRequired();
            e.Property(x => x.Reference).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.AssetId, x.System, x.Reference }).IsUnique();
            e.HasOne<ServiceAsset>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.AssetId })
                .HasPrincipalKey(a => new { a.TenantId, a.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AssetLocationHistory>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            e.Property(x => x.Actor).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.AssetId, x.ValidFrom });
            e.HasOne<ServiceAsset>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.AssetId })
                .HasPrincipalKey(a => new { a.TenantId, a.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AssetStatusHistory>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            e.Property(x => x.Actor).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.AssetId, x.ValidFrom });
            e.HasOne<ServiceAsset>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.AssetId })
                .HasPrincipalKey(a => new { a.TenantId, a.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Technician>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.PrincipalId).HasMaxLength(200);
            e.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Team>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasAlternateKey(x => new { x.TenantId, x.Id });
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<TeamMember>(e =>
        {
            e.HasKey(x => new { x.TenantId, x.TeamId, x.TechnicianId });
            e.HasOne<Team>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.TeamId })
                .HasPrincipalKey(t => new { t.TenantId, t.Id })
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Technician>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.TechnicianId })
                .HasPrincipalKey(t => new { t.TenantId, t.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<RoleGrant>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.PrincipalId).HasMaxLength(200).IsRequired();
            e.Property(x => x.GrantedBy).HasMaxLength(200).IsRequired();
            e.Property(x => x.RevokedBy).HasMaxLength(200);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ScopeType).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.TenantId, x.PrincipalId });
            e.ToTable(t => t.HasCheckConstraint("CK_RoleGrant_Scope",
                "(\"ScopeType\" = 'Tenant' AND \"CustomerAccountId\" IS NULL AND \"SiteId\" IS NULL AND \"TechnicianId\" IS NULL) OR " +
                "(\"ScopeType\" = 'Customer' AND \"CustomerAccountId\" IS NOT NULL AND \"SiteId\" IS NULL AND \"TechnicianId\" IS NULL) OR " +
                "(\"ScopeType\" = 'Site' AND \"CustomerAccountId\" IS NOT NULL AND \"SiteId\" IS NOT NULL AND \"TechnicianId\" IS NULL) OR " +
                "(\"ScopeType\" = 'Technician' AND \"TechnicianId\" IS NOT NULL AND \"CustomerAccountId\" IS NULL AND \"SiteId\" IS NULL)"));
            e.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CustomerAccount>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.CustomerAccountId })
                .HasPrincipalKey(c => new { c.TenantId, c.Id })
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Site>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.CustomerAccountId, x.SiteId })
                .HasPrincipalKey(s => new { s.TenantId, s.CustomerAccountId, s.Id })
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Technician>().WithMany()
                .HasForeignKey(x => new { x.TenantId, x.TechnicianId })
                .HasPrincipalKey(t => new { t.TenantId, t.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AuditEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Actor).HasMaxLength(200).IsRequired();
            e.Property(x => x.Action).HasMaxLength(100).IsRequired();
            e.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
            e.Property(x => x.EntityId).HasMaxLength(100).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            e.Property(x => x.CorrelationId).HasMaxLength(100).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.OccurredAt });
            e.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId });
            e.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
