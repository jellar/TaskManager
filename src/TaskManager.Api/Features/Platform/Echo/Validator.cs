using FluentValidation;

namespace TaskManager.Api.Features.Platform.Echo;

internal sealed class EchoValidator : AbstractValidator<EchoRequest>
{
    public EchoValidator() => RuleFor(r => r.Message).NotEmpty().MaximumLength(200);
}
