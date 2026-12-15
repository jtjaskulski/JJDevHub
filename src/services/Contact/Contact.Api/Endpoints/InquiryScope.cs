namespace Contact.Api.Endpoints
{
    public sealed class InquiryScope(string name)
    {
        public string Name { get; } = name;
    }
}