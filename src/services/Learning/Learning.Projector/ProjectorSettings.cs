using Microsoft.Extensions.Configuration;

namespace Learning.Projector
{
    public sealed record ProjectorSettings(string ReadConnectionString, string BootstrapServers, int MaxAttempts)
    {
        public const int DefaultMaxAttempts = 5;

        public static ProjectorSettings Read(IConfiguration configuration)
        {
            string read = Required(configuration.GetConnectionString("learning-read"), "learning-read");
            string bootstrap = Required(configuration["Kafka:BootstrapServers"], "Kafka:BootstrapServers");
            int maxAttempts = configuration.GetValue("Projector:MaxAttempts", DefaultMaxAttempts);
            if (maxAttempts < 1)
            {
                throw new InvalidOperationException("Zły Projector:MaxAttempts.");
            }

            return new ProjectorSettings(read, bootstrap, maxAttempts);
        }

        private static string Required(string? value, string key)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Brak {key}.");
            }

            return value;
        }
    }
}