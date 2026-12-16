using JJDevHub.Audit;
using JJDevHub.Shared.Kernel;
using JJDevHub.Testing;

using Learning.Application;
using Learning.Application.Ports;
using Learning.Application.ReadModels;
using Learning.Domain;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Learning.Api.Tests
{
    public sealed class LearningApiFactory : WebApplicationFactory<Program>
    {
        private readonly bool _exposeAll;

        private readonly LessonRepository _lessons = new();

        private readonly ProgressStore _progress = new();

        private readonly CategoryRepository _categories = new();

        private readonly TechnologyRepository _technologies = new();

        private readonly CourseRepository _courses = new();

        private readonly SaveUnitOfWork _unitOfWork = new();

        private readonly IdempotencyStore _idempotency = new();

        private readonly MemoryReadQueries _read = new();

        public LearningApiFactory(bool exposeAll = false)
        {
            _exposeAll = exposeAll;
        }

        public bool HasProgress(string studentId, string lessonSlug)
        {
            return _progress.Contains(studentId, lessonSlug);
        }

        public MemoryReadQueries ReadQueries => _read;

        public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 11, 27, 18, 0, 0, TimeSpan.Zero));

        public void AllowTechnology(string slug)
        {
            _technologies.Allow(slug);
        }

        public void AddCatalogTechnology(string slug, string namePl, string nameEn)
        {
            _read.AddTechnology(slug, namePl, nameEn);
        }

        public void AddCatalogCourse(
            string slug,
            string technologySlug,
            string titlePl,
            string titleEn,
            string visibility,
            int lessonCount)
        {
            _read.AddCourse(slug, technologySlug, titlePl, titleEn, visibility, lessonCount);
        }

        public Task AddLessonAsync(Lesson lesson, CancellationToken cancellationToken)
        {
            _read.Add(lesson);
            return _lessons.AddAsync(lesson, cancellationToken);
        }

        public static Lesson LessonOf(string slug, Visibility visibility, string polish, int order)
        {
            Result<Slug> lessonSlug = Slug.Create(slug);
            if (!lessonSlug.IsSuccess)
            {
                throw new InvalidOperationException(lessonSlug.Error.Code);
            }

            Result<Slug> courseSlug = Slug.Create("basics");
            if (!courseSlug.IsSuccess)
            {
                throw new InvalidOperationException(courseSlug.Error.Code);
            }

            Result<LocalizedText> title = LocalizedText.Create("Wstęp", "Intro");
            if (!title.IsSuccess)
            {
                throw new InvalidOperationException(title.Error.Code);
            }

            Result<LocalizedText> body = LocalizedText.Create(polish, "# Title");
            if (!body.IsSuccess)
            {
                throw new InvalidOperationException(body.Error.Code);
            }

            Result<Lesson> published = Lesson.Publish(
                lessonSlug.Value,
                title.Value,
                body.Value,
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

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting(
                "ConnectionStrings:learning-write",
                "Host=127.0.0.1;Port=1;Database=learning_write;Username=learning;Password=learning");
            builder.UseSetting("Learning:MigrateOnStartup", "false");
            builder.UseSetting("Learning:ExposeAll", _exposeAll ? "true" : "false");
            builder.UseSetting("Auth:Authority", JwksStub.Shared.Authority);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILessonRepository>();
                services.AddSingleton<ILessonRepository>(_lessons);
                services.RemoveAll<IStudentProgressStore>();
                services.AddSingleton<IStudentProgressStore>(_progress);
                services.RemoveAll<ICategoryRepository>();
                services.AddSingleton<ICategoryRepository>(_categories);
                services.RemoveAll<ITechnologyRepository>();
                services.AddSingleton<ITechnologyRepository>(_technologies);
                services.RemoveAll<ICourseRepository>();
                services.AddSingleton<ICourseRepository>(_courses);
                services.RemoveAll<IUnitOfWork>();
                services.AddSingleton<IUnitOfWork>(_unitOfWork);
                services.RemoveAll<IIdempotencyStore>();
                services.AddSingleton<IIdempotencyStore>(_idempotency);
                services.RemoveAll<IReadQueries>();
                services.AddSingleton<IReadQueries>(_read);
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(Clock);
                services.RemoveAll<IAuditLog>();
                services.AddSingleton<IAuditLog>(new MemoryAudit());
            });
        }

        private sealed class LessonRepository : ILessonRepository
        {
            private readonly Dictionary<string, Lesson> _items = [];

            public Task AddAsync(Lesson lesson, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _items.Add(lesson.Slug.Value, lesson);
                return Task.CompletedTask;
            }

            public Task<Lesson?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _items.TryGetValue(slug, out Lesson? lesson);
                return Task.FromResult(lesson);
            }
        }

        private sealed class ProgressStore : IStudentProgressStore
        {
            private readonly Dictionary<(string StudentId, string LessonSlug), StudentProgress> _items = [];

            public Task<StudentProgress?> GetAsync(string studentId, string lessonSlug, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _items.TryGetValue((studentId, lessonSlug), out StudentProgress? progress);
                return Task.FromResult(progress);
            }

            public Task AddAsync(StudentProgress progress, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _items.Add((progress.StudentId, progress.LessonSlug.Value), progress);
                return Task.CompletedTask;
            }

            public bool Contains(string studentId, string lessonSlug)
            {
                return _items.ContainsKey((studentId, lessonSlug));
            }
        }

        private sealed class CategoryRepository : ICategoryRepository
        {
            public Task AddAsync(Category category, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }

            public Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult<Category?>(null);
            }
        }

        private sealed class TechnologyRepository : ITechnologyRepository
        {
            private readonly HashSet<string> _allowed = [];

            public void Allow(string slug)
            {
                _allowed.Add(slug);
            }

            public Task AddAsync(Technology technology, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _allowed.Add(technology.Slug.Value);
                return Task.CompletedTask;
            }

            public Task<Technology?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!_allowed.Contains(slug))
                {
                    return Task.FromResult<Technology?>(null);
                }

                Result<Slug> technologySlug = Slug.Create(slug);
                Result<Slug> categorySlug = Slug.Create("languages");
                Result<LocalizedText> name = LocalizedText.Create("C#", "C#");
                if (!technologySlug.IsSuccess || !categorySlug.IsSuccess || !name.IsSuccess)
                {
                    return Task.FromResult<Technology?>(null);
                }

                Result<Technology> published = Technology.Publish(
                    technologySlug.Value,
                    name.Value,
                    categorySlug.Value,
                    TimeProvider.System);
                return Task.FromResult(published.IsSuccess ? published.Value : null);
            }
        }

        private sealed class CourseRepository : ICourseRepository
        {
            private readonly Dictionary<string, Course> _items = [];

            public Task AddAsync(Course course, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _items.Add(course.Slug.Value, course);
                return Task.CompletedTask;
            }

            public Task<Course?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _items.TryGetValue(slug, out Course? course);
                return Task.FromResult(course);
            }

            public Task<Course?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                foreach (Course course in _items.Values)
                {
                    if (course.Id == id)
                    {
                        return Task.FromResult<Course?>(course);
                    }
                }

                return Task.FromResult<Course?>(null);
            }
        }

        private sealed class SaveUnitOfWork : IUnitOfWork
        {
            public Task SaveChangesAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }
        }

        private sealed class IdempotencyStore : IIdempotencyStore
        {
            private readonly Dictionary<string, IdempotencyEntry> _entries = [];

            public Task<IIdempotencyLock> AcquireAsync(string scope, string key, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string id = scope + "\n" + key;
                _entries.TryGetValue(id, out IdempotencyEntry? existing);
                return Task.FromResult<IIdempotencyLock>(new Lock(_entries, id, existing));
            }

            private sealed class Lock : IIdempotencyLock
            {
                private readonly Dictionary<string, IdempotencyEntry> _entries;

                private readonly string _id;

                public Lock(Dictionary<string, IdempotencyEntry> entries, string id, IdempotencyEntry? existing)
                {
                    _entries = entries;
                    _id = id;
                    Existing = existing;
                }

                public IdempotencyEntry? Existing { get; }

                public Task SaveAsync(IdempotencyEntry entry, CancellationToken cancellationToken)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    _entries[_id] = entry;
                    return Task.CompletedTask;
                }

                public Task CompleteAsync(CancellationToken cancellationToken)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return Task.CompletedTask;
                }

                public ValueTask DisposeAsync()
                {
                    return ValueTask.CompletedTask;
                }
            }
        }
    }
}