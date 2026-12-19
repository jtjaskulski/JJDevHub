using System.Security.Claims;

using Contact.Application.Ports;

using JJDevHub.Auth;

namespace Contact.Api.Auth
{
    public sealed class HttpCurrentActor(IHttpContextAccessor http) : ICurrentActor
    {
        public const string EmailClaim = "email";

        public string Name => Value(AuthRules.Subject);

        public bool IsStudent => Value(AuthRules.Role) == AuthRules.Student;

        public string Email => Value(EmailClaim);

        private string Value(string claimType)
        {
            Claim? claim = http.HttpContext?.User.FindFirst(claimType);
            if (claim is null || string.IsNullOrWhiteSpace(claim.Value))
            {
                return "";
            }

            return claim.Value;
        }
    }
}