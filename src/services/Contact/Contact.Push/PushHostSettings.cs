using Microsoft.Extensions.Configuration;

namespace Contact.Push
{
    public sealed record PushHostSettings(string WriteConnectionString, string BootstrapServers, bool Enabled)
    {
        public static PushHostSettings Read(IConfiguration configuration)
        {
            string write = Required(configuration.GetConnectionString("contact-write"), "contact-write");
            string bootstrap = Required(configuration["Kafka:BootstrapServers"], "Kafka:BootstrapServers");
            bool enabled = configuration.GetValue("Push:Enabled", false);
            return new PushHostSettings(write, bootstrap, enabled);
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