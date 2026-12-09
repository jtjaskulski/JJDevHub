using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Domain;

namespace Learning.Api.Tests
{
    public sealed class MemoryTechnologyRepository : ITechnologyRepository
    {
        private readonly Dictionary<string, Technology> _items = [];

        public static MemoryTechnologyRepository WithDotNet()
        {
            Result<Slug> slug = Slug.Create("dotnet");
            Result<Slug> category = Slug.Create("languages");
            Result<LocalizedText> name = LocalizedText.Create("C#", "C#");
            if (!slug.IsSuccess || !category.IsSuccess || !name.IsSuccess)
            {
                throw new InvalidOperationException("learning.seed.invalid");
            }

            Result<Technology> technology = Technology.Publish(slug.Value, name.Value, category.Value, TimeProvider.System);
            if (!technology.IsSuccess)
            {
                throw new InvalidOperationException(technology.Error.Code);
            }

            var repository = new MemoryTechnologyRepository();
            repository._items[technology.Value.Slug.Value] = technology.Value;
            return repository;
        }

        public Task AddAsync(Technology technology, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _items[technology.Slug.Value] = technology;
            return Task.CompletedTask;
        }

        public Task<Technology?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _items.TryGetValue(slug, out Technology? technology);
            return Task.FromResult(technology);
        }
    }
}
