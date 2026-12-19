using Confluent.Kafka;

using News.Projector;

using Shouldly;

namespace News.Projector.Tests
{
    public sealed class ArticleMessagesTests
    {
        [Fact]
        public void TryRead_without_message_returns_false()
        {
            var record = new ConsumeResult<string, string>
            {
                Message = null,
            };
            bool read = ArticleMessages.TryRead(record, out ArticleMessage? message);

            read.ShouldBeFalse();
            message.ShouldBeNull();
            ArticleMessages.TryRead(null, out ArticleMessage? missing).ShouldBeFalse();
            missing.ShouldBeNull();
        }
    }
}