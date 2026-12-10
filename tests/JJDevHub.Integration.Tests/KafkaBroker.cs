using Confluent.Kafka;

using DotNet.Testcontainers.Containers;

using Testcontainers.Kafka;

namespace JJDevHub.Integration.Tests
{
    public sealed class KafkaBroker : IAsyncLifetime
    {
        private KafkaContainer? _container;

        public string Bootstrap
        {
            get
            {
                KafkaContainer container = Required();
                return $"{container.Hostname}:{container.GetMappedPublicPort(KafkaBuilder.KafkaPort)}";
            }
        }

        public async ValueTask InitializeAsync()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string script = Path.Combine(AppContext.BaseDirectory, "create-topics.sh");
            if (!File.Exists(script))
            {
                throw new InvalidOperationException("Brak skryptu topiców.");
            }

            KafkaContainer container = new KafkaBuilder("apache/kafka:4.4.0")
                .WithKRaft()
                .WithEnvironment("KAFKA_AUTO_CREATE_TOPICS_ENABLE", "false")
                .WithResourceMapping(new FileInfo(script), new FileInfo("/create-topics.sh"))
                .Build();
            _container = container;
            await container.StartAsync(cancellationToken);
            await CreateTopicsAsync(cancellationToken);
        }

        public async ValueTask DisposeAsync()
        {
            if (_container is null)
            {
                return;
            }

            await _container.DisposeAsync();
        }

        public IAdminClient Admin()
        {
            var config = new AdminClientConfig
            {
                BootstrapServers = Bootstrap,
                AllowAutoCreateTopics = false,
            };
            return new AdminClientBuilder(config).Build();
        }

        public async Task<long> CreateTopicsAsync(CancellationToken cancellationToken)
        {
            KafkaContainer container = Required();
            string bootstrap = container.IpAddress + ":" + KafkaBuilder.BrokerPort;
            ExecResult result = await container.ExecAsync(
                ["/bin/bash", "/create-topics.sh", bootstrap],
                cancellationToken);
            if (result.ExitCode is not long code || code != 0)
            {
                throw new InvalidOperationException($"Skrypt topiców: {result.Stdout}{result.Stderr}");
            }

            return code;
        }

        private KafkaContainer Required()
        {
            if (_container is null)
            {
                throw new InvalidOperationException("Broker nie wystartował.");
            }

            return _container;
        }
    }
}