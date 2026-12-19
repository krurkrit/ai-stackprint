// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>
/// One place an app takes its credentials from, from the app's docs (Keys and sign-in, <see cref="Services.KeyScan"/>). Only whether something is set
/// there is read, never the value.
/// </summary>
public class KeySource
{
    public string How { get; set; } = "key";            // subscription | key | cloud | store (kept by the app or a keychain: named, never opened)
    public string Label { get; set; } = "API key";      // what the row says: Claude subscription, API key, Bedrock (AWS)
    public string Kind { get; set; } = "env";           // env | file (exists) | json (property paths) | dotenv | yaml (top-level keys) | store
    public List<string> Names { get; set; } = [];       // env: variable names; json: property paths such as env.ANTHROPIC_API_KEY; dotenv, yaml: names
    public string? Path { get; set; }                   // file, json, dotenv, yaml
    public bool Secret { get; set; } = true;            // a value that is a key: in a file the user wrote, it is "Plain text"; false for a helper command or a flag
    public string? Os { get; set; }
    public string? Missing { get; set; }                // said when nothing is found, e.g. that it may be in the OS credential store
    public string? Overrides { get; set; }              // when set beside a sign-in: which one the app uses, from its docs
    public string? Notes { get; set; }
}
