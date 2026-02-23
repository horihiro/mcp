// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

namespace Azure.Mcp.Tools.CostManagement.Options;

public static class CostManagementOptionDefinitions
{
    public const string ScopeName = "scope";
    public const string FromDateName = "from";
    public const string ToDateName = "to";
    public const string GranularityName = "granularity";
    public const string MetricName = "metric";
    public const string GroupByName = "group-by";

    public static readonly Option<string> Scope = new($"--{ScopeName}")
    {
        Description = "The scope for the cost query. Can be a subscription ID (subscriptions/{subscriptionId}), resource group (subscriptions/{subscriptionId}/resourceGroups/{resourceGroupName}), or management group (providers/Microsoft.Management/managementGroups/{managementGroupId}).",
        Required = false
    };

    public static readonly Option<string> FromDate = new($"--{FromDateName}")
    {
        Description = "Start date for the cost query in YYYY-MM-DD format (e.g., '2024-01-01'). The date range can span up to 12 months.",
        Required = true
    };

    public static readonly Option<string> ToDate = new($"--{ToDateName}")
    {
        Description = "End date for the cost query in YYYY-MM-DD format (e.g., '2024-01-31'). The date range can span up to 12 months.",
        Required = true
    };

    public static readonly Option<string> Granularity = new($"--{GranularityName}")
    {
        Description = "Time granularity for the cost data. Valid values: 'Daily', 'Monthly'. Default is 'Daily'.",
        Required = false
    };

    public static readonly Option<string> Metric = new($"--{MetricName}")
    {
        Description = "The metric to query. Valid values: 'ActualCost', 'AmortizedCost', 'Usage'. Default is 'ActualCost'.",
        Required = false
    };

    public static readonly Option<string[]> GroupBy = new($"--{GroupByName}")
    {
        Description = "Group cost data by one or more dimensions. Valid values: 'ResourceGroup', 'ResourceType', 'ResourceLocation', 'ServiceName', 'Meter', 'SubscriptionId', 'SubscriptionName'.",
        Required = false,
        AllowMultipleArgumentsPerToken = true
    };
}
