using System.Threading.Channels;

namespace Contact.Api.Stream
{
    public sealed class InquiryStream
    {
        private readonly Lock _gate = new();

        private readonly List<Channel<InquiryNotice>> _subscribers = [];

        public ChannelReader<InquiryNotice> Subscribe()
        {
            var channel = Channel.CreateUnbounded<InquiryNotice>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false,
            });
            lock (_gate)
            {
                _subscribers.Add(channel);
            }

            return channel.Reader;
        }

        public void Unsubscribe(ChannelReader<InquiryNotice> reader)
        {
            Channel<InquiryNotice>? match = null;
            lock (_gate)
            {
                for (int index = 0; index < _subscribers.Count; index++)
                {
                    if (_subscribers[index].Reader == reader)
                    {
                        match = _subscribers[index];
                        _subscribers.RemoveAt(index);
                        break;
                    }
                }
            }

            if (match is not null)
            {
                match.Writer.TryComplete();
            }
        }

        public int Publish(InquiryNotice notice)
        {
            Channel<InquiryNotice>[] snapshot;
            lock (_gate)
            {
                snapshot = _subscribers.ToArray();
            }

            int written = 0;
            foreach (Channel<InquiryNotice> channel in snapshot)
            {
                if (channel.Writer.TryWrite(notice))
                {
                    written++;
                }
            }

            return written;
        }
    }
}
