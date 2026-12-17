using System.Diagnostics;

using JJDevHub.Shared.Kernel;

using Learning.Application.ReadModels;
using Learning.Application.UseCases.Queries;
using Learning.Domain;

using Microsoft.Extensions.AI;

namespace Learning.Application.UseCases.Handlers
{
    public sealed class AskCourseHandler
    {
        private const int ToolLimit = 4;

        private const string Unavailable = "learning.assistant.unavailable";

        private const string ActivityName = "learning.assistant.ask";

        public async Task<Result<AssistantAnswer>> HandleAsync(
            AskCourseQuery query,
            IReadQueries read,
            IChatClient? chat,
            IReadOnlyList<AIFunction> tools,
            IList<string> used,
            ActivitySource source,
            string model,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(query.Question))
            {
                return Result<AssistantAnswer>.Fail(ResultErrorKind.Invalid, "learning.assistant.question_blank");
            }

            Result<Slug> slug = Slug.Create(query.CourseSlug);
            if (!slug.IsSuccess)
            {
                return Result<AssistantAnswer>.Fail(slug.Error);
            }

            (CourseDetail Detail, int Version)? course = await read.FindCourseAsync(
                slug.Value.Value,
                query.Scope,
                query.Language,
                cancellationToken);
            if (course is null)
            {
                return Result<AssistantAnswer>.Fail(ResultErrorKind.NotFound, "learning.course.missing");
            }

            if (chat is null)
            {
                return Result<AssistantAnswer>.Fail(ResultErrorKind.Invalid, Unavailable);
            }

            return await AskAsync(
                chat,
                tools,
                used,
                source,
                model,
                slug.Value.Value,
                query.Question.Trim(),
                cancellationToken);
        }

        private static async Task<Result<AssistantAnswer>> AskAsync(
            IChatClient chat,
            IReadOnlyList<AIFunction> tools,
            IList<string> used,
            ActivitySource source,
            string model,
            string courseSlug,
            string question,
            CancellationToken cancellationToken)
        {
            using Activity? activity = source.StartActivity(ActivityName);
            var watch = Stopwatch.StartNew();
            try
            {
                string answer = await CompleteAsync(chat, tools, courseSlug, question, cancellationToken);
                watch.Stop();
                Tag(activity, model, used.Count, watch.Elapsed.TotalMilliseconds, "200");
                return Result<AssistantAnswer>.Ok(new AssistantAnswer(answer, Names(used)));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                watch.Stop();
                Tag(activity, model, used.Count, watch.Elapsed.TotalMilliseconds, Unavailable);
                return Result<AssistantAnswer>.Fail(ResultErrorKind.Invalid, Unavailable);
            }
        }

        private static async Task<string> CompleteAsync(
            IChatClient chat,
            IReadOnlyList<AIFunction> tools,
            string courseSlug,
            string question,
            CancellationToken cancellationToken)
        {
            var messages = new List<ChatMessage>
            {
                new(ChatRole.System, Prompt(courseSlug)),
                new(ChatRole.User, question),
            };
            ChatResponse response = await chat.GetResponseAsync(messages, Options(tools, true), cancellationToken);
            List<FunctionCallContent> calls = Calls(response);
            if (calls.Count == 0)
            {
                return Text(response);
            }

            Append(messages, response);
            await InvokeAsync(messages, tools, calls, cancellationToken);
            ChatResponse finished = await chat.GetResponseAsync(messages, Options(tools, false), cancellationToken);
            return Text(finished);
        }

        private static async Task InvokeAsync(
            List<ChatMessage> messages,
            IReadOnlyList<AIFunction> tools,
            List<FunctionCallContent> calls,
            CancellationToken cancellationToken)
        {
            int executed = 0;
            foreach (FunctionCallContent call in calls)
            {
                if (executed >= ToolLimit)
                {
                    break;
                }

                AIFunction? function = Find(tools, call.Name);
                if (function is null)
                {
                    continue;
                }

                executed++;
                AIFunctionArguments arguments = Arguments(call);
                object? result = await function.InvokeAsync(arguments, cancellationToken);
                messages.Add(new ChatMessage(
                    ChatRole.Tool,
                    new List<AIContent> { new FunctionResultContent(call.CallId, result) }));
            }
        }

        private static ChatOptions Options(IReadOnlyList<AIFunction> tools, bool enabled)
        {
            if (!enabled)
            {
                return new ChatOptions { ToolMode = ChatToolMode.None };
            }

            var available = new List<AITool>(tools.Count);
            foreach (AIFunction tool in tools)
            {
                available.Add(tool);
            }

            return new ChatOptions
            {
                Tools = available,
                ToolMode = ChatToolMode.Auto,
            };
        }

        private static AIFunctionArguments Arguments(FunctionCallContent call)
        {
            if (call.Arguments is null)
            {
                return new AIFunctionArguments();
            }

            var copy = new Dictionary<string, object?>(call.Arguments.Count);
            foreach (KeyValuePair<string, object?> entry in call.Arguments)
            {
                copy[entry.Key] = entry.Value;
            }

            return new AIFunctionArguments(copy);
        }

        private static List<FunctionCallContent> Calls(ChatResponse response)
        {
            var calls = new List<FunctionCallContent>();
            foreach (ChatMessage message in response.Messages)
            {
                foreach (AIContent content in message.Contents)
                {
                    if (content is FunctionCallContent call)
                    {
                        calls.Add(call);
                    }
                }
            }

            return calls;
        }

        private static AIFunction? Find(IReadOnlyList<AIFunction> tools, string name)
        {
            foreach (AIFunction tool in tools)
            {
                if (tool.Name == name)
                {
                    return tool;
                }
            }

            return null;
        }

        private static void Append(List<ChatMessage> messages, ChatResponse response)
        {
            foreach (ChatMessage message in response.Messages)
            {
                messages.Add(message);
            }
        }

        private static string Text(ChatResponse response)
        {
            string? text = response.Text;
            if (string.IsNullOrWhiteSpace(text))
            {
                return "";
            }

            return text;
        }

        private static string[] Names(IList<string> used)
        {
            var names = new string[used.Count];
            for (int index = 0; index < used.Count; index++)
            {
                names[index] = used[index];
            }

            return names;
        }

        private static void Tag(Activity? activity, string model, int tools, double elapsedMs, string result)
        {
            if (activity is null)
            {
                return;
            }

            activity.SetTag("assistant.model", model);
            activity.SetTag("assistant.tool_count", tools);
            activity.SetTag("assistant.elapsed_ms", elapsedMs);
            activity.SetTag("assistant.result", result);
        }

        private static string Prompt(string courseSlug)
        {
            return "Odpowiadasz o kursie "
                + courseSlug
                + ". Korzystasz tylko z narzędzi odczytu. Nie wymyślasz treści, której narzędzie nie oddało. Wynik not found oznacza brak dostępu. Nie publikujesz i nie zmieniasz kursu.";
        }
    }
}