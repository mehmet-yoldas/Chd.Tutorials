using Chd.Purchasing.Workflow.Models;
using Microsoft.EntityFrameworkCore;

namespace Chd.Purchasing.Workflow.Data;

public class PurchasingDbContext : DbContext
{
    public PurchasingDbContext(DbContextOptions<PurchasingDbContext> options) : base(options)
    {
    }

    public DbSet<PurchaseRequest> Requests => Set<PurchaseRequest>();
    public DbSet<ApprovalHistory> History => Set<ApprovalHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PurchaseRequest>().ToTable("PurchaseRequests");
        modelBuilder.Entity<ApprovalHistory>().ToTable("ApprovalHistory");

        modelBuilder.Entity<PurchaseRequest>()
            .Property(request => request.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseRequest>()
            .Property(request => request.Status)
            .HasConversion<string>();

        modelBuilder.Entity<ApprovalHistory>()
            .Property(entry => entry.ActorRole)
            .HasConversion<string>();

        modelBuilder.Entity<ApprovalHistory>()
            .Property(entry => entry.FromStatus)
            .HasConversion<string>();

        modelBuilder.Entity<ApprovalHistory>()
            .Property(entry => entry.ToStatus)
            .HasConversion<string>();

        modelBuilder.Entity<ApprovalHistory>()
            .HasOne(entry => entry.PurchaseRequest)
            .WithMany(request => request.History)
            .HasForeignKey(entry => entry.PurchaseRequestId);
    }
}
