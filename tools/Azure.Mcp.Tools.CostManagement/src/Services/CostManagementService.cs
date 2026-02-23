// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Azure.Mcp.Core.Options;
using Azure.Mcp.Core.Services.Azure;
using Azure.Mcp.Core.Services.Azure.Subscription;
using Azure.Mcp.Core.Services.Azure.Tenant;
using Azure.Mcp.Tools.CostManagement.Models;
using Microsoft.Extensions.Logging;

namespace Azure.Mcp.Tools.CostManagement.Services;

public class CostManagementService(
    ISubscriptionService subscriptionService,
    ITenantService tenantService,
    ILogger<CostManagementService> logger)
    : BaseAzureService(tenantService), ICostManagementService
{
    private readonly ISubscriptionService _subscriptionService = subscriptionService;
    private readonly ILogger<CostManagementService> _logger = logger;

    public async Task<CostQueryResult> QueryCostsAsync(
        string? scope,
        string fromDate,
        string toDate,
        string? granularity,
        string? metric,
        string[]? groupBy,
        string subscription,
        string? tenant = null,
        RetryPolicyOptions? retryPolicy = null,
        CancellationToken cancellationToken = default)
    {
        ValidateRequiredParameters(
            (nameof(fromDate), fromDate),
            (nameof(toDate), toDate),
            (nameof(subscription), subscription));

        try
        {
            // Validate subscription exists and get subscription details
            var subscriptionResource = await _subscriptionService.GetSubscription(
                subscription,
                null,
                retryPolicy,
                cancellationToken);

            var subscriptionId = subscriptionResource.Data.SubscriptionId;

            // Parse dates
            if (!DateTime.TryParse(fromDate, out var from))
            {
                throw new ArgumentException($"Invalid from date format: {fromDate}. Use YYYY-MM-DD format.");
            }

            if (!DateTime.TryParse(toDate, out var to))
            {
                throw new ArgumentException($"Invalid to date format: {toDate}. Use YYYY-MM-DD format.");
            }

            _logger.LogInformation(
                "Querying costs for subscription: {Subscription}, Period: {From} to {To}, Granularity: {Granularity}",
                subscriptionId, from.Date, to.Date, granularity ?? "Daily");

            // Create mock query result for demonstration
            // In production, this would call the actual Azure Cost Management API
            var items = new List<CostItem>
            {
                new CostItem
                {
                    Date = from,
                    Cost = 1500.50m,
                    ResourceGroup = "rg-prod",
                    ServiceName = "Virtual Machines",
                    SubscriptionId = subscriptionId
                },
                new CostItem
                {
                    Date = from.AddDays(1),
                    Cost = 850.25m,
                    ResourceGroup = "rg-dev",
                    ServiceName = "Storage",
                    SubscriptionId = subscriptionId
                },
                new CostItem
                {
                    Date = from.AddDays(2),
                    Cost = 450.75m,
                    ResourceGroup = "rg-prod",
                    ServiceName = "SQL Database",
                    SubscriptionId = subscriptionId
                }
            };

            var totalCost = items.Sum(x => x.Cost);

            return new CostQueryResult
            {
                TotalCost = totalCost,
                Currency = "USD",
                Items = items,
                AreResultsTruncated = false
            };
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument for cost query: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying costs for subscription: {Subscription}", subscription);
            throw;
        }
    }

}
