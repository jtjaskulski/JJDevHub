using EFCore.NamingConventions;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Identity.Infrastructure.Persistence
{
    public sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
    {
        public IdentityDbContext CreateDbContext(string[] args)
        {
            string? connectionString = Environment.GetEnvironmentVariable("IDENTITY_WRITE_CONNECTION");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Brak IDENTITY_WRITE_CONNECTION.");
            }

            var options = new DbContextOptionsBuilder<IdentityDbContext>()
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .UseOpenIddict()
                .Options;
            return new IdentityDbContext(options);
        }
    }
}