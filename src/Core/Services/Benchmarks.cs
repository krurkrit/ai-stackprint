// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One model's benchmark row from Artificial Analysis; a missing value is null. Speed is output tokens per second, first token and cost per task are lower-is-better.</summary>
public sealed record Benchmark(string Slug, string Name, string Creator, double? Intelligence, double? Engineering, double? Finance, double? Legal, double? Strategy, double? Speed, double? FirstToken, double? CostPerTask)
{
    public double? Get(string field) => field switch
    {
        "intelligence" => Intelligence,
        "engineering" => Engineering,
        "finance" => Finance,
        "legal" => Legal,
        "strategy" => Strategy,
        "speed" => Speed,
        "firstToken" => FirstToken,
        "costPerTask" => CostPerTask,
        _ => null
    };
}
