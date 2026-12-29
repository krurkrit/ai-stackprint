// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The address of a server being tested wants a sign-in. The test ends there: signing in is the app's.</summary>
internal sealed class ServerSignInException : IOException;
