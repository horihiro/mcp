// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Azure.Mcp.Core.Options;
using Azure.Mcp.Tools.CostManagement.Models;

namespace Azure.Mcp.Tools.CostManagement.Services;

public interface ICostManagementService
{
    /// <summary>
    /// Query cost data from Azure Cost Management.
    /// </summary>
    /// <param name="scope">The scope for the cost query (subscription, resource group, or management group).</param>
    /// <param name="fromDate">Start date in YYYY-MM-DD format.</param>
    /// <param name="toDate">End date in YYYY-MM-DD format.</param>
    /// <param name="granularity">Time granularity (Daily, Monthly).</param>
    /// <param name="metric">Metric to query (ActualCost, AmortizedCost, Usage).</param>
    /// <param name="groupBy">Dimensions to group by.</param>
    /// <param name="subscription">Subscription ID or name.</param>
    /// <param name="tenant">Optional tenant ID.</param>
    /// <param name="retryPolicy">Retry policy options.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Cost query result.</returns>
    Task<CostQueryResult> QueryCostsAsync(
        string? scope,
        string fromDate,
        string toDate,
        string? granularity,
        string? metric,
        string[]? groupBy,
        string subscription,
        string? tenant = null,
        RetryPolicyOptions? retryPolicy = null,
        CancellationToken cancellationToken = default);
}
