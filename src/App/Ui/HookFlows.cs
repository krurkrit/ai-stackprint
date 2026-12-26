// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Ui;

/// <summary>The hook event diagrams of the apps that have hooks, from each app's own documentation (checked Nov 2026).</summary>
internal static class HookFlows
{
    private const string Unordered = "hookFlow.documentationListsThese";

    private static FlowStep S(string hint, params string[] events) => new(events, hint);

    private static readonly HookFlowDef[] _defs =
    [
        new("Claude Code", ["claude-code"],
        [
            S("hookFlow.sessionBeginsResumes", "SessionStart"),
            new FlowBox("hookFlow.eachTurn", true, true,
                S("hookFlow.sendPrompt", "UserPromptSubmit"),
                new FlowBox("hookFlow.agenticLoopOnce", false, false,
                    S("hookFlow.beforeToolRuns", "PreToolUse"),
                    S("hookFlow.permissionDialogWould", "PermissionRequest"),
                    new FlowTool(),
                    S("hookFlow.toolRanFailed", "PostToolUse", "PostToolUseFailure"),
                    S("hookFlow.everyParallelCall", "PostToolBatch"),
                    S("hookFlow.subAgentStarts", "SubagentStart", "SubagentStop"),
                    S("hookFlow.taskMadeFinished", "TaskCreated", "TaskCompleted")),
                S("hookFlow.agentFinishesAnswer", "Stop", "StopFailure")),
            S("hookFlow.teammateIdlesContext", "TeammateIdle", "PreCompact", "PostCompact"),
            S("hookFlow.sessionCloses", "SessionEnd")
        ],
        [
            ("Setup", "hookFlow.optStart"), ("UserPromptExpansion", "hookFlow.slashCommandExpands"), ("PermissionDenied", "hookFlow.autoModeDenied"),
            ("Elicitation", "hookFlow.mcpServerAsks"), ("ElicitationResult", "hookFlow.answered"), ("Notification", "hookFlow.async"), ("ConfigChange", "hookFlow.async"),
            ("PreModelSwitch", "hookFlow.sequential"), ("PostModelSwitch", "hookFlow.async"), ("WorktreeCreate", "hookFlow.isolation"), ("WorktreeRemove", "hookFlow.teardown"),
            ("CwdChanged", "hookFlow.folderChanged"), ("FileChanged", "hookFlow.watchedFileChanged"), ("DirectoryAdded", "hookFlow.folderAdded"),
            ("InstructionsLoaded", "hookFlow.async"), ("MessageDisplay", "hookFlow.display")
        ]),

        new("Gemini CLI", ["gemini-cli"],
        [
            S("hookFlow.startupResumeClear", "SessionStart"),
            new FlowBox("hookFlow.eachTurn", true, true,
                S("hookFlow.afterSubmitPrompt", "BeforeAgent"),
                new FlowBox("hookFlow.perModelCall", false, false,
                    S("hookFlow.beforeRequestCan", "BeforeModel"),
                    S("hookFlow.beforeModelPicks", "BeforeToolSelection"),
                    S("hookFlow.afterEachResponse", "AfterModel")),
                new FlowBox("hookFlow.perToolCall", false, false,
                    S("hookFlow.beforeToolRunsCan", "BeforeTool"),
                    new FlowTool(),
                    S("hookFlow.afterRanCan", "AfterTool")),
                S("hookFlow.finalResponseCan", "AfterAgent")),
            S("hookFlow.exitClearBest", "SessionEnd")
        ],
        [("PreCompress", "hookFlow.beforeHistorySummarized"), ("Notification", "hookFlow.systemAlertE")], Unordered),

        new("Cursor", ["cursor"],
        [
            S("hookFlow.conversationBegins", "sessionStart"),
            new FlowBox("hookFlow.eachTurn", true, true,
                S("hookFlow.beforePromptSent", "beforeSubmitPrompt"),
                new FlowBox("hookFlow.agenticLoop", false, false,
                    S("hookFlow.beforeAnyTool", "preToolUse"),
                    S("hookFlow.beforeAfterShell", "beforeShellExecution", "afterShellExecution"),
                    S("hookFlow.beforeAfterMcp", "beforeMCPExecution", "afterMCPExecution"),
                    S("hookFlow.beforeAgentReads", "beforeReadFile"),
                    new FlowTool(),
                    S("hookFlow.afterAgentEdits", "afterFileEdit"),
                    S("hookFlow.afterToolCall", "postToolUse", "postToolUseFailure"),
                    S("hookFlow.subAgentStarts", "subagentStart", "subagentStop"),
                    S("hookFlow.afterEachThought", "afterAgentThought", "afterAgentResponse")),
                S("hookFlow.agentLoopEnds", "stop")),
            S("hookFlow.conversationEnds", "sessionEnd")
        ],
        [
            ("preCompact", "hookFlow.beforeContextCompacted"), ("workspaceOpen", "hookFlow.workspaceOpensFolders"),
            ("beforeTabFileRead", "hookFlow.tabInlineCompletion"), ("afterTabFileEdit", "hookFlow.tabEditedFile")
        ], Unordered),

        new("Copilot", ["github-copilot"],
        [
            S("hookFlow.sessionBeginsResumes", "sessionStart"),
            new FlowBox("hookFlow.eachTurn", true, true,
                S("hookFlow.submitPrompt", "userPromptSubmitted"),
                S("hookFlow.promptTransformedModel", "userPromptTransformed"),
                new FlowBox("hookFlow.agenticLoop", false, false,
                    S("hookFlow.beforeEachTool", "preToolUse"),
                    S("hookFlow.beforePermissionCheck", "permissionRequest"),
                    new FlowTool(),
                    S("hookFlow.afterToolWhen", "postToolUse", "postToolUseFailure"),
                    S("hookFlow.subAgentStartsStops", "subagentStart", "subagentStop")),
                S("hookFlow.mainAgentFinishes", "agentStop")),
            S("hookFlow.sessionEnds", "sessionEnd")
        ],
        [("errorOccurred", "hookFlow.errorOccurs"), ("notification", "hookFlow.systemNotificationCli"), ("preCompact", "hookFlow.beforeContextCompacted")], Unordered),

        new("Antigravity", ["antigravity-cli", "antigravity"],
        [
            S("hookFlow.newSessionStarts", "SessionStart"),
            new FlowBox("hookFlow.agentLoop", true, false,
                S("hookFlow.beforeEachModel", "PreInvocation"),
                S("hookFlow.beforeToolRunsCanAllow", "PreToolUse"),
                new FlowTool(),
                S("hookFlow.afterToolCompletes", "PostToolUse"),
                S("hookFlow.afterEachModel", "PostInvocation")),
            S("hookFlow.loopEndsCan", "Stop")
        ], [], Unordered),

        new("Kiro", ["kiro"],
        [
            S("hookFlow.newChatSession", "SessionStart"),
            new FlowBox("hookFlow.eachTurn", true, true,
                S("hookFlow.submitPromptIde", "PromptSubmit"),
                new FlowBox("hookFlow.agenticLoop", false, false,
                    S("hookFlow.beforeToolCall", "PreToolUse"),
                    S("hookFlow.beforePermissionPrompt", "PermissionRequest"),
                    new FlowTool(),
                    S("hookFlow.afterToolCall2", "PostToolUse"),
                    S("hookFlow.specTaskBegins", "PreTaskExecution", "PostTaskExecution")),
                S("hookFlow.agentFinishesTurn", "AgentStop")),
            S("hookFlow.sessionTornDown", "SessionEnd")
        ],
        [
            ("PreCompact", "hookFlow.beforeCompactionCan"), ("PostCompact", "hookFlow.afterCompaction"),
            ("FileCreate", "hookFlow.agentCreatesFile"), ("FileSave", "hookFlow.agentSavesFile"), ("FileDelete", "hookFlow.agentDeletesFile"),
            ("AgentSpawn", "hookFlow.olderNameSession"), ("Manual", "hookFlow.onDemand")
        ], Unordered)
    ];

    /// <summary>Every app's flow, by app name A-Z (the order of the picker).</summary>
    public static readonly HookFlowDef[] All = [.. _defs.OrderBy(f => f.Label, StringComparer.OrdinalIgnoreCase)];   // after _defs: static fields start in the order written
}
