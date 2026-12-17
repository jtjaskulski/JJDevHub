using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

using Confluent.Kafka;

using Cv.Infrastructure.Read;
using Cv.Projector;

using JJDevHub.Shared.Kernel;

using Learning.Contracts;
using Learning.Contracts.Integration;

using PactNet;

using Shouldly;

[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace Cv.ContractTests
{
    public sealed class LearningIntegrationConsumerPact
    {
        private const string Interaction = "technology dotnet integration state";

        private static readonly JsonSerializerOptions Json = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };

        [Fact]
        [Trait("Category", "Contract")]
        public void Technology_state_is_readable_by_cv()
        {
            Write(body =>
            {
                ConsumeResult<string, string> record = Record(body.GetRawText());
                IntegrationRead read = IntegrationMessages.Read(record);
                read.Copy.ShouldBe(new TechnologyCopy("dotnet", "C#", ".NET", false, 1));
            });
        }

        [Fact]
        [Trait("Category", "Contract")]
        public void Pact_file_keeps_technology_fields()
        {
            Write(static _ => { });
            string text = File.ReadAllText(PactFile());
            text.ShouldContain("dotnet");
            text.ShouldContain("technology");
            text.ShouldContain("namePl");
            text.ShouldContain("nameEn");
            text.ShouldContain("deleted");
            text.ShouldContain("stateVersion");
            text.ShouldNotContain("lesson");
            text.ShouldNotContain("bodyPl");
            text.ShouldNotContain("connection");
            text.ShouldNotContain("password");
            text.ShouldNotContain("Host=");
        }

        [Fact]
        [Trait("Category", "Contract")]
        public void Pact_file_is_unchanged_on_second_write()
        {
            Write(static _ => { });
            string first = File.ReadAllText(PactFile());
            Write(static _ => { });
            string second = File.ReadAllText(PactFile());
            second.ShouldBe(first);
        }

        private static void Write(Action<JsonElement> assert)
        {
            using var gate = new Mutex(false, "JJDevHub.CvLearningPact");
            Wait(gate);
            try
            {
                string directory = PactDirectory();
                Directory.CreateDirectory(directory);
                string path = PactFile();
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                var config = new PactConfig
                {
                    PactDir = directory,
                    DefaultJsonSettings = Json,
                };
                IPactV4 pact = Pact.V4("Cv", "Learning", config);
                pact.WithMessageInteractions()
                    .ExpectsToReceive(Interaction)
                    .WithJsonContent(
                        new
                        {
                            kind = "technology",
                            slug = "dotnet",
                            namePl = "C#",
                            nameEn = ".NET",
                            deleted = false,
                            stateVersion = 1,
                        },
                        Json)
                    .Verify(assert);
                Normalize(path);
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

        private static void Normalize(string path)
        {
            string text = File.ReadAllText(path);
            string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\r", "\n", StringComparison.Ordinal);
            if (!normalized.EndsWith('\n'))
            {
                normalized += "\n";
            }

            if (normalized != text)
            {
                File.WriteAllText(path, normalized);
            }
        }

        private static ConsumeResult<string, string> Record(string payload)
        {
            var headers = new Headers();
            headers.Add(MessageHeaders.MessageId, Encoding.UTF8.GetBytes(Guid.CreateVersion7().ToString("D")));
            headers.Add(MessageHeaders.MessageType, Encoding.UTF8.GetBytes(EventName.For<IntegrationStateV1>()));
            headers.Add(
                MessageHeaders.SchemaVersion,
                Encoding.UTF8.GetBytes(EventName.SchemaVersion<IntegrationStateV1>().ToString(CultureInfo.InvariantCulture)));
            return new ConsumeResult<string, string>
            {
                Topic = KafkaTopics.Integration,
                Message = new Message<string, string>
                {
                    Key = "dotnet",
                    Value = payload,
                    Headers = headers,
                },
            };
        }

        private static string PactFile()
        {
            return Path.Combine(PactDirectory(), "Cv-Learning.json");
        }

        private static string PactDirectory([CallerFilePath] string sourcePath = "")
        {
            string? directory = Path.GetDirectoryName(sourcePath);
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new InvalidOperationException("Brak katalogu testu.");
            }

            return Path.GetFullPath(Path.Combine(directory, "..", "pacts"));
        }
    }
}