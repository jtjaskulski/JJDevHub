using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using JJDevHub.Auth;
using JJDevHub.Shared.Kernel;
using JJDevHub.Testing;

using Learning.Api.Assistant;
using Learning.Application.ReadModels;
using Learning.Domain;
using Learning.Infrastructure.Telemetry;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class AssistantTests
    {
        [Fact]
        public async Task Private_course_does_not_call_model()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-prywatny", "dotnet", "Prywatny", "Private", "private", 0);
            var chat = new GuardChat();
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-prywatny\",\"question\":\"o czym\"}", AuthRules.Student, "student-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            chat.Called.ShouldBeFalse();
        }

        [Fact]
        public async Task Tool_argument_with_invalid_slug_is_rejected()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-jawny", "dotnet", "Jawny", "Public", "public", 0);
            var reads = new RecordingReadQueries(factory.ReadQueries);
            var chat = new ScriptedChat(
                Calls((CourseTools.Excerpt, "Bad Slug")),
                Text("Gotowe."));
            await using WebApplicationFactory<Program> host = Open(factory, chat, reads);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-jawny\",\"question\":\"pokaz\"}", AuthRules.Student, "student-1"),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            body.ShouldContain("Gotowe.");
            reads.LessonSlugs.ShouldNotContain("Bad Slug");
            reads.LessonReads.ShouldBe(0);
            reads.OutlineReads.ShouldBe(0);
            ResultsOf(chat.LastMessages).ShouldContain("invalid slug");
        }

        [Fact]
        public async Task Guest_is_unauthorized()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            var chat = new GuardChat();
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-jawny\",\"question\":\"o czym\"}", null, "guest"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            chat.Called.ShouldBeFalse();
        }

        [Fact]
        public async Task Other_role_is_forbidden()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-jawny", "dotnet", "Jawny", "Public", "public", 0);
            var chat = new GuardChat();
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-jawny\",\"question\":\"o czym\"}", "recruiter", "recruiter-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            chat.Called.ShouldBeFalse();
        }

        [Fact]
        public async Task Blank_question_is_422()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-jawny", "dotnet", "Jawny", "Public", "public", 0);
            var chat = new GuardChat();
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-jawny\",\"question\":\"   \"}", AuthRules.Student, "student-1"),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            TypeOf(body).ShouldBe("learning.assistant.question_blank");
            chat.Called.ShouldBeFalse();
        }

        [Fact]
        public async Task Invalid_course_slug_does_not_query()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            var reads = new RecordingReadQueries(factory.ReadQueries);
            var chat = new GuardChat();
            await using WebApplicationFactory<Program> host = Open(factory, chat, reads);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"Bad Slug\",\"question\":\"o czym\"}", AuthRules.Student, "student-1"),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            TypeOf(body).ShouldBe("learning.slug.invalid");
            reads.Reads.ShouldBe(0);
            chat.Called.ShouldBeFalse();
        }

        [Fact]
        public async Task Unknown_course_does_not_call_model()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            var chat = new GuardChat();
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"nie-ma\",\"question\":\"o czym\"}", AuthRules.Student, "student-1"),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            TypeOf(body).ShouldBe("learning.course.missing");
            chat.Called.ShouldBeFalse();
        }

        [Fact]
        public async Task Owner_can_ask_about_private_course()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-prywatny", "dotnet", "Prywatny", "Private", "private", 0);
            var chat = new ScriptedChat(Text("Tak."));
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-prywatny\",\"question\":\"o czym\"}", AuthRules.Owner, "owner-1"),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            AnswerOf(body).ShouldBe("Tak.");
            chat.Called.ShouldBeTrue();
        }

        [Fact]
        public async Task Student_gets_answer_and_tool_name()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-studentow", "dotnet", "Studenci", "Students", "students", 1);
            var chat = new ScriptedChat(
                Calls((CourseTools.Outline, "kurs-studentow")),
                Text("O C#."));
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-studentow\",\"question\":\"o czym jest kurs\"}", AuthRules.Student, "student-1"),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            AnswerOf(body).ShouldBe("O C#.");
            ToolsOf(body).ShouldContain(CourseTools.Outline);
        }

        [Fact]
        public async Task Students_course_hides_private_lesson_and_returns_public_excerpt()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-studentow", "dotnet", "Studenci", "Students", "students", 2);
            await factory.AddLessonAsync(
                Published("wstep", "kurs-studentow", Visibility.Public, "Publiczna tresc lekcji", 1),
                cancellationToken);
            await factory.AddLessonAsync(
                Published("sekret", "kurs-studentow", Visibility.Private, "tajna-tresc-lekcji", 2),
                cancellationToken);
            var chat = new ScriptedChat(
                Calls((CourseTools.Excerpt, "sekret"), (CourseTools.Excerpt, "wstep")),
                Text("Odpowiedz."));
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-studentow\",\"question\":\"co jest w lekcjach\"}", AuthRules.Student, "student-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            List<string> results = ResultsOf(chat.LastMessages);
            results.ShouldContain("not found");
            string joined = string.Join("\n", results);
            joined.ShouldNotContain("tajna-tresc-lekcji");
            joined.ShouldContain("Publiczna tresc lekcji");
        }

        [Fact]
        public async Task Outline_omits_private_lesson()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-studentow", "dotnet", "Studenci", "Students", "students", 2);
            await factory.AddLessonAsync(
                Published("wstep", "kurs-studentow", Visibility.Public, "Publiczna tresc lekcji", 1),
                cancellationToken);
            await factory.AddLessonAsync(
                Published("sekret", "kurs-studentow", Visibility.Private, "tajna-tresc-lekcji", 2),
                cancellationToken);
            var chat = new ScriptedChat(
                Calls((CourseTools.Outline, "kurs-studentow")),
                Text("Spis."));
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-studentow\",\"question\":\"jaki spis\"}", AuthRules.Student, "student-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            string outline = string.Join("\n", ResultsOf(chat.LastMessages));
            outline.ShouldContain("wstep");
            outline.ShouldNotContain("sekret");
        }

        [Fact]
        public async Task Excerpt_drops_script_and_stops_at_1500_characters()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-jawny", "dotnet", "Jawny", "Public", "public", 1);
            string body = "<script>alert(1)</script>" + new string('a', 1600);
            await factory.AddLessonAsync(
                Published("dluga", "kurs-jawny", Visibility.Public, body, 1),
                cancellationToken);
            var chat = new ScriptedChat(
                Calls((CourseTools.Excerpt, "dluga")),
                Text("Skrot."));
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-jawny\",\"question\":\"daj skrot\"}", AuthRules.Student, "student-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            string excerpt = string.Join("\n", ResultsOf(chat.LastMessages));
            excerpt.Length.ShouldBeLessThanOrEqualTo(1500);
            excerpt.ShouldNotContain("<script");
            excerpt.ShouldContain("aaa");
        }

        [Fact]
        public async Task Fifth_tool_call_does_not_query()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-jawny", "dotnet", "Jawny", "Public", "public", 0);
            var reads = new RecordingReadQueries(factory.ReadQueries);
            var chat = new ScriptedChat(
                Calls(
                    (CourseTools.Excerpt, "lekcja-1"),
                    (CourseTools.Excerpt, "lekcja-2"),
                    (CourseTools.Excerpt, "lekcja-3"),
                    (CourseTools.Excerpt, "lekcja-4"),
                    (CourseTools.Excerpt, "lekcja-5")),
                Text("Koniec."));
            await using WebApplicationFactory<Program> host = Open(factory, chat, reads);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-jawny\",\"question\":\"piec razy\"}", AuthRules.Student, "student-1"),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            AnswerOf(body).ShouldBe("Koniec.");
            reads.LessonReads.ShouldBe(4);
            reads.LessonSlugs.ShouldNotContain("lekcja-5");
        }

        [Fact]
        public async Task Missing_client_is_503()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-jawny", "dotnet", "Jawny", "Public", "public", 0);
            await using WebApplicationFactory<Program> host = Open(factory, null);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-jawny\",\"question\":\"o czym\"}", AuthRules.Student, "student-1"),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
            TypeOf(body).ShouldBe("learning.assistant.unavailable");
            body.ShouldNotContain("StackTrace");
        }

        [Fact]
        public async Task Model_failure_is_503_without_secret()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-jawny", "dotnet", "Jawny", "Public", "public", 0);
            var chat = new GuardChat("provider-token-should-stay-out");
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-jawny\",\"question\":\"o czym\"}", AuthRules.Student, "student-1"),
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
            TypeOf(body).ShouldBe("learning.assistant.unavailable");
            body.ShouldNotContain("provider-token-should-stay-out");
            body.ShouldNotContain("StackTrace");
        }

        [Fact]
        public async Task Assistant_exposes_only_read_tools()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-jawny", "dotnet", "Jawny", "Public", "public", 0);
            var chat = new ScriptedChat(Text("Nic."));
            await using WebApplicationFactory<Program> host = Open(factory, chat);
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-jawny\",\"question\":\"jakie narzedzia\"}", AuthRules.Student, "student-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            chat.ToolNames.Count.ShouldBe(2);
            chat.ToolNames.ShouldContain(CourseTools.Outline);
            chat.ToolNames.ShouldContain(CourseTools.Excerpt);
        }

        [Fact]
        public async Task Span_records_model_and_tools_without_the_question()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            const string question = "pytanie-o-kursie-unikalne";
            var spans = new List<SpanSnapshot>();
            using var listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == LearningTelemetry.Name,
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
                SampleUsingParentId = (ref ActivityCreationOptions<string> _) => ActivitySamplingResult.AllData,
                ActivityStopped = activity => spans.Add(SpanSnapshot.From(activity)),
            };
            ActivitySource.AddActivityListener(listener);
            await using var factory = new LearningApiFactory();
            factory.AddCatalogCourse("kurs-jawny", "dotnet", "Jawny", "Public", "public", 0);
            var chat = new ScriptedChat(
                Calls((CourseTools.Outline, "kurs-jawny")),
                Text("Slad."));
            await using WebApplicationFactory<Program> host = Open(factory, chat, model: "test-model");
            using HttpClient client = host.CreateClient();

            using HttpResponseMessage response = await client.SendAsync(
                Ask("{\"courseSlug\":\"kurs-jawny\",\"question\":\"" + question + "\"}", AuthRules.Student, "student-1"),
                cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            SpanSnapshot span = spans.ShouldHaveSingleItem();
            span.Name.ShouldBe("learning.assistant.ask");
            span.Tags["assistant.model"].ShouldBe("test-model");
            span.Tags["assistant.tool_count"].ShouldBe("1");
            span.Tags["assistant.result"].ShouldBe("200");
            span.Tags.ContainsKey("assistant.elapsed_ms").ShouldBeTrue();
            foreach (string value in span.Tags.Values)
            {
                value.ShouldNotContain(question);
            }

            span.Name.ShouldNotContain(question);
        }

        private static WebApplicationFactory<Program> Open(
            LearningApiFactory factory,
            IChatClient? chat,
            RecordingReadQueries? reads = null,
            string? model = null)
        {
            return factory.WithWebHostBuilder(builder =>
            {
                if (model is not null)
                {
                    builder.UseSetting("ASSISTANT_MODEL", model);
                }

                builder.ConfigureTestServices(services =>
                {
                    if (reads is not null)
                    {
                        services.RemoveAll<IReadQueries>();
                        services.AddSingleton<IReadQueries>(reads);
                    }

                    services.RemoveAll<IChatClient>();
                    if (chat is not null)
                    {
                        services.AddSingleton(chat);
                    }
                });
            });
        }

        private static HttpRequestMessage Ask(string json, string? role, string subject)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/assistant/ask");
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            if (role is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue(
                    "Bearer",
                    JwksStub.Shared.Issue(role, subject));
            }

            return request;
        }

        private static Lesson Published(string slug, string course, Visibility visibility, string body, int order)
        {
            Result<Slug> lessonSlug = Slug.Create(slug);
            if (!lessonSlug.IsSuccess)
            {
                throw new InvalidOperationException(lessonSlug.Error.Code);
            }

            Result<Slug> courseSlug = Slug.Create(course);
            if (!courseSlug.IsSuccess)
            {
                throw new InvalidOperationException(courseSlug.Error.Code);
            }

            Result<LocalizedText> title = LocalizedText.Create(slug, slug);
            if (!title.IsSuccess)
            {
                throw new InvalidOperationException(title.Error.Code);
            }

            Result<LocalizedText> text = LocalizedText.Create(body, body);
            if (!text.IsSuccess)
            {
                throw new InvalidOperationException(text.Error.Code);
            }

            Result<Lesson> published = Lesson.Publish(
                lessonSlug.Value,
                title.Value,
                text.Value,
                courseSlug.Value,
                visibility,
                order,
                TimeProvider.System);
            if (!published.IsSuccess)
            {
                throw new InvalidOperationException(published.Error.Code);
            }

            return published.Value;
        }

        private static ChatResponse Text(string answer)
        {
            return new ChatResponse(new ChatMessage(ChatRole.Assistant, answer));
        }

        private static ChatResponse Calls(params (string Name, string Slug)[] calls)
        {
            var contents = new List<AIContent>();
            for (int index = 0; index < calls.Length; index++)
            {
                var arguments = new Dictionary<string, object?>
                {
                    ["slug"] = calls[index].Slug,
                };
                contents.Add(new FunctionCallContent("call-" + index.ToString(), calls[index].Name, arguments));
            }

            return new ChatResponse(new ChatMessage(ChatRole.Assistant, contents));
        }

        private static string TypeOf(string body)
        {
            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("type").GetString() ?? "";
        }

        private static string AnswerOf(string body)
        {
            using JsonDocument document = JsonDocument.Parse(body);
            return document.RootElement.GetProperty("answer").GetString() ?? "";
        }

        private static List<string> ToolsOf(string body)
        {
            using JsonDocument document = JsonDocument.Parse(body);
            var names = new List<string>();
            foreach (JsonElement item in document.RootElement.GetProperty("toolsUsed").EnumerateArray())
            {
                names.Add(item.GetString() ?? "");
            }

            return names;
        }

        private static List<string> ResultsOf(IEnumerable<ChatMessage> messages)
        {
            var results = new List<string>();
            foreach (ChatMessage message in messages)
            {
                foreach (AIContent content in message.Contents)
                {
                    if (content is FunctionResultContent result && result.Result is not null)
                    {
                        results.Add(result.Result.ToString() ?? "");
                    }
                }
            }

            return results;
        }

        private sealed class GuardChat : IChatClient
        {
            private readonly string _message;

            public GuardChat(string message = "model-called")
            {
                _message = message;
            }

            public bool Called { get; private set; }

            public Task<ChatResponse> GetResponseAsync(
                IEnumerable<ChatMessage> messages,
                ChatOptions? options = null,
                CancellationToken cancellationToken = default)
            {
                Called = true;
                cancellationToken.ThrowIfCancellationRequested();
                throw new InvalidOperationException(_message);
            }

            public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
                IEnumerable<ChatMessage> messages,
                ChatOptions? options = null,
                CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            public object? GetService(Type serviceType, object? serviceKey = null)
            {
                return null;
            }

            public void Dispose()
            {
            }
        }

        private sealed class ScriptedChat : IChatClient
        {
            private readonly Queue<ChatResponse> _responses = new();

            public ScriptedChat(params ChatResponse[] responses)
            {
                foreach (ChatResponse response in responses)
                {
                    _responses.Enqueue(response);
                }
            }

            public bool Called { get; private set; }

            public List<string> ToolNames { get; } = [];

            public IList<ChatMessage> LastMessages { get; private set; } = [];

            public Task<ChatResponse> GetResponseAsync(
                IEnumerable<ChatMessage> messages,
                ChatOptions? options = null,
                CancellationToken cancellationToken = default)
            {
                Called = true;
                cancellationToken.ThrowIfCancellationRequested();
                if (ToolNames.Count == 0 && options?.Tools is not null)
                {
                    foreach (AITool tool in options.Tools)
                    {
                        ToolNames.Add(tool.Name);
                    }
                }

                LastMessages = messages.ToList();
                if (_responses.Count == 0)
                {
                    throw new InvalidOperationException("model-called");
                }

                return Task.FromResult(_responses.Dequeue());
            }

            public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
                IEnumerable<ChatMessage> messages,
                ChatOptions? options = null,
                CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            public object? GetService(Type serviceType, object? serviceKey = null)
            {
                return null;
            }

            public void Dispose()
            {
            }
        }

        private sealed class RecordingReadQueries(IReadQueries inner) : IReadQueries
        {
            public int Reads { get; private set; }

            public int LessonReads { get; private set; }

            public int OutlineReads { get; private set; }

            public List<string> LessonSlugs { get; } = [];

            public Task<IReadOnlyList<CourseListItem>> ListCoursesAsync(
                VisibilityScope scope,
                ContentLanguage language,
                CancellationToken cancellationToken)
            {
                Reads++;
                return inner.ListCoursesAsync(scope, language, cancellationToken);
            }

            public Task<(CourseDetail Detail, int Version)?> FindCourseAsync(
                string slug,
                VisibilityScope scope,
                ContentLanguage language,
                CancellationToken cancellationToken,
                bool includeSource = false)
            {
                Reads++;
                return inner.FindCourseAsync(slug, scope, language, cancellationToken, includeSource);
            }

            public Task<(LessonDetail Detail, int Version)?> FindLessonAsync(
                string slug,
                VisibilityScope scope,
                ContentLanguage language,
                CancellationToken cancellationToken,
                bool includeSource = false)
            {
                Reads++;
                LessonReads++;
                LessonSlugs.Add(slug);
                return inner.FindLessonAsync(slug, scope, language, cancellationToken, includeSource);
            }

            public Task<IReadOnlyList<LessonOutline>> ListLessonOutlinesAsync(
                string courseSlug,
                VisibilityScope scope,
                ContentLanguage language,
                CancellationToken cancellationToken)
            {
                Reads++;
                OutlineReads++;
                return inner.ListLessonOutlinesAsync(courseSlug, scope, language, cancellationToken);
            }

            public Task<TechnologyDetail?> FindTechnologyAsync(
                string slug,
                ContentLanguage language,
                CancellationToken cancellationToken)
            {
                Reads++;
                return inner.FindTechnologyAsync(slug, language, cancellationToken);
            }

            public Task<IReadOnlyList<TechnologyDetail>> ListTechnologiesBySlugsAsync(
                IReadOnlyList<string> slugs,
                ContentLanguage language,
                CancellationToken cancellationToken)
            {
                Reads++;
                return inner.ListTechnologiesBySlugsAsync(slugs, language, cancellationToken);
            }

            public Task<IReadOnlyList<CourseByTechnology>> ListCoursesByTechnologiesAsync(
                IReadOnlyList<string> technologySlugs,
                VisibilityScope scope,
                ContentLanguage language,
                CancellationToken cancellationToken)
            {
                Reads++;
                return inner.ListCoursesByTechnologiesAsync(technologySlugs, scope, language, cancellationToken);
            }
        }

        private sealed record SpanSnapshot(string Name, Dictionary<string, string> Tags)
        {
            public static SpanSnapshot From(Activity activity)
            {
                var tags = new Dictionary<string, string>();
                foreach (KeyValuePair<string, object?> tag in activity.TagObjects)
                {
                    tags[tag.Key] = tag.Value?.ToString() ?? "";
                }

                return new SpanSnapshot(activity.OperationName, tags);
            }
        }
    }
}