using Microsoft.EntityFrameworkCore;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Car> Cars { get; set; }
    public DbSet<Booking> Bookings { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<BookingStatusHistory> BookingStatusHistory { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<Refund> Refunds { get; set; }
    public DbSet<LicenceVerificationHistory> LicenceVerificationHistory { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ===== USER CONFIGURATION =====
        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.LicenceExpiry).HasColumnType("date");
            entity.HasOne<User>().WithMany().HasForeignKey(u => u.LicenceVerifiedBy).OnDelete(DeleteBehavior.SetNull);
            // DOB as date-only
            entity.Property(u => u.DOB)
                  .HasColumnType("date");

            // CreatedAt: default now()
            entity.Property(u => u.CreatedAt)
                  .HasDefaultValueSql("now()");

            // UpdatedAt: default now()
            entity.Property(u => u.UpdatedAt)
                  .HasDefaultValueSql("now()");

            // ✅ Indexes for performance
            entity.HasIndex(u => u.Email)
                  .IsUnique()
                  .HasDatabaseName("IX_Users_Email");

            entity.HasIndex(u => u.ICNumber)
                  .IsUnique()
                  .HasDatabaseName("IX_Users_ICNumber");

            entity.HasIndex(u => u.Role)
                  .HasDatabaseName("IX_Users_Role");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.Property(p => p.Amount).HasPrecision(18, 2);
            entity.Property(p => p.Currency).HasMaxLength(3).HasDefaultValue("MYR");
            entity.Property(p => p.Version).IsRowVersion();
            entity.HasIndex(p => p.IdempotencyKey).IsUnique();
            entity.HasIndex(p => new { p.BookingId, p.CreatedAt });
            entity.HasOne(p => p.Booking).WithMany().HasForeignKey(p => p.BookingId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Refund>(entity =>
        {
            entity.Property(r => r.Amount).HasPrecision(18, 2);
            entity.Property(r => r.Reason).HasMaxLength(500);
            entity.HasOne(r => r.Payment).WithMany().HasForeignKey(r => r.PaymentId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LicenceVerificationHistory>(entity =>
        {
            entity.HasOne(h => h.User).WithMany().HasForeignKey(h => h.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(h => h.VerifiedBy).WithMany().HasForeignKey(h => h.VerifiedById).OnDelete(DeleteBehavior.SetNull);
        });

        // ===== CAR CONFIGURATION =====
        modelBuilder.Entity<Car>(entity =>
        {
            entity.Property(c => c.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(c => c.UpdatedAt).HasDefaultValueSql("now()");
            entity.Property(c => c.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .HasDefaultValue(CarStatus.Available);
            entity.Property(c => c.Version).IsRowVersion();

            // ✅ Indexes for performance
            entity.HasIndex(c => c.PlateNo)
                  .IsUnique()
                  .HasDatabaseName("IX_Cars_PlateNo");

            entity.HasIndex(c => new { c.Brand, c.Model })
                  .HasDatabaseName("IX_Cars_Brand_Model");
        });

        // ===== BOOKING CONFIGURATION =====
        modelBuilder.Entity<Booking>(entity =>
        {
            entity.Property(b => b.StartDate).HasColumnType("date");
            entity.Property(b => b.EndDate).HasColumnType("date");
            entity.Property(b => b.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(b => b.UpdatedAt).HasDefaultValueSql("now()");
            entity.Property(b => b.LateFee).HasPrecision(18, 2).HasDefaultValue(0m);
            entity.Property(b => b.Version).IsRowVersion();
            entity.Property(b => b.CancellationReason).HasMaxLength(500);

            // ✅ Indexes for performance - Critical for overlap checks!
            entity.HasIndex(b => new { b.CarId, b.StartDate, b.EndDate })
                  .HasDatabaseName("IX_Bookings_CarId_Dates");

            entity.HasIndex(b => b.UserId)
                  .HasDatabaseName("IX_Bookings_UserId");

            entity.HasIndex(b => b.Status)
                  .HasDatabaseName("IX_Bookings_Status");

            entity.HasIndex(b => b.CreatedAt)
                  .HasDatabaseName("IX_Bookings_CreatedAt");

            // Foreign key relationships
            entity.HasOne(b => b.Car)
                  .WithMany()
                  .HasForeignKey(b => b.CarId)
                  .OnDelete(DeleteBehavior.Restrict); // Prevent accidental deletion

            entity.HasOne(b => b.User)
                  .WithMany()
                  .HasForeignKey(b => b.UserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BookingStatusHistory>(entity =>
        {
            entity.Property(history => history.ChangedAt).HasDefaultValueSql("now()");
            entity.Property(history => history.Note).HasMaxLength(1000);
            entity.HasOne(history => history.Booking)
                .WithMany()
                .HasForeignKey(history => history.BookingId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(history => history.ChangedByUser)
                .WithMany()
                .HasForeignKey(history => history.ChangedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(history => new { history.BookingId, history.ChangedAt });
        });

        // ===== REFRESH TOKEN CONFIGURATION =====
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.Property(rt => rt.CreatedAt).HasDefaultValueSql("now()");

            // ✅ Indexes for refresh token lookups
            entity.HasIndex(rt => rt.Token)
                  .IsUnique()
                  .HasDatabaseName("IX_RefreshTokens_Token");

            entity.HasIndex(rt => rt.UserId)
                  .HasDatabaseName("IX_RefreshTokens_UserId");

            entity.HasIndex(rt => rt.ExpiresAt)
                  .HasDatabaseName("IX_RefreshTokens_ExpiresAt");

            entity.HasOne(rt => rt.User)
                  .WithMany()
                  .HasForeignKey(rt => rt.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }

    public override int SaveChanges()
    {
        UpdateTimestamps();
        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return await base.SaveChangesAsync(cancellationToken);
    }

    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.Entity is User || e.Entity is Car || e.Entity is Booking);

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                ((dynamic)entry.Entity).CreatedAt = DateTime.UtcNow;
                ((dynamic)entry.Entity).UpdatedAt = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                ((dynamic)entry.Entity).UpdatedAt = DateTime.UtcNow;
            }
        }
    }
}
