// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System.Text.Json.Serialization;
using Azure.Mcp.Core.Commands.Subscription;
using Azure.Mcp.Core.Extensions;
using Azure.Mcp.Tools.CostManagement.Models;
using Azure.Mcp.Tools.CostManagement.Options;
using Azure.Mcp.Tools.CostManagement.Options.Cost;
using Azure.Mcp.Tools.CostManagement.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Mcp.Core.Commands;
using Microsoft.Mcp.Core.Models.Command;
using Microsoft.Mcp.Core.Models.Option;

namespace Azure.Mcp.Tools.CostManagement.Commands.Cost;

public sealed class CostQueryCommand(ILogger<CostQueryCommand> logger) : SubscriptionCommand<CostQueryOptions>()
{
    private const string CommandTitle = "Query Azure Costs";
    private readonly ILogger<CostQueryCommand> _logger = logger;

    public override string Id => "a7b8c9d0-1234-5678-90ab-cdef12345678";

    public override string Name => "query";

    public override string Description =>
        """
        Retrieves cost and usage data from Azure Cost Management for a specified time period. Query costs at subscription, resource group, or management group scope. Supports daily or monthly granularity, multiple metrics (ActualCost, AmortizedCost, Usage), and grouping by various dimensions like resource group, resource type, location, and service name. Useful for cost analysis, budgeting, and optimization.
        """;

    public override string Title => CommandTitle;

    public override ToolMetadata Metadata => new()
    {
        Destructive = false,
        Idempotent = true,
        OpenWorld = false,
        ReadOnly = true,
        LocalRequired = false,
        Secret = false
    };

    protected override void RegisterOptions(Command command)
    {
        base.RegisterOptions(command);
        command.Options.Add(CostManagementOptionDefinitions.Scope.AsOptional());
        command.Options.Add(CostManagementOptionDefinitions.FromDate.AsRequired());
        command.Options.Add(CostManagementOptionDefinitions.ToDate.AsRequired());
        command.Options.Add(CostManagementOptionDefinitions.Granularity.AsOptional());
        command.Options.Add(CostManagementOptionDefinitions.Metric.AsOptional());
        command.Options.Add(CostManagementOptionDefinitions.GroupBy.AsOptional());
    }

    protected override CostQueryOptions BindOptions(ParseResult parseResult)
    {
        var options = base.BindOptions(parseResult);
        options.Scope = parseResult.GetValueOrDefault<string>(CostManagementOptionDefinitions.Scope.Name);
        options.FromDate = parseResult.GetValueOrDefault<string>(CostManagementOptionDefinitions.FromDate.Name)!;
        options.ToDate = parseResult.GetValueOrDefault<string>(CostManagementOptionDefinitions.ToDate.Name)!;
        options.Granularity = parseResult.GetValueOrDefault<string>(CostManagementOptionDefinitions.Granularity.Name);
        options.Metric = parseResult.GetValueOrDefault<string>(CostManagementOptionDefinitions.Metric.Name);
        options.GroupBy = parseResult.GetValueOrDefault<string[]>(CostManagementOptionDefinitions.GroupBy.Name);
        return options;
    }

    public override async Task<CommandResponse> ExecuteAsync(CommandContext context, ParseResult parseResult, CancellationToken cancellationToken)
    {
        if (!Validate(parseResult.CommandResult, context.Response).IsValid)
        {
            return context.Response;
        }

        var options = BindOptions(parseResult);

        try
        {
            // Get the cost management service from DI
            var costManagementService = context.GetService<ICostManagementService>();

            // Call service operation with required parameters
            var result = await costManagementService.QueryCostsAsync(
                options.Scope,
                options.FromDate,
                options.ToDate,
                options.Granularity,
                options.Metric,
                options.GroupBy,
                options.Subscription!,
                options.Tenant,
                options.RetryPolicy,
                cancellationToken);

            // Set results
            context.Response.Results = ResponseResult.Create(
                new CostQueryCommandResult(result),
                CostManagementJsonContext.Default.CostQueryCommandResult);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error querying costs. Subscription: {Subscription}, From: {From}, To: {To}, Options: {@Options}",
                options.Subscription, options.FromDate, options.ToDate, options);
            HandleException(context, ex);
        }

        return context.Response;
    }

    // Strongly-typed result record
    internal record CostQueryCommandResult(CostQueryResult Result);
}
