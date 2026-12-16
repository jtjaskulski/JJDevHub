using Contact.Application.Ports;
using Contact.Application.UseCases.Commands;

using JJDevHub.Shared.Kernel;

namespace Contact.Application.UseCases.Handlers
{
    public sealed class RemoveDeviceHandler(IDeviceTokens devices)
    {
        public async Task<Result> HandleAsync(RemoveDeviceCommand command, CancellationToken cancellationToken)
        {
            Result<string> token = DeviceRules.Token(command.Token);
            if (!token.IsSuccess)
            {
                return Result.Fail(token.Error);
            }

            await devices.RemoveAsync(command.OwnerSub, token.Value, cancellationToken);
            return Result.Ok();
        }
    }
}