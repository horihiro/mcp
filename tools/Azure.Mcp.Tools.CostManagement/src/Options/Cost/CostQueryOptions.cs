// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Azure.Mcp.Core.Options;

namespace Azure.Mcp.Tools.CostManagement.Options.Cost;

public class CostQueryOptions : SubscriptionOptions
{
    public string? Scope { get; set; }
    public string FromDate { get; set; } = string.Empty;
    public string ToDate { get; set; } = string.Empty;
    public string? Granularity { get; set; }
    public string? Metric { get; set; }
    public string[]? GroupBy { get; set; }
}
