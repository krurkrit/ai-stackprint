// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// One page (or the start) in a performance run: how long building it took on the UI thread, how long until every loading icon was gone,
/// the CPU time the process used meanwhile, and the memory after it.
/// </summary>
public sealed record PerfRow(DateTime At, string Version, string Page, long BuildMs, long ReadyMs, long CpuMs, double HeapMb, double WorkingSetMb);
