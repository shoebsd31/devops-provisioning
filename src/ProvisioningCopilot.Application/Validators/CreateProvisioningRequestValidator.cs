using FluentValidation;
using ProvisioningCopilot.Application.DTOs;

namespace ProvisioningCopilot.Application.Validators;

public sealed class CreateProvisioningRequestValidator : AbstractValidator<CreateProvisioningRequestCommand>
{
    private static readonly string[] Environments = { "poc", "dev", "qa", "uat", "prod" };

    public CreateProvisioningRequestValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MinimumLength(10).MaximumLength(2000);
        RuleFor(x => x.RequestedBy).NotEmpty().EmailAddress();
        RuleFor(x => x.EnvironmentType)
            .Must(env => env is null || Environments.Contains(env.ToLowerInvariant()))
            .WithMessage("EnvironmentType must be one of: poc, dev, qa, uat, prod.");
        RuleFor(x => x.ProjectName)
            .Matches("^[a-z][a-z0-9-]{1,18}[a-z0-9]$")
            .When(x => !string.IsNullOrWhiteSpace(x.ProjectName));
        RuleFor(x => x.Region).MaximumLength(30);
    }
}
