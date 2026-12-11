namespace News.Contracts
{
    public static class KafkaTopics
    {
        public const string Articles = "news.articles";

        public const string ArticlesDlq = "news.articles.dlq";
    }
}