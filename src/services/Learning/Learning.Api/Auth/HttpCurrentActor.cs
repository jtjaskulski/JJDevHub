using System.Security.Claims;

using JJDevHub.Auth;

using Learning.Application.Ports;

namespace Learning.Api.Auth
{
    public sealed class HttpCurrentActor(IHttpContextAccessor httpContextAccessor) : ICurrentActor
    {
        public string Name => Value(AuthRules.Subject);

        public bool IsOwner => Value(AuthRules.Role) == AuthRules.Owner;

        public bool IsStudent => Value(AuthRules.Role) == AuthRules.Student;

        private string Value(string claimType)
        {
            Claim? claim = httpContextAccessor.HttpContext?.User.FindFirst(claimType);
            if (claim is null || string.IsNullOrWhiteSpace(claim.Value))
            {
                return "";
            }

            return claim.Value;
        }
    }
}