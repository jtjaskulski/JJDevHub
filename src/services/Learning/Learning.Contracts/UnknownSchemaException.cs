namespace Learning.Contracts
{
    public sealed class UnknownSchemaException : Exception
    {
        public UnknownSchemaException(int schemaVersion)
            : base("Unknown schema version " + schemaVersion + ".")
        {
            SchemaVersion = schemaVersion;
        }

        public int SchemaVersion { get; }
    }
}