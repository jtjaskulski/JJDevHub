using Identity.Application.Ports;
using Identity.Application.UseCases.Commands;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Logging;

namespace Identity.Application.UseCases.Handlers
{
    public sealed class IssueInviteHandler(
        IInviteRepository invites,
        IUnitOfWork unitOfWork,
        TimeProvider clock,
        ILogger<IssueInviteHandler> logger)
    {
        public async Task<Result<IssuedInvite>> HandleAsync(IssueInviteCommand command, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(command);
            string code = InviteCodes.Create();
            Result<Invite> issued = Invite.Issue(code, clock);
            if (!issued.IsSuccess)
            {
                return Result<IssuedInvite>.Fail(issued.Error);
            }

            Invite invite = issued.Value;
            await invites.AddAsync(invite, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Zaproszenie wydane. {InviteId}", invite.Id);
            return Result<IssuedInvite>.Ok(new IssuedInvite(invite.Id, invite.Code, invite.Role, invite.ExpiresAt));
        }
    }
}