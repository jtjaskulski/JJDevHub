namespace News.Application
{
    public static class ArticleStreams
    {
        public static string Format(Guid id)
        {
            return "article/" + id.ToString("D");
        }
    }
}