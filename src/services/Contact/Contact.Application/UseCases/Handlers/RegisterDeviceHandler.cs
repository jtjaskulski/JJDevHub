using Contact.Application.Ports;
using Contact.Application.UseCases.Commands;

using JJDevHub.Shared.Kernel;

namespace Contact.Application.UseCases.Handlers
{
    public sealed class RegisterDeviceHandler(IDeviceTokens devices, TimeProvider clock)
    {
        public async Task<Result> HandleAsync(RegisterDeviceCommand command, CancellationToken cancellationToken)
        {
            Result<string> token = DeviceRules.Token(command.Token);
            if (!token.IsSuccess)
            {
                return Result.Fail(token.Error);
            }

            Result<string> platform = DeviceRules.Platform(command.Platform);
            if (!platform.IsSuccess)
            {
                return Result.Fail(platform.Error);
            }

            await devices.SaveAsync(command.OwnerSub, token.Value, platform.Value, clock.GetUtcNow(), cancellationToken);
            return Result.Ok();
        }
    }
}