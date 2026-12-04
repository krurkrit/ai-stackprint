// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace AiStackprint.Services;

/// <summary>Reads and writes scan-result.json with code made at build time: no type inspection on the start's path.</summary>
[JsonSerializable(typeof(ScanSnapshot.Stored))]
internal sealed partial class ScanSnapshotJson : JsonSerializerContext;
