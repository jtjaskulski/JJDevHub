using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

using JJDevHub.Shared.Kernel;

using Learning.Application.Integration;
using Learning.Contracts;
using Learning.Contracts.Integration;
using Learning.Domain;

using PactNet.Exceptions;
using PactNet.Verifier;

using Shouldly;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace Learning.ContractTests
{
    public sealed class IntegrationStateProviderPact
    {
        private const string Interaction = "technology dotnet integration state";

        private static readonly DateTimeOffset At = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

        private static readonly JsonSerializerOptions Json = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };

        [Fact]
        [Trait("Category", "Contract")]
        public void Technology_state_matches_cv_pact()
        {
            string json = ContractJson.Serialize(Example());
            Verify(() => Element(json));
        }

        [Fact]
        [Trait("Category", "Contract")]
        public void Missing_deleted_field_fails_the_pact()
        {
            Should.Throw<PactVerificationFailedException>(() => Verify(() => Change(node => node.Remove("deleted"))));
        }

        [Fact]
        [Trait("Category", "Contract")]
        public void Course_kind_fails_the_technology_pact()
        {
            Should.Throw<PactVerificationFailedException>(() => Verify(() => Change(node => node["kind"] = "course")));
        }

        private static void Verify(Func<object> content)
        {
            using var gate = new Mutex(false, "JJDevHub.CvLearningPact");
            Wait(gate);
            try
            {
                using var verifier = new PactVerifier("Learning");
                verifier
                    .WithMessages(
                        scenarios =>
                        {
                            scenarios.Add(
                                Interaction,
                                builder => builder.WithContent(content));
                        },
                        Json)
                    .WithFileSource(new FileInfo(PactFile()))
                    .Verify();
            }
            finally
            {
                gate.ReleaseMutex();
            }
        }

        private static void Wait(Mutex gate)
        {
            try
            {
                gate.WaitOne();
            }
            catch (AbandonedMutexException)
            {
                return;
            }
        }

        private static IntegrationStateV1 Example()
        {
            Result<Slug> slug = Slug.Create("dotnet");
            if (!slug.IsSuccess)
            {
                throw new InvalidOperationException(slug.Error.Code);
            }

            Result<Slug> category = Slug.Create("languages");
            if (!category.IsSuccess)
            {
                throw new InvalidOperationException(category.Error.Code);
            }

            Result<LocalizedText> title = LocalizedText.Create("C#", ".NET");
            if (!title.IsSuccess)
            {
                throw new InvalidOperationException(title.Error.Code);
            }

            LocalizedText? name = title.Value;
            if (name is null)
            {
                throw new InvalidOperationException(title.Error.Code);
            }

            Result<Technology> published = Technology.Publish(slug.Value, name, category.Value, new FixedClock());
            if (!published.IsSuccess)
            {
                throw new InvalidOperationException(published.Error.Code);
            }

            Technology? technology = published.Value;
            if (technology is null)
            {
                throw new InvalidOperationException(published.Error.Code);
            }

            return TechnologyIntegration.State(technology, At);
        }

        private static JsonElement Change(Action<JsonObject> change)
        {
            JsonNode? parsed = JsonNode.Parse(ContractJson.Serialize(Example()));
            if (parsed is not JsonObject node)
            {
                throw new InvalidOperationException("Stan technologii nie jest obiektem JSON.");
            }

            change(node);
            return Element(node.ToJsonString());
        }

        private static JsonElement Element(string json)
        {
            JsonElement? element = JsonSerializer.Deserialize<JsonElement>(json);
            if (element is null)
            {
                throw new InvalidOperationException("Puste ciało stanu.");
            }

            return element.Value;
        }

        private static string PactFile([CallerFilePath] string sourcePath = "")
        {
            string? directory = Path.GetDirectoryName(sourcePath);
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new InvalidOperationException("Brak katalogu testu.");
            }

            return Path.GetFullPath(Path.Combine(directory, "..", "pacts", "Cv-Learning.json"));
        }

        private sealed class FixedClock : TimeProvider
        {
            public override DateTimeOffset GetUtcNow()
            {
                return At;
            }
        }
    }
}