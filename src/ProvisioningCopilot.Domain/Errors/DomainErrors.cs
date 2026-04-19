namespace ProvisioningCopilot.Domain.Errors;

public static class DomainErrors
{
    public static class Naming
    {
        public const string InvalidCompanyPrefix = "naming.invalid_company_prefix";
        public const string InvalidProjectName = "naming.invalid_project_name";
        public const string InvalidInstance = "naming.invalid_instance";
        public const string NameTooLong = "naming.name_too_long";
        public const string UnknownResourceType = "naming.unknown_resource_type";
    }

    public static class Tags
    {
        public const string MissingRequiredTag = "tags.missing_required";
        public const string PocMissingExpiry = "tags.poc_missing_expiry";
        public const string PocExpiryTooFar = "tags.poc_expiry_too_far";
    }

    public static class Request
    {
        public const string InvalidState = "request.invalid_state";
        public const string BudgetExceeded = "request.budget_exceeded";
        public const string PermissionNotAllowed = "request.permission_not_allowed";
        public const string AlreadyDecided = "request.already_decided";
        public const string NotApproved = "request.not_approved";
        public const string ExtensionLimitReached = "request.extension_limit_reached";
    }
}
