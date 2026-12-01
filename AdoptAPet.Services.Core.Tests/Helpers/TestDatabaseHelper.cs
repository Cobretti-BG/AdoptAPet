namespace AdoptAPet.Services.Core.Tests.Helpers
{
    using Microsoft.Data.Sqlite;
    using Microsoft.EntityFrameworkCore;

    using AdoptAPet.Data;
    public sealed class TestDatabaseHelper : IDisposable
    {
        private readonly SqliteConnection connection;
        private readonly DbContextOptions<ApplicationDbContext> options;

        public ApplicationDbContext Context { get; }

        public TestDatabaseHelper()
        {
            connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();

            options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(connection)
                .Options;

            Context = CreateContext();
            Context.Database.EnsureCreated();
        }

        public ApplicationDbContext CreateContext()
        {
            return new ApplicationDbContext(options);
        }

        public void Dispose()
        {
            Context.Dispose();
            connection.Dispose();
        }
    }
}
