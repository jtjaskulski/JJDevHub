namespace Cv.Infrastructure.Read
{
    public sealed record SectionDecision(bool Accepted, SectionDocument? Document)
    {
        public static SectionDecision Reject()
        {
            return new SectionDecision(false, null);
        }

        public static SectionDecision Stale()
        {
            return new SectionDecision(true, null);
        }

        public static SectionDecision Write(SectionDocument document)
        {
            return new SectionDecision(true, document);
        }
    }
}