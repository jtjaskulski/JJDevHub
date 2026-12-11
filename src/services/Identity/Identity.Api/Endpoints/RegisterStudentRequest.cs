namespace Identity.Api.Endpoints
{
    public sealed record RegisterStudentRequest(string Email, string Password, string Code);
}
