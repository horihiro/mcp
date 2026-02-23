// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Mcp.Tools.CostManagement.Commands.Cost;
using Azure.Mcp.Tools.CostManagement.Models;

namespace Azure.Mcp.Tools.CostManagement.Commands;

[JsonSerializable(typeof(CostQueryCommand.CostQueryCommandResult))]
[JsonSerializable(typeof(CostItem))]
[JsonSerializable(typeof(List<CostItem>))]
[JsonSerializable(typeof(JsonElement))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault)]
internal sealed partial class CostManagementJsonContext : JsonSerializerContext
{
}

