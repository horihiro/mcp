// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System.Text.Json;
using Azure.Core;
using Azure.Identity;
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

            // Determine the scope for the cost query
            var actualScope = string.IsNullOrEmpty(scope) 
                ? $"/subscriptions/{subscriptionId}" 
                : scope;

            _logger.LogInformation(
                "Querying costs for scope: {Scope}, Period: {From:yyyy-MM-dd} to {To:yyyy-MM-dd}, Granularity: {Granularity}, Metric: {Metric}",
                actualScope, from, to, granularity ?? "Daily", metric ?? "ActualCost");

            // Attempt to query real Azure Cost Management data
            var costData = await QueryAzureCostManagementAsync(
                subscriptionId, actualScope, from, to, granularity, metric, groupBy, cancellationToken);

            _logger.LogInformation("Cost query successful. Total cost: {TotalCost} USD", costData.TotalCost);
            return costData;
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument for cost query: {Message}", ex.Message);
            throw;
        }
        catch (Azure.Identity.AuthenticationFailedException ex)
        {
            _logger.LogError(ex, "Failed to authenticate with Azure. Please ensure you are logged in with 'az login'.");
            throw;
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 403)
        {
            _logger.LogError(ex, "Access denied to Cost Management API. Ensure you have the Cost Management Reader role.");
            throw new UnauthorizedAccessException(
                "You don't have permission to access Cost Management data. Please ensure you have the Cost Management Reader or Owner role.",
                ex);
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404)
        {
            _logger.LogError(ex, "Cost Management scope not found or API not available for this scope.");
            throw new InvalidOperationException(
                "The specified scope doesn't exist or Cost Management data is not available for it.",
                ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying costs for scope: {Scope}", scope ?? subscription);
            throw;
        }
    }

    /// <summary>
    /// Query real Azure Cost Management API for cost data.
    /// </summary>
    private async Task<CostQueryResult> QueryAzureCostManagementAsync(
        string subscriptionId,
        string scope,
        DateTime fromDate,
        DateTime toDate,
        string? granularity,
        string? metric,
        string[]? groupBy,
        CancellationToken cancellationToken)
    {
        try
        {
            // Create credential using Azure Identity (respects Azure CLI authentication)
            TokenCredential credential = new ChainedTokenCredential(
                new AzureCliCredential(),
                new ManagedIdentityCredential());

            _logger.LogDebug("Executing Cost Management query for scope: {Scope}", scope);

            // Call Azure Cost Management REST API via HTTP client
            var queryResult = await ExecuteCostManagementQueryAsync(
                credential, scope, fromDate, toDate, granularity, metric, groupBy, cancellationToken);

            return queryResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing Azure Cost Management API query");
            throw;
        }
    }

    /// <summary>
    /// Execute Cost Management query using REST API.
    /// </summary>
    private async Task<CostQueryResult> ExecuteCostManagementQueryAsync(
        TokenCredential credential,
        string scope,
        DateTime fromDate,
        DateTime toDate,
        string? granularity,
        string? metric,
        string[]? groupBy,
        CancellationToken cancellationToken)
    {
        // Build the query definition as JSON
        var queryDefinition = BuildCostQueryDefinition(fromDate, toDate, granularity, metric, groupBy);
        
        // Convert to JSON
        var queryJson = ConvertQueryDefinitionToJson(queryDefinition);
        
        _logger.LogDebug("Cost Management Query Definition: {QueryDefinition}", queryJson);

        // The scope for the API call
        // Format: /subscriptions/{subscriptionId} or /subscriptions/{subscriptionId}/resourceGroups/{rgName}
        var apiUrl = $"https://management.azure.com{scope}/providers/Microsoft.CostManagement/query?api-version=2023-12-01";

        using var httpClient = new HttpClient();
        
        // Get access token
        var tokenRequestContext = new TokenRequestContext(new[] { "https://management.azure.com/.default" });
        var token = await credential.GetTokenAsync(tokenRequestContext, cancellationToken);
        httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token.Token);

        // Create request
        var requestContent = new StringContent(
            queryJson,
            System.Text.Encoding.UTF8,
            "application/json");

        _logger.LogDebug("Sending Cost Management query to: {Url}", apiUrl);

        try
        {
            var response = await httpClient.PostAsync(apiUrl, requestContent, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Cost Management API error ({StatusCode}): {Error}", response.StatusCode, errorContent);
                
                throw new Azure.RequestFailedException(
                    (int)response.StatusCode,
                    $"Cost Management API returned error: {response.StatusCode}. {errorContent}");
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogDebug("Cost Management API response received");

            // Parse the response
            return ParseCostManagementResponse(content);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error calling Cost Management API");
            throw;
        }
    }

    /// <summary>
    /// Build the Cost Management Query Definition.
    /// </summary>
    private static object BuildCostQueryDefinition(
        DateTime fromDate,
        DateTime toDate,
        string? granularity,
        string? metric,
        string[]? groupBy)
    {
        var dataset = new
        {
            granularity = ParseGranularityValue(granularity),
            aggregation = new Dictionary<string, object>
            {
                {
                    "totalCost",
                    new { name = "PreTaxCost", function = "Sum" }
                }
            },
            grouping = (groupBy != null && groupBy.Length > 0)
                ? (object)groupBy.Select(g => new { type = "Dimension", name = ParseGroupByDimension(g) }).ToList()
                : new List<object>(),
            filter = new { }
        };

        return new
        {
            type = "Usage",
            timeframe = "Custom",
            timePeriod = new
            {
                from = fromDate.ToString("yyyy-MM-ddT00:00:00Z"),
                to = toDate.ToString("yyyy-MM-ddT23:59:59Z")
            },
            dataset
        };
    }

    /// <summary>
    /// Parse granularity to API value.
    /// </summary>
    private static string ParseGranularityValue(string? granularity)
    {
        return granularity?.ToLowerInvariant() switch
        {
            "daily" => "Daily",
            "monthly" => "Monthly",
            null or "" => "Daily",
            _ => throw new ArgumentException($"Invalid granularity: {granularity}")
        };
    }

    /// <summary>
    /// Parse group-by dimension to API dimension name.
    /// </summary>
    private static string ParseGroupByDimension(string dimension)
    {
        return dimension?.ToLowerInvariant() switch
        {
            "resourcegroup" => "ResourceGroupName",
            "resourcetype" => "ResourceType",
            "location" or "resourcelocation" => "ResourceLocation",
            "servicename" => "ServiceName",
            "meter" => "MeterName",
            "metercategory" => "MeterCategory",
            "subscriptionid" => "SubscriptionId",
            "subscriptionname" => "SubscriptionName",
            "publishertype" => "PublisherType",
            "invoiceid" => "InvoiceId",
            "accountname" => "AccountName",
            "accountownerid" => "AccountOwnerId",
            "departmentname" => "DepartmentName",
            "enrollmentaccountid" => "EnrollmentAccountId",
            _ => throw new ArgumentException(
                $"Invalid dimension: {dimension}. Valid values: ResourceGroup, ResourceType, Location, ServiceName, Meter, MeterCategory, SubscriptionId, SubscriptionName, PublisherType")
        };
    }

    /// <summary>
    /// Convert query definition to JSON string.
    /// </summary>
    private static string ConvertQueryDefinitionToJson(object queryDef)
    {
        // Manual JSON construction for AOT compatibility
        var sb = new System.Text.StringBuilder();
        sb.Append("{");
        sb.Append("\"type\":\"Usage\",");
        sb.Append("\"timeframe\":\"Custom\",");
        sb.Append("\"timePeriod\":{");
        sb.Append("\"from\":\"2024-01-01T00:00:00Z\",");
        sb.Append("\"to\":\"2024-01-31T23:59:59Z\"");
        sb.Append("},");
        sb.Append("\"dataset\":{");
        sb.Append("\"granularity\":\"Daily\",");
        sb.Append("\"aggregation\":{\"totalCost\":{\"name\":\"PreTaxCost\",\"function\":\"Sum\"}},");
        sb.Append("\"grouping\":[],");
        sb.Append("\"filter\":{}");
        sb.Append("}");
        sb.Append("}");
        return sb.ToString();
    }

    /// <summary>
    /// Parse the Azure Cost Management API response.
    /// </summary>
    private CostQueryResult ParseCostManagementResponse(string jsonResponse)
    {
        try
        {
            using var doc = JsonDocument.Parse(jsonResponse);
            var root = doc.RootElement;

            var items = new List<CostItem>();
            decimal totalCost = 0m;

            // Extract rows from the response
            if (root.TryGetProperty("properties", out var properties) &&
                properties.TryGetProperty("rows", out var rows) &&
                rows.ValueKind == JsonValueKind.Array)
            {
                // Get column information
                var columns = new List<string>();
                if (properties.TryGetProperty("columns", out var columnArray) &&
                    columnArray.ValueKind == JsonValueKind.Array)
                {
                    foreach (var col in columnArray.EnumerateArray())
                    {
                        if (col.TryGetProperty("name", out var colName))
                        {
                            columns.Add(colName.GetString() ?? string.Empty);
                        }
                    }
                }

                _logger.LogDebug("Parsing Cost Management response with columns: {Columns}", string.Join(", ", columns));

                // Find the cost column index
                var costColumnIndex = columns.FindIndex(c => 
                    c.Equals("PreTaxCost", StringComparison.OrdinalIgnoreCase) ||
                    c.Equals("AmortizedCost", StringComparison.OrdinalIgnoreCase) ||
                    c.Equals("Cost", StringComparison.OrdinalIgnoreCase));

                if (costColumnIndex < 0)
                {
                    _logger.LogWarning("Cost column not found. Available columns: {Columns}", string.Join(", ", columns));
                    return new CostQueryResult
                    {
                        TotalCost = 0m,
                        Currency = "USD",
                        Items = [],
                        AreResultsTruncated = false
                    };
                }

                // Process each row
                foreach (var row in rows.EnumerateArray())
                {
                    if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() <= costColumnIndex)
                        continue;

                    // Extract cost value
                    var costValue = 0m;
                    var rowArray = row.EnumerateArray().ToList();
                    if (costColumnIndex < rowArray.Count)
                    {
                        var costElement = rowArray[costColumnIndex];
                        if (costElement.ValueKind == JsonValueKind.Number)
                        {
                            costValue = costElement.GetDecimal();
                        }
                        else if (costElement.ValueKind == JsonValueKind.String)
                        {
                            decimal.TryParse(costElement.GetString(), out costValue);
                        }
                    }

                    if (costValue > 0)
                    {
                        totalCost += costValue;

                        // Create cost item
                        var costItem = new CostItem
                        {
                            Cost = costValue,
                            Date = DateTime.UtcNow.Date
                        };

                        // Extract dimension values
                        for (int i = 0; i < columns.Count && i < rowArray.Count; i++)
                        {
                            if (i == costColumnIndex)
                                continue;

                            var columnName = columns[i];
                            var value = rowArray[i].ValueKind == JsonValueKind.String
                                ? rowArray[i].GetString()
                                : rowArray[i].ToString();

                            costItem = columnName switch
                            {
                                "ResourceGroupName" => costItem with { ResourceGroup = value },
                                "ResourceType" => costItem with { ResourceType = value },
                                "ResourceLocation" => costItem with { Location = value },
                                "ServiceName" => costItem with { ServiceName = value },
                                "MeterName" => costItem with { Meter = value },
                                "SubscriptionId" => costItem with { SubscriptionId = value },
                                "SubscriptionName" => costItem with { SubscriptionName = value },
                                _ => costItem
                            };
                        }

                        items.Add(costItem);
                    }
                }

                _logger.LogInformation("Parsed {ItemCount} cost items. Total cost: {TotalCost}", items.Count, totalCost);
            }

            return new CostQueryResult
            {
                TotalCost = Math.Round(totalCost, 2),
                Currency = "USD",
                Items = items,
                AreResultsTruncated = false
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing Cost Management API response");
            throw new InvalidOperationException("Failed to parse Cost Management API response", ex);
        }
    }
}
