using System.Text.Json.Nodes;
using ProvisioningCopilot.Application.Services;
using ProvisioningCopilot.Domain.Entities;

namespace ProvisioningCopilot.Infrastructure.Teams;

public static class AdaptiveCardFactory
{
    public static JsonObject CreateApprovalCard(ProvisioningRequest r)
    {
        var resources = string.Join("\n- ", TemplateCatalog.PlannedResources(r.Template));
        return new JsonObject
        {
            ["$schema"] = "http://adaptivecards.io/schemas/adaptive-card.json",
            ["type"] = "AdaptiveCard",
            ["version"] = "1.5",
            ["body"] = new JsonArray
            {
                HeaderBlock(r),
                FactsBlock(r),
                new JsonObject
                {
                    ["type"] = "TextBlock",
                    ["text"] = "Resources to be created:",
                    ["weight"] = "bolder",
                    ["spacing"] = "medium"
                },
                new JsonObject
                {
                    ["type"] = "TextBlock",
                    ["text"] = "- " + resources,
                    ["wrap"] = true,
                    ["isSubtle"] = true
                }
            },
            ["actions"] = ActionsBlock(r)
        };
    }

    private static JsonObject HeaderBlock(ProvisioningRequest r) => new()
    {
        ["type"] = "ColumnSet",
        ["columns"] = new JsonArray
        {
            new JsonObject { ["type"] = "Column", ["width"] = "auto", ["items"] = new JsonArray { new JsonObject { ["type"] = "TextBlock", ["text"] = "INFRA", ["size"] = "large" } } },
            new JsonObject
            {
                ["type"] = "Column",
                ["width"] = "stretch",
                ["items"] = new JsonArray
                {
                    new JsonObject { ["type"] = "TextBlock", ["text"] = "Infrastructure Provisioning Request", ["weight"] = "bolder", ["size"] = "medium" },
                    new JsonObject { ["type"] = "TextBlock", ["text"] = $"Requested by {r.RequestedBy}", ["isSubtle"] = true, ["spacing"] = "none" }
                }
            }
        }
    };

    private static JsonObject FactsBlock(ProvisioningRequest r) => new()
    {
        ["type"] = "FactSet",
        ["facts"] = new JsonArray
        {
            new JsonObject { ["title"] = "Project", ["value"] = r.Project.Value },
            new JsonObject { ["title"] = "Environment", ["value"] = r.Environment.ToString() },
            new JsonObject { ["title"] = "Template", ["value"] = TemplateCatalog.ToSlug(r.Template) },
            new JsonObject { ["title"] = "Approval Tier", ["value"] = r.Tier.ToString() },
            new JsonObject { ["title"] = "Risk Level", ["value"] = r.Risk.ToString() },
            new JsonObject { ["title"] = "Est. Monthly Cost", ["value"] = $"€{r.EstimatedCost?.MonthlyAmount ?? 0:0.00}/month" },
            new JsonObject { ["title"] = "Graph Permissions", ["value"] = string.Join(", ", r.GraphPermissions) }
        }
    };

    private static JsonArray ActionsBlock(ProvisioningRequest r) => new()
    {
        new JsonObject
        {
            ["type"] = "Action.Submit",
            ["title"] = "Approve",
            ["style"] = "positive",
            ["data"] = new JsonObject { ["action"] = "approve", ["requestId"] = r.Id.ToString() }
        },
        new JsonObject
        {
            ["type"] = "Action.ShowCard",
            ["title"] = "Reject",
            ["card"] = new JsonObject
            {
                ["type"] = "AdaptiveCard",
                ["body"] = new JsonArray
                {
                    new JsonObject { ["type"] = "Input.Text", ["id"] = "rejectionReason", ["placeholder"] = "Reason for rejection...", ["isMultiline"] = true, ["isRequired"] = true }
                },
                ["actions"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["type"] = "Action.Submit",
                        ["title"] = "Confirm Rejection",
                        ["style"] = "destructive",
                        ["data"] = new JsonObject { ["action"] = "reject", ["requestId"] = r.Id.ToString() }
                    }
                }
            }
        }
    };
}
