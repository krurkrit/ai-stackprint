// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One cubic Bézier piece of a smooth line: two control points, then the point it ends at.</summary>
public readonly record struct CurveSegment(double C1X, double C1Y, double C2X, double C2Y, double X, double Y);
