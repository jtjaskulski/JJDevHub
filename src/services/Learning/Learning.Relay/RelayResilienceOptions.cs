using Microsoft.Extensions.Configuration;

namespace Learning.Relay
{
    public sealed record RelayResilienceOptions
    {
        public const int DefaultProduceTimeoutMs = 5_000;

        public const double DefaultFailureRatio = 0.5;

        public const int DefaultSamplingDurationMs = 30_000;

        public const int DefaultMinimumThroughput = 10;

        public const int DefaultBreakDurationMs = 15_000;

        public int ProduceTimeoutMs { get; init; } = DefaultProduceTimeoutMs;

        public double FailureRatio { get; init; } = DefaultFailureRatio;

        public int SamplingDurationMs { get; init; } = DefaultSamplingDurationMs;

        public int MinimumThroughput { get; init; } = DefaultMinimumThroughput;

        public int BreakDurationMs { get; init; } = DefaultBreakDurationMs;

        public static RelayResilienceOptions Read(IConfiguration configuration)
        {
            IConfigurationSection section = configuration.GetSection("Relay:Resilience");
            var options = new RelayResilienceOptions
            {
                ProduceTimeoutMs = section.GetValue("ProduceTimeoutMs", DefaultProduceTimeoutMs),
                FailureRatio = section.GetValue("FailureRatio", DefaultFailureRatio),
                SamplingDurationMs = section.GetValue("SamplingDurationMs", DefaultSamplingDurationMs),
                MinimumThroughput = section.GetValue("MinimumThroughput", DefaultMinimumThroughput),
                BreakDurationMs = section.GetValue("BreakDurationMs", DefaultBreakDurationMs),
            };
            Validate(options);
            return options;
        }

        public static void Validate(RelayResilienceOptions options)
        {
            if (options.ProduceTimeoutMs <= 0)
            {
                throw new InvalidOperationException("Zły Relay:Resilience:ProduceTimeoutMs.");
            }

            if (options.FailureRatio <= 0 || options.FailureRatio > 1)
            {
                throw new InvalidOperationException("Zły Relay:Resilience:FailureRatio.");
            }

            if (options.SamplingDurationMs < 500)
            {
                throw new InvalidOperationException("Zły Relay:Resilience:SamplingDurationMs.");
            }

            if (options.MinimumThroughput < 2)
            {
                throw new InvalidOperationException("Zły Relay:Resilience:MinimumThroughput.");
            }

            if (options.BreakDurationMs < 500)
            {
                throw new InvalidOperationException("Zły Relay:Resilience:BreakDurationMs.");
            }
        }
    }
}