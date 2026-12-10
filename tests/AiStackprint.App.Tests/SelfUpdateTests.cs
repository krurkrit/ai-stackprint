// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Xunit;

namespace AiStackprint.App.Tests;

public class SelfUpdateTests
{
    [Fact]
    public void A_copy_run_from_source_cannot_install_itself()
    {
        Assert.False(SelfUpdate.CanInstall);   // no installer put it here: the notice shows only the release page
    }

    [Fact]
    public void It_reads_only_this_projects_releases_on_github()
    {
        Assert.Equal($"https://github.com/{UpdateCheck.Repo}", SelfUpdate.Source);
    }
}
