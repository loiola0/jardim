using JardimBotanico.Application.Common;
using JardimBotanico.Domain.Audit;
using JardimBotanico.Domain.Bookings;
using JardimBotanico.Domain.Security;
using JardimBotanico.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace JardimBotanico.Infrastructure.Persistence;

public sealed class JardimDbContext : DbContext, IUnitOfWork
{
    public JardimDbContext(DbContextOptions<JardimDbContext> options)
        : base(options)
    {
    }

    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("jardim");

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.ToTable("bookings");
            entity.HasKey(booking => booking.Id);

            entity.Property(booking => booking.Id)
                .HasColumnName("id");

            entity.Property(booking => booking.Protocol)
                .HasColumnName("protocol")
                .HasMaxLength(24)
                .IsRequired();

            entity.HasIndex(booking => booking.Protocol)
                .IsUnique()
                .HasDatabaseName("ux_bookings_protocol");

            entity.OwnsOne(booking => booking.Contact, contact =>
            {
                contact.Property(item => item.Name)
                    .HasColumnName("visitor_name")
                    .HasMaxLength(160)
                    .IsRequired();

                contact.Property(item => item.Email)
                    .HasColumnName("visitor_email")
                    .HasMaxLength(180)
                    .IsRequired();

                contact.Property(item => item.Phone)
                    .HasColumnName("visitor_phone")
                    .HasMaxLength(40)
                    .IsRequired();

                contact.Property(item => item.City)
                    .HasColumnName("visitor_city")
                    .HasMaxLength(120);
            });

            entity.Navigation(booking => booking.Contact).IsRequired();

            entity.Property(booking => booking.VisitType)
                .HasColumnName("visit_type")
                .HasConversion<string>()
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(booking => booking.VisitDate)
                .HasColumnName("visit_date")
                .HasColumnType("date")
                .IsRequired();

            entity.Property(booking => booking.StartTime)
                .HasColumnName("start_time")
                .HasColumnType("time without time zone")
                .IsRequired();

            entity.Property(booking => booking.People)
                .HasColumnName("people")
                .IsRequired();

            entity.Property(booking => booking.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(booking => booking.ApprovalStatus)
                .HasColumnName("approval_status")
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(booking => booking.Notes)
                .HasColumnName("notes")
                .HasMaxLength(500);

            entity.Property(booking => booking.RequesterIpAddress)
                .HasColumnName("requester_ip_address")
                .HasMaxLength(80);

            entity.Property(booking => booking.SchoolResponsibleName)
                .HasColumnName("school_responsible_name")
                .HasMaxLength(160);

            entity.Property(booking => booking.StudentsCount)
                .HasColumnName("students_count");

            entity.Property(booking => booking.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.Property(booking => booking.UpdatedAtUtc)
                .HasColumnName("updated_at_utc")
                .HasColumnType("timestamp with time zone");

            entity.Property(booking => booking.CheckedInAtUtc)
                .HasColumnName("checked_in_at_utc")
                .HasColumnType("timestamp with time zone");

            entity.Property(booking => booking.CancelledAtUtc)
                .HasColumnName("cancelled_at_utc")
                .HasColumnType("timestamp with time zone");

            entity.Property(booking => booking.ApprovedAtUtc)
                .HasColumnName("approved_at_utc")
                .HasColumnType("timestamp with time zone");

            entity.Property(booking => booking.ApprovedByUserId)
                .HasColumnName("approved_by_user_id");

            entity.Property(booking => booking.RejectedAtUtc)
                .HasColumnName("rejected_at_utc")
                .HasColumnType("timestamp with time zone");

            entity.Property(booking => booking.RejectedByUserId)
                .HasColumnName("rejected_by_user_id");

            entity.Property(booking => booking.RejectionReason)
                .HasColumnName("rejection_reason")
                .HasMaxLength(500);

            entity.Ignore(booking => booking.CountsAgainstCapacity);

            entity.HasIndex(booking => new { booking.VisitType, booking.VisitDate, booking.StartTime })
                .HasDatabaseName("ix_bookings_slot");

            entity.HasIndex(booking => booking.Status)
                .HasDatabaseName("ix_bookings_status");

            entity.HasIndex(booking => booking.ApprovalStatus)
                .HasDatabaseName("ix_bookings_approval_status");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(user => user.Id);

            entity.Property(user => user.Id).HasColumnName("id");

            entity.Property(user => user.Email)
                .HasColumnName("email")
                .HasMaxLength(180)
                .IsRequired();

            entity.Property(user => user.NormalizedEmail)
                .HasColumnName("normalized_email")
                .HasMaxLength(180)
                .IsRequired();

            entity.HasIndex(user => user.NormalizedEmail)
                .IsUnique()
                .HasDatabaseName("ux_users_normalized_email");

            entity.Property(user => user.DisplayName)
                .HasColumnName("display_name")
                .HasMaxLength(160)
                .IsRequired();

            entity.Property(user => user.Role)
                .HasColumnName("role")
                .HasConversion<string>()
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(user => user.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(user => user.PasswordHash)
                .HasColumnName("password_hash")
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(user => user.MustChangePassword)
                .HasColumnName("must_change_password")
                .IsRequired();

            entity.Property(user => user.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.Property(user => user.UpdatedAtUtc)
                .HasColumnName("updated_at_utc")
                .HasColumnType("timestamp with time zone");

            entity.Property(user => user.LastLoginAtUtc)
                .HasColumnName("last_login_at_utc")
                .HasColumnType("timestamp with time zone");
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_tokens");
            entity.HasKey(token => token.Id);

            entity.Property(token => token.Id).HasColumnName("id");
            entity.Property(token => token.UserId).HasColumnName("user_id").IsRequired();

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Property(token => token.TokenHash)
                .HasColumnName("token_hash")
                .HasMaxLength(128)
                .IsRequired();

            entity.HasIndex(token => token.TokenHash)
                .IsUnique()
                .HasDatabaseName("ux_refresh_tokens_hash");

            entity.Property(token => token.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.Property(token => token.ExpiresAtUtc)
                .HasColumnName("expires_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.Property(token => token.RevokedAtUtc)
                .HasColumnName("revoked_at_utc")
                .HasColumnType("timestamp with time zone");

            entity.Property(token => token.CreatedByIp)
                .HasColumnName("created_by_ip")
                .HasMaxLength(80);

            entity.Property(token => token.RevokedByIp)
                .HasColumnName("revoked_by_ip")
                .HasMaxLength(80);

            entity.Property(token => token.ReplacedByTokenHash)
                .HasColumnName("replaced_by_token_hash")
                .HasMaxLength(128);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.HasKey(log => log.Id);

            entity.Property(log => log.Id).HasColumnName("id");

            entity.Property(log => log.Action)
                .HasColumnName("action")
                .HasMaxLength(120)
                .IsRequired();

            entity.Property(log => log.ActorUserId)
                .HasColumnName("actor_user_id");

            entity.Property(log => log.ActorEmail)
                .HasColumnName("actor_email")
                .HasMaxLength(180);

            entity.Property(log => log.ActorRole)
                .HasColumnName("actor_role")
                .HasMaxLength(60);

            entity.Property(log => log.EntityType)
                .HasColumnName("entity_type")
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(log => log.EntityId)
                .HasColumnName("entity_id")
                .HasMaxLength(120);

            entity.Property(log => log.MetadataJson)
                .HasColumnName("metadata_json")
                .HasColumnType("jsonb");

            entity.Property(log => log.IpAddress)
                .HasColumnName("ip_address")
                .HasMaxLength(80);

            entity.Property(log => log.UserAgent)
                .HasColumnName("user_agent")
                .HasMaxLength(300);

            entity.Property(log => log.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.HasIndex(log => log.CreatedAtUtc)
                .HasDatabaseName("ix_audit_logs_created_at");

            entity.HasIndex(log => log.Action)
                .HasDatabaseName("ix_audit_logs_action");
        });
    }
}
