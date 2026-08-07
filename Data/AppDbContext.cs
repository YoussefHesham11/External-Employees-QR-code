using Microsoft.EntityFrameworkCore;
using ElsewedyQRCodeApp.Models;

namespace ElsewedyQRCodeApp.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<ExternalEmployee> ExternalEmployees { get; set; }
        public DbSet<EmployeePhone> EmployeePhones { get; set; }
        public DbSet<EmployeeContactLink> EmployeeContactLinks { get; set; }
        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            // Configure cascading deletes for clean relational management
            modelBuilder.Entity<ExternalEmployee>()
                .HasMany(e => e.PhoneNumbers)
                .WithOne()
                .HasForeignKey(p => p.ExternalEmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ExternalEmployee>()
                .HasMany(e => e.ContactLinks)
                .WithOne()
                .HasForeignKey(c => c.ExternalEmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}