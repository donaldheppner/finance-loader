using System.Data.Entity;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Entities
{
    public class FinanceLoaderDbContext : DbContext
    {
        public static FinanceLoaderDbContext Create()
        {
            return new FinanceLoaderDbContext();
        }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AccountData>().Property(o => o.Debit).HasPrecision(10, 2);
            modelBuilder.Entity<AccountData>().Property(o => o.Credit).HasPrecision(10, 2);
            modelBuilder.Entity<AccountData>().Property(o => o.Balance).HasPrecision(10, 2);

            base.OnModelCreating(modelBuilder);
        }

        public DbSet<AccountData> AccountData { get; set; }
        public DbSet<AccountSource> AccountSources { get; set; }
        public DbSet<AccountTag> AccountTags { get; set; }

    }
}
