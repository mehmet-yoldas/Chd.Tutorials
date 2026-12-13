using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Chd.Identity.Asymmetric.Api.Entities;

public partial class ServiceAuthorizationDBContext : DbContext
{
    public ServiceAuthorizationDBContext(DbContextOptions<ServiceAuthorizationDBContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Application> Applications { get; set; }

    public virtual DbSet<ApplicationUserRole> ApplicationUserRoles { get; set; }

    public virtual DbSet<AuthenticationType> AuthenticationTypes { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<VersionInfo> VersionInfos { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Application>(entity =>
        {
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
        });

        modelBuilder.Entity<ApplicationUserRole>(entity =>
        {
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();

            entity.HasOne(d => d.Application).WithMany(p => p.ApplicationUserRoles)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_application_user_role_application_id_application_id");

            entity.HasOne(d => d.Role).WithMany(p => p.ApplicationUserRoles)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_application_user_role_role_id_role_id");

            entity.HasOne(d => d.User).WithMany(p => p.ApplicationUserRoles)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_application_user_role_user_id_user_id");
        });

        modelBuilder.Entity<AuthenticationType>(entity =>
        {
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(e => e.Id).UseIdentityAlwaysColumn();

            entity.HasOne(d => d.AuthenticationType).WithMany(p => p.Users).HasConstraintName("FK_user_authentication_type_id_authentication_type_id");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
