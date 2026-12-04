// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;

namespace AiStackprint.Services;

/// <summary>An HTTP reply that is not a success; 401/403 mean the saved sign-in is no longer accepted.</summary>
public class LimitHttpException(HttpStatusCode code, TimeSpan? retryAfter) : HttpRequestException($"The provider answered {(int)code} {code}.", null, code)
{
    public TimeSpan? RetryAfter { get; } = retryAfter;
}
