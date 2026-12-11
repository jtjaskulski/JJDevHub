namespace Identity.Domain
{
    public enum RegistrationState
    {
        Started,
        WaitingForLearning,
        Completed,
        Rejected,
        TimedOut,
        Compensated
    }
}
