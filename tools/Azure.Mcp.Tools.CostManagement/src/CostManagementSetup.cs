// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using Azure.Mcp.Tools.CostManagement.Commands.Cost;
using Azure.Mcp.Tools.CostManagement.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Mcp.Core.Areas;
using Microsoft.Mcp.Core.Commands;

namespace Azure.Mcp.Tools.CostManagement;

public class CostManagementSetup : IAreaSetup
{
    public string Name => "costmanagement";

    public string Title => "Azure Cost Management";

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ICostManagementService, CostManagementService>();
        services.AddSingleton<CostQueryCommand>();
    }

    public CommandGroup RegisterCommands(IServiceProvider serviceProvider)
    {
        var costManagement = new CommandGroup(Name,
            """
            Azure Cost Management operations – Commands to query and analyze Azure costs and usage data.
            This is a hierarchical MCP command router where sub-commands are routed to MCP servers via the command field
            and arguments are provided in parameters. Use learn=true to discover available sub-commands. Supports querying
            costs at subscription, resource group, or management group scope with various metrics and grouping options for
            cost analysis and optimization scenarios.
            """,
            Title);

        // Create Cost subgroup
        var cost = new CommandGroup("cost", "Cost query operations - Commands for querying Azure cost and usage data.");
        costManagement.AddSubGroup(cost);

        // Register Cost commands
        var costQuery = serviceProvider.GetRequiredService<CostQueryCommand>();
        cost.AddCommand(costQuery.Name, costQuery);

        return costManagement;
    }
}
