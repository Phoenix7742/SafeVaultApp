using Microsoft.EntityFrameworkCore;

namespace SafeVaultApp.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Ensure your User class is in the SafeVaultApp.Data namespace
        public DbSet<User> Users { get; set; } = null!;
    public DbSet<FinancialReport> FinancialReports { get; set; } = null!;
    }
}