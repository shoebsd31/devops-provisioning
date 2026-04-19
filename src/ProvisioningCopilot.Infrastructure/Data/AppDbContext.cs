using Microsoft.EntityFrameworkCore;
using ProvisioningCopilot.Infrastructure.Data.Entities;

namespace ProvisioningCopilot.Infrastructure.Data;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ProvisioningRequestRow> ProvisioningRequests => Set<ProvisioningRequestRow>();
    public DbSet<RequestGraphPermissionRow> RequestGraphPermissions => Set<RequestGraphPermissionRow>();
    public DbSet<ProvisionedResourceRow> ProvisionedResources => Set<ProvisionedResourceRow>();
    public DbSet<AppRegistrationRow> AppRegistrations => Set<AppRegistrationRow>();
    public DbSet<AuditLogRow> AuditLog => Set<AuditLogRow>();
    public DbSet<ApprovalRow> Approvals => Set<ApprovalRow>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<ProvisioningRequestRow>(e =>
        {
            e.ToTable("ProvisioningRequests");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
            e.Property(x => x.ProjectName).HasMaxLength(50).IsRequired();
            e.Property(x => x.EnvironmentType).HasMaxLength(10).IsRequired();
            e.Property(x => x.TemplateType).HasMaxLength(100).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.ApprovalTier).HasMaxLength(20).IsRequired();
            e.Property(x => x.RiskLevel).HasMaxLength(10).IsRequired();
            e.Property(x => x.EstimatedMonthlyCostEur).HasPrecision(10, 2);
            e.Property(x => x.RequestedBy).HasMaxLength(256).IsRequired();
            e.Property(x => x.ApprovedBy).HasMaxLength(256);
            e.Property(x => x.RejectionReason).HasMaxLength(1000);
            e.Property(x => x.Region).HasMaxLength(30).HasDefaultValue("westeurope");
            e.Property(x => x.ServiceNowTicketId).HasMaxLength(50);
            e.Property(x => x.PipelineRunUrl).HasMaxLength(500);
            e.Property(x => x.ResourceGroupName).HasMaxLength(90);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.RequestedBy);
            e.HasIndex(x => x.ExpiresAt).HasFilter("[ExpiresAt] IS NOT NULL");
        });

        b.Entity<RequestGraphPermissionRow>(e =>
        {
            e.ToTable("RequestGraphPermissions");
            e.HasKey(x => x.Id);
            e.Property(x => x.PermissionName).HasMaxLength(100).IsRequired();
            e.Property(x => x.PermissionType).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.RequestId);
        });

        b.Entity<ProvisionedResourceRow>(e =>
        {
            e.ToTable("ProvisionedResources");
            e.HasKey(x => x.Id);
            e.Property(x => x.ResourceName).HasMaxLength(256).IsRequired();
            e.Property(x => x.ResourceType).HasMaxLength(100).IsRequired();
            e.Property(x => x.AzureResourceId).HasMaxLength(500);
            e.HasIndex(x => x.RequestId);
        });

        b.Entity<AppRegistrationRow>(e =>
        {
            e.ToTable("AppRegistrations");
            e.HasKey(x => x.Id);
            e.Property(x => x.AppId).HasMaxLength(36).IsRequired();
            e.Property(x => x.ObjectId).HasMaxLength(36).IsRequired();
            e.Property(x => x.ServicePrincipalId).HasMaxLength(36).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(256).IsRequired();
            e.Property(x => x.CertificateKeyVaultSecretName).HasMaxLength(256);
            e.HasIndex(x => x.RequestId);
            e.HasIndex(x => x.AppId);
        });

        b.Entity<AuditLogRow>(e =>
        {
            e.ToTable("AuditLog");
            e.HasKey(x => x.Id);
            e.Property(x => x.Action).HasMaxLength(50).IsRequired();
            e.Property(x => x.PerformedBy).HasMaxLength(256).IsRequired();
            e.Property(x => x.Details).HasColumnType("NVARCHAR(MAX)");
            e.HasIndex(x => x.RequestId);
            e.HasIndex(x => x.Timestamp);
        });

        b.Entity<ApprovalRow>(e =>
        {
            e.ToTable("Approvals");
            e.HasKey(x => x.Id);
            e.Property(x => x.ApproverUpn).HasMaxLength(256).IsRequired();
            e.Property(x => x.ApproverGroup).HasMaxLength(50).IsRequired();
            e.Property(x => x.Decision).HasMaxLength(10).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(1000);
            e.HasIndex(x => x.RequestId);
        });
    }
}
