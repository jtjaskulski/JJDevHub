using Learning.Application.Ports;

namespace Learning.Application.Tests
{
    public sealed class CatalogActor : ICurrentActor
    {
        private CatalogActor(string name, bool isOwner, bool isStudent)
        {
            Name = name;
            IsOwner = isOwner;
            IsStudent = isStudent;
        }

        public static CatalogActor Owner { get; } = new("owner", true, false);

        public static CatalogActor OwnerWithoutName { get; } = new("", true, false);

        public string Name { get; }

        public bool IsOwner { get; }

        public bool IsStudent { get; }

        public static CatalogActor Student(string name)
        {
            return new CatalogActor(name, false, true);
        }
    }
}