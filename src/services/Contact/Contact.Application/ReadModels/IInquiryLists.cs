namespace Contact.Application.ReadModels
{
    public interface IInquiryLists
    {
        Task<IReadOnlyList<StudentInquiryItem>> ListStudentsAsync(int take, CancellationToken cancellationToken);

        Task<IReadOnlyList<RecruiterInquiryItem>> ListRecruitersAsync(int take, CancellationToken cancellationToken);
    }
}
