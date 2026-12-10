using System.Diagnostics;
using System.Runtime.CompilerServices;

using Learning.Contracts;

using OpenTelemetry;
using OpenTelemetry.Context.Propagation;

namespace Learning.Infrastructure.Messaging
{
    public static class KafkaTracePropagation
    {
        private static readonly TextMapPropagator Propagator = CreatePropagator();

        public static void Inject(IDictionary<string, string> carrier, Activity activity)
        {
            Propagator.Inject(
                new PropagationContext(activity.Context, Baggage.Current),
                carrier,
                static (dictionary, key, value) => dictionary[key] = value);
        }

        public static ActivityContext Extract(IDictionary<string, string> carrier)
        {
            PropagationContext context = Propagator.Extract(default, carrier, Read);
            return context.ActivityContext;
        }

        public static ActivityContext ExtractStored(string? stored)
        {
            if (string.IsNullOrWhiteSpace(stored))
            {
                return default;
            }

            var source = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [MessageHeaders.TraceParent] = stored,
            };
            return Extract(source);
        }

        public static void Copy(string? stored, IDictionary<string, string> headers)
        {
            ActivityContext context = ExtractStored(stored);
            if (context.TraceId == default)
            {
                return;
            }

            Propagator.Inject(
                new PropagationContext(context, default),
                headers,
                static (dictionary, key, value) => dictionary[key] = value);
        }

        private static TextMapPropagator CreatePropagator()
        {
            RuntimeHelpers.RunClassConstructor(typeof(Sdk).TypeHandle);
            return Propagators.DefaultTextMapPropagator;
        }

        private static IEnumerable<string>? Read(IDictionary<string, string> carrier, string key)
        {
            if (!carrier.TryGetValue(key, out string? value) || string.IsNullOrEmpty(value))
            {
                return null;
            }

            return [value];
        }
    }
}
