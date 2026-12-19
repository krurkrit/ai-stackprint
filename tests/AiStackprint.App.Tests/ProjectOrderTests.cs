// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Ui;

using Xunit;

namespace AiStackprint.App.Tests;

/// <summary>Project folders are listed A to Z by name, whatever order they were added in.</summary>
public sealed class ProjectOrderTests
{
    [Fact]
    public void Projects_are_listed_by_name_case_ignored_then_by_path()
    {
        string[] added = [Path.Combine("work", "web-shop"), Path.Combine("work", "Notes-bot"), Path.Combine("b", "ai-stackprint"), Path.Combine("a", "ai-stackprint") + Path.DirectorySeparatorChar];
        Assert.Equal([added[3], added[2], added[1], added[0]], Ctx.ByName(added));
    }

    [Fact]
    public void A_project_filter_menu_lists_projects_the_same_way_then_no_project()
    {
        string[] values = [ProjectField.None, Path.Combine("work", "web-shop"), Path.Combine("work", "Notes-bot")];
        Assert.Equal([values[2], values[1], ProjectField.None], ProjectField.Order(values));
    }
}
