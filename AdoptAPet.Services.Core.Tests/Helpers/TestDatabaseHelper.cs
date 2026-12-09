namespace AdoptAPet.Services.Core.Tests.Helpers
{
    using Data;
    using Microsoft.Data.Sqlite;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Diagnostics;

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

        public ApplicationDbContext CreateContextWithInterceptor(IInterceptor interceptor)
        {
            DbContextOptions<ApplicationDbContext> interceptorOptions =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseSqlite(connection)
                    .AddInterceptors(interceptor)
                    .Options;

            return new ApplicationDbContext(interceptorOptions);
        }

        public void Dispose()
        {
            Context.Dispose();
            connection.Dispose();
        }
    }
}