// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

namespace Azure.Mcp.Tools.CostManagement.Models;

/// <summary>
/// Represents the result of a cost management query.
/// </summary>
public record CostQueryResult
{
    /// <summary>
    /// Total cost for the specified period.
    /// </summary>
    public decimal TotalCost { get; init; }

    /// <summary>
    /// Currency code for the cost values (e.g., USD, EUR).
    /// </summary>
    public string Currency { get; init; } = "USD";

    /// <summary>
    /// List of cost items with detailed breakdown.
    /// </summary>
    public List<CostItem> Items { get; init; } = [];

    /// <summary>
    /// Indicates if results were truncated.
    /// </summary>
    public bool AreResultsTruncated { get; init; }
}

/// <summary>
/// Represents an individual cost item.
/// </summary>
public record CostItem
{
    /// <summary>
    /// Date for this cost item.
    /// </summary>
    public DateTime Date { get; init; }

    /// <summary>
    /// Cost amount.
    /// </summary>
    public decimal Cost { get; init; }

    /// <summary>
    /// Resource group name (if grouped by resource group).
    /// </summary>
    public string? ResourceGroup { get; init; }

    /// <summary>
    /// Resource type (if grouped by resource type).
    /// </summary>
    public string? ResourceType { get; init; }

    /// <summary>
    /// Resource location (if grouped by location).
    /// </summary>
    public string? Location { get; init; }

    /// <summary>
    /// Service name (if grouped by service).
    /// </summary>
    public string? ServiceName { get; init; }

    /// <summary>
    /// Subscription ID (if grouped by subscription).
    /// </summary>
    public string? SubscriptionId { get; init; }

    /// <summary>
    /// Subscription name (if grouped by subscription).
    /// </summary>
    public string? SubscriptionName { get; init; }

    /// <summary>
    /// Meter name (if grouped by meter).
    /// </summary>
    public string? Meter { get; init; }
}
