// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

[Collection("Environment")]
public sealed class ServerDefinitionTests : IDisposable
{
    private readonly string _tmp = Directory.CreateTempSubdirectory("aiserverdef-").FullName;

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("AISP_TEST_KEY", null);
        Directory.Delete(_tmp, true);
    }

    private McpServer Server(string text, string file = "mcp.json")
    {
        var path = Path.Combine(_tmp, file);
        File.WriteAllText(path, text);
        return Assert.Single(McpServers.InFile(path));
    }

    private static string Problem(McpServer s) => Assert.Throws<SaidException>(() => ServerDefinition.Read(s, null)).Said.English;

    [Fact]
    public void The_command_and_its_values_are_read_with_their_variables_filled_in()
    {
        Environment.SetEnvironmentVariable("AISP_TEST_KEY", "abc-secret-1");
        var s = Server("""{ "mcpServers": { "a": { "command": "run", "args": ["--at", "${workspaceFolder}/x", "${AISP_NONE:-plain}"], "env": { "KEY": "${env:AISP_TEST_KEY}", "WHOLE": "$AISP_TEST_KEY", "N": 5 } } } }""") with { Project = _tmp };

        var d = ServerDefinition.Read(s, null);

        Assert.Equal(["run", "--at", _tmp + "/x", "plain"], d.Command);
        Assert.Equal(("abc-secret-1", "abc-secret-1", "5"), (d.Environment["KEY"], d.Environment["WHOLE"], d.Environment["N"]));
        Assert.Equal(_tmp, d.Folder);
        Assert.Equal("the key is •••.", d.Hide("the key is abc-secret-1."));
    }

    [Fact]
    public void A_variable_that_is_not_set_is_named() =>
        Assert.Contains("AISP_NONE, input:key.", Problem(Server("""{ "mcpServers": { "a": { "command": "run", "args": ["${AISP_NONE}"], "env": { "K": "${input:key}", "L": "${AISP_NONE}" } } } }""")), StringComparison.Ordinal);

    [Fact]
    public void A_definition_changed_since_the_scan_is_not_started()
    {
        var s = Server("""{ "mcpServers": { "a": { "command": "run" } } }""");
        File.WriteAllText(s.File, """{ "mcpServers": { "a": { "command": "other" } } }""");

        Assert.Contains("changed since the last scan", Problem(s), StringComparison.Ordinal);
    }

    [Fact]
    public void An_address_has_the_headers_of_its_file()
    {
        Environment.SetEnvironmentVariable("AISP_TEST_KEY", "abc-secret-1");
        var d = ServerDefinition.Read(Server("""{ "mcpServers": { "a": { "type": "sse", "url": "https://mcp.test/x", "headers": { "Authorization": "Bearer ${AISP_TEST_KEY}" } } } }"""), null);
        Assert.Equal(("https://mcp.test/x", "Bearer abc-secret-1", true), (d.Address!.AbsoluteUri, d.Headers["authorization"], d.Stream));
        Assert.Empty(d.Command);

        var codex = ServerDefinition.Read(Server("[mcp_servers.a]\nurl = \"https://mcp.test/x\"\nbearer_token_env_var = \"AISP_TEST_KEY\"\n", "config.toml"), null);
        Assert.Equal("Bearer abc-secret-1", codex.Headers["Authorization"]);

        Assert.Contains("not a web address", Problem(Server("""{ "mcpServers": { "a": { "url": "file:///etc/passwd" } } }""")), StringComparison.Ordinal);
    }

    [Fact]
    public void A_plugins_folder_and_an_argument_after_a_key_flag_are_known()
    {
        var d = ServerDefinition.Read(Server("""{ "mcpServers": { "a": { "command": "${CLAUDE_PLUGIN_ROOT}/run", "args": ["--api-key", "hunter22"] } } }"""), "/plug");

        Assert.Equal("/plug/run", d.Command[0]);
        Assert.Equal("bad key •••", d.Hide("bad key hunter22"));

        d = ServerDefinition.Read(Server("""{ "mcpServers": { "a": { "command": "run", "args": ["--api-key=hunter22", "postgresql://u:passw%30rd@host/db"] } } }"""), null);
        Assert.Equal("•••, ••• and •••", d.Hide("hunter22, passw%30rd and passw0rd"));
    }

    [Fact]
    public void A_variable_missing_from_an_address_is_named()
    {
        Assert.Contains("AISP_NONE", Problem(Server("""{ "mcpServers": { "a": { "url": "${AISP_NONE}" } } }""")), StringComparison.Ordinal);
        Assert.Contains("AISP_NONE", Problem(Server("""{ "mcpServers": { "a": { "command": "run", "cwd": "${AISP_NONE}/x" } } }""")), StringComparison.Ordinal);
    }
}
