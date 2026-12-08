// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class ModelCompareDefaultsTests
{
    [Fact]
    public void The_newest_opus_and_sol_are_compared_by_default() => Assert.Equal(["claude-opus-5-5", "gpt-6.2-sol"],
        ModelCompare.Defaults(["claude-opus-5", "claude-opus-4-8", "claude-opus-5-5", "claude-opus-4-20250514", "gpt-6-sol", "gpt-6.2-sol", "gpt-6.1-sol-healthcare", "gpt-5.6-sol"]));

    [Fact]
    public void A_family_with_no_model_is_left_out() => Assert.Equal(["gpt-6-sol"], ModelCompare.Defaults(["gpt-6-sol", "other"]));
}
