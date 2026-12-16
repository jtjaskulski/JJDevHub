using EFCore.NamingConventions;

using Microsoft.EntityFrameworkCore;

namespace Contact.Infrastructure.Persistence
{
    public static class ContactWriteSchema
    {
        public static async Task ApplyAsync(string connectionString, CancellationToken cancellationToken)
        {
            var options = new DbContextOptionsBuilder<ContactDbContext>()
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention()
                .Options;
            await using var context = new ContactDbContext(options);
            await context.Database.MigrateAsync(cancellationToken);
        }
    }
}