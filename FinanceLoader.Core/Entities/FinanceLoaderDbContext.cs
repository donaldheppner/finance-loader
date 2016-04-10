using System.Data.Entity;

namespace FinanceLoader.Core.Entities
{
    public class FinanceLoaderDbContext : DbContext
    {
        public static string ConnectionString { get; set; }

        public static FinanceLoaderDbContext Create()
        {
            return new FinanceLoaderDbContext(ConnectionString);
        }

        private FinanceLoaderDbContext(string nameOrConnectionString) : base(nameOrConnectionString)
        {
        }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Transaction>().Property(o => o.Debit).HasPrecision(10, 2);
            modelBuilder.Entity<Transaction>().Property(o => o.Credit).HasPrecision(10, 2);
            modelBuilder.Entity<Transaction>().Property(o => o.Balance).HasPrecision(10, 2);

            base.OnModelCreating(modelBuilder);
        }

        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Source> Sources { get; set; }
        public DbSet<Tag> Tags { get; set; }

    }
}
