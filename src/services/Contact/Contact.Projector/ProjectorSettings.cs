using Microsoft.Extensions.Configuration;

namespace Contact.Projector
{
    public sealed record ProjectorSettings(string ReadConnectionString, string BootstrapServers)
    {
        public static ProjectorSettings Read(IConfiguration configuration)
        {
            string read = Required(configuration.GetConnectionString("contact-read"), "contact-read");
            string bootstrap = Required(configuration["Kafka:BootstrapServers"], "Kafka:BootstrapServers");
            return new ProjectorSettings(read, bootstrap);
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
