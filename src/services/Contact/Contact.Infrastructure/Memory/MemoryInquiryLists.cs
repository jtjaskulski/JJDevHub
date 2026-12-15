using Contact.Application.ReadModels;

namespace Contact.Infrastructure.Memory
{
    public sealed class MemoryInquiryLists : IInquiryLists
    {
        private readonly Lock _gate = new();

        private readonly List<StudentInquiryItem> _students = [];

        private readonly List<RecruiterInquiryItem> _recruiters = [];

        public void Add(StudentInquiryItem item)
        {
            lock (_gate)
            {
                _students.Add(item);
            }
        }

        public void Add(RecruiterInquiryItem item)
        {
            lock (_gate)
            {
                _recruiters.Add(item);
            }
        }

        public Task<IReadOnlyList<StudentInquiryItem>> ListStudentsAsync(int take, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                return Task.FromResult<IReadOnlyList<StudentInquiryItem>>(Page(_students, take));
            }
        }

        public Task<IReadOnlyList<RecruiterInquiryItem>> ListRecruitersAsync(int take, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                return Task.FromResult<IReadOnlyList<RecruiterInquiryItem>>(Page(_recruiters, take));
            }
        }

        private static List<StudentInquiryItem> Page(List<StudentInquiryItem> source, int take)
        {
            var ordered = new List<StudentInquiryItem>(source);
            ordered.Sort(static (left, right) =>
            {
                int byTime = right.OccurredAt.CompareTo(left.OccurredAt);
                if (byTime != 0)
                {
                    return byTime;
                }

                return right.Id.CompareTo(left.Id);
            });
            if (ordered.Count > take)
            {
                ordered.RemoveRange(take, ordered.Count - take);
            }

            return ordered;
        }

        private static List<RecruiterInquiryItem> Page(List<RecruiterInquiryItem> source, int take)
        {
            var ordered = new List<RecruiterInquiryItem>(source);
            ordered.Sort(static (left, right) =>
            {
                int byTime = right.OccurredAt.CompareTo(left.OccurredAt);
                if (byTime != 0)
                {
                    return byTime;
                }

                return right.Id.CompareTo(left.Id);
            });
            if (ordered.Count > take)
            {
                ordered.RemoveRange(take, ordered.Count - take);
            }

            return ordered;
        }
    }
}
