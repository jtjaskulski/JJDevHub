namespace JJDevHub.Shared.Kernel
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class EventNameAttribute(string name) : Attribute
    {
        public string Name { get; } = name;
    }
}