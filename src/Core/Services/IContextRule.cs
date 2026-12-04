// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>An app's rule for what it loads in a folder. To support a new app: add a class and list it in <see cref="ContextBudget.Rules"/>.</summary>
public interface IContextRule
{
    string Id { get; }
    /// <param name="project">The project folder.</param>
    /// <param name="start">Where the session starts (the project folder or one inside it).</param>
    /// <param name="home">The user's home folder.</param>
    ContextReport Read(string project, string start, string home);
}
