using Microsoft.EntityFrameworkCore;
using ExpoPlanner.Models;

namespace ExpoPlanner.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public AppDbContext() { }

        public DbSet<User> Users { get; set; }
        public DbSet<Pavilion> Pavilions { get; set; }
        public DbSet<Participant> Participants { get; set; }
        public DbSet<Stand> Stands { get; set; }
        public DbSet<Column> Columns { get; set; }
        public DbSet<ConnectionPoint> ConnectionPoints { get; set; }
        public DbSet<Log> Logs { get; set; }
        public DbSet<Exit> Exits { get; set; }
        public DbSet<FacilityElement> FacilityElements { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer("Server=DESKTOP-9F25J6N\\SQLEXPRESS;Database=ExpoPlannerDB;Trusted_Connection=True;TrustServerCertificate=True;");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Login)
                .IsUnique();

            modelBuilder.Entity<Stand>()
                .HasOne(s => s.Pavilion)
                .WithMany(p => p.Stands)
                .HasForeignKey(s => s.PavilionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Pavilion>(entity =>
            {
                entity.Property(e => e.Width).HasPrecision(10, 2);
                entity.Property(e => e.Height).HasPrecision(10, 2);
            });

            modelBuilder.Entity<Stand>(entity =>
            {
                entity.Property(e => e.X).HasPrecision(10, 2);
                entity.Property(e => e.Y).HasPrecision(10, 2);
                entity.Property(e => e.Width).HasPrecision(10, 2);
                entity.Property(e => e.Height).HasPrecision(10, 2);
                entity.Property(e => e.Rotation).HasPrecision(10, 2);
                entity.Property(e => e.NeedElectricity).HasDefaultValue(false);
                entity.Property(e => e.NeedWater).HasDefaultValue(false);
                entity.Property(e => e.NeedInternet).HasDefaultValue(false);
            });

            modelBuilder.Entity<Column>(entity =>
            {
                entity.Property(e => e.X).HasPrecision(10, 2);
                entity.Property(e => e.Y).HasPrecision(10, 2);
                entity.Property(e => e.Width).HasPrecision(10, 2);
                entity.Property(e => e.Height).HasPrecision(10, 2);
            });

            modelBuilder.Entity<ConnectionPoint>(entity =>
            {
                entity.Property(e => e.X).HasPrecision(10, 2);
                entity.Property(e => e.Y).HasPrecision(10, 2);
            });

            modelBuilder.Entity<Exit>(entity =>
            {
                entity.Property(e => e.X).HasPrecision(10, 2);
                entity.Property(e => e.Y).HasPrecision(10, 2);
                entity.Property(e => e.Width).HasPrecision(10, 2);
                entity.Property(e => e.Height).HasPrecision(10, 2);
                entity.Property(e => e.Rotation).HasPrecision(10, 2);
                entity.HasOne(e => e.Pavilion)
                      .WithMany()
                      .HasForeignKey(e => e.PavilionId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<FacilityElement>(entity =>
            {
                entity.Property(e => e.X).HasPrecision(10, 2);
                entity.Property(e => e.Y).HasPrecision(10, 2);
                entity.Property(e => e.Width).HasPrecision(10, 2);
                entity.Property(e => e.Height).HasPrecision(10, 2);
                entity.Property(e => e.Rotation).HasPrecision(10, 2);
                entity.Property(e => e.Name).HasMaxLength(100);
                entity.Property(e => e.Color).HasMaxLength(20);
            });
        }
    }
}