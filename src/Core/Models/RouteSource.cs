// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>
/// One setting that says where an app sends its requests (Providers, <see cref="Services.RouteScan"/>): a switch such as
/// <c>CLAUDE_CODE_USE_BEDROCK</c> (shown as <see cref="Label"/>) or a base URL (<see cref="Url"/>: only its host and port are kept).
/// </summary>
public class RouteSource
{
    public string Kind { get; set; } = "env";   // env | json (property paths; a * is any provider) | toml (dotted key; {key} = that key's value) | yaml (top-level keys) | dotenv
    public List<string> Names { get; set; } = [];   // env: variable names; json: property paths such as env.ANTHROPIC_BASE_URL
    public string? Path { get; set; }           // json
    public string? Label { get; set; }          // a switch: what the route is called, e.g. Bedrock
    public bool Url { get; set; }               // the value is a base URL
    public string? Notes { get; set; }
}
