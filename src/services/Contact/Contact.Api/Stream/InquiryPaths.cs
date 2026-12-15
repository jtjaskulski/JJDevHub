namespace Contact.Api.Stream
{
    public static class InquiryPaths
    {
        public static bool IsStream(PathString path)
        {
            return path.Equals("/inquiries/stream", StringComparison.OrdinalIgnoreCase);
        }
    }
}
