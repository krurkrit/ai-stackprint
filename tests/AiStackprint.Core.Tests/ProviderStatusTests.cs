// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class ProviderStatusTests
{
    [Theory]
    [InlineData("""{"status":{"indicator":"none","description":"All Systems Operational"}}""", null)]
    [InlineData("""{"status":{"indicator":"major","description":"Partial System Outage"}}""", "Partial System Outage")]
    [InlineData("""{"other":1}""", null)]
    public void Only_an_indicator_other_than_none_is_an_outage(string json, string? outage) => Assert.Equal(outage, ProviderStatus.Parse(json));
}
