using Identity.Application.Ports;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

namespace Identity.Application.UseCases.Handlers
{
    public sealed class GetRegistrationHandler(IRegistrationRepository registrations)
    {
        public async Task<Result<RegistrationStatus>> HandleAsync(Guid id, CancellationToken cancellationToken)
        {
            RegistrationSaga? saga = await registrations.FindAsync(id, cancellationToken);
            if (saga is null)
            {
                return Result<RegistrationStatus>.Fail(ResultErrorKind.NotFound, "identity.registration.missing");
            }

            return Result<RegistrationStatus>.Ok(new RegistrationStatus(saga.Id, saga.State.ToString()));
        }
    }
}
