// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

public enum LimitState { Off, Ok, NoSignIn, Expired, SignInAgain, RateLimited, Offline, Error }
