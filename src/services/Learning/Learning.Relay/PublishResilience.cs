using Polly;
using Polly.CircuitBreaker;

namespace Learning.Relay
{
    public sealed class PublishResilience
    {
        private readonly ResiliencePipeline _pipeline;

        private readonly CircuitBreakerStateProvider _state;

        public PublishResilience(RelayResilienceOptions options, TimeProvider time)
        {
            RelayResilienceOptions.Validate(options);
            _state = new CircuitBreakerStateProvider();
            _pipeline = new ResiliencePipelineBuilder
            {
                TimeProvider = time,
            }
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = options.FailureRatio,
                SamplingDuration = TimeSpan.FromMilliseconds(options.SamplingDurationMs),
                MinimumThroughput = options.MinimumThroughput,
                BreakDuration = TimeSpan.FromMilliseconds(options.BreakDurationMs),
                StateProvider = _state,
            })
            .AddTimeout(TimeSpan.FromMilliseconds(options.ProduceTimeoutMs))
            .Build();
        }

        public bool BlocksBatch
        {
            get
            {
                CircuitState state = _state.CircuitState;
                return state is CircuitState.Open or CircuitState.Isolated;
            }
        }

        public ValueTask ExecuteAsync(Func<CancellationToken, ValueTask> action, CancellationToken cancellationToken)
        {
            return _pipeline.ExecuteAsync(action, cancellationToken);
        }
    }
}