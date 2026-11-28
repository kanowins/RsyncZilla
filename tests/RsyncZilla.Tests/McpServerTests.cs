using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using RsyncZilla.Models;
using RsyncZilla.Services;
using RsyncZilla.ViewModels;
using Xunit;

namespace RsyncZilla.Tests
{
    public class McpServerTests
    {
        [Fact]
        public void NewSessionAndTerminalTab_ShouldDefaultToAiOff()
        {
            var vm = new MainViewModel();
            Assert.Equal(AiPermissionLevel.Off, vm.ActiveSession.AiPermission);
            Assert.True(vm.ActiveSession.IsAiOff);
            Assert.Equal("🔒 AI: Off", vm.ActiveSession.AiPermissionBadgeText);

            var termTab = vm.OpenTerminalTab("prod.example.com", 22, "root", "secret", "/var/www");
            Assert.Equal(AiPermissionLevel.Off, termTab.AiPermission);
            Assert.True(termTab.IsAiOff);
        }

        [Fact]
        public void CycleAiPermissionCommand_ShouldCycleThroughThreeModesAndResetOnDisconnect()
        {
            var session = new RemoteSessionViewModel();
            Assert.Equal(AiPermissionLevel.Off, session.AiPermission);

            session.CycleAiPermissionCommand.Execute(null);
            Assert.Equal(AiPermissionLevel.ReadAndConfirm, session.AiPermission);
            Assert.True(session.IsAiReadAndConfirm);
            Assert.Equal("🛡️ AI: Confirm", session.AiPermissionBadgeText);

            session.CycleAiPermissionCommand.Execute(null);
            Assert.Equal(AiPermissionLevel.Auto, session.AiPermission);
            Assert.True(session.IsAiAuto);
            Assert.Equal("⚡ AI: Auto", session.AiPermissionBadgeText);

            session.CycleAiPermissionCommand.Execute(null);
            Assert.Equal(AiPermissionLevel.Off, session.AiPermission);
            Assert.True(session.IsAiOff);

            // Disconnect always resets permission back to Off
            session.AiPermission = AiPermissionLevel.Auto;
            session.Disconnect();
            Assert.Equal(AiPermissionLevel.Off, session.AiPermission);
        }

        [Fact]
        public async Task McpServer_InitializeAndToolsList_ShouldReturnStandardMcpSchema()
        {
            var vm = new MainViewModel();
            var initResp = await vm.McpServer.HandleJsonRpcMessageAsync("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{}}""");
            Assert.NotNull(initResp);

            var initJson = JsonNode.Parse(initResp!) as JsonObject;
            Assert.NotNull(initJson);
            Assert.Equal("2.0", initJson!["jsonrpc"]?.GetValue<string>());
            Assert.Equal("2024-11-05", initJson["result"]?["protocolVersion"]?.GetValue<string>());

            var toolsResp = await vm.McpServer.HandleJsonRpcMessageAsync("""{"jsonrpc":"2.0","id":2,"method":"tools/list","params":{}}""");
            Assert.NotNull(toolsResp);

            var toolsJson = JsonNode.Parse(toolsResp!) as JsonObject;
            var toolsArray = toolsJson?["result"]?["tools"] as JsonArray;
            Assert.True(toolsArray != null, $"toolsResp was: {toolsResp}");
            Assert.Equal(9, toolsArray!.Count);
        }

        [Fact]
        public async Task McpServer_ExecuteCommand_WhenTabIsOff_ShouldBlockAccess()
        {
            var vm = new MainViewModel();
            var tab = vm.OpenTerminalTab("srv.example.com", 22, "debian", "pwd", "/home/debian");
            tab.TerminalSession = new SshTerminalSession("srv.example.com", 22, "debian", "pwd")
            {
                CustomCommandExecutor = (cmd, timeout, ct) => Task.FromResult((true, (int?)0, "ok", (string?)"/home/debian"))
            };

            // Default is Off
            Assert.Equal(AiPermissionLevel.Off, tab.AiPermission);

            var req = """
            {
              "jsonrpc": "2.0",
              "id": 10,
              "method": "tools/call",
              "params": {
                "name": "execute_terminal_command",
                "arguments": { "command": "whoami" }
              }
            }
            """;

            var resp = await vm.McpServer.HandleJsonRpcMessageAsync(req);
            var json = JsonNode.Parse(resp!) as JsonObject;
            var isError = json?["result"]?["isError"]?.GetValue<bool>() ?? false;
            var text = json?["result"]?["content"]?[0]?["text"]?.GetValue<string>() ?? "";

            Assert.True(isError);
            Assert.Contains("AI: Off", text);
        }

        [Fact]
        public async Task McpServer_ExecuteCommand_InAutoMode_ShouldExecuteDirectlyAndEchoToTerminal()
        {
            var vm = new MainViewModel();
            var tab = vm.OpenTerminalTab("srv.example.com", 22, "debian", "pwd", "/home/debian");
            var terminalOutputs = new List<string>();
            string? detectedPwd = null;

            var termSession = new SshTerminalSession("srv.example.com", 22, "debian", "pwd")
            {
                CustomCommandExecutor = (cmd, timeout, ct) =>
                    Task.FromResult((true, (int?)0, "nginx is running", (string?)"/etc/nginx"))
            };
            termSession.OutputReceived += text => terminalOutputs.Add(text);
            termSession.WorkingDirectoryDetected += pwd => detectedPwd = pwd;
            tab.TerminalSession = termSession;
            tab.AiPermission = AiPermissionLevel.Auto;

            var req = """
            {
              "jsonrpc": "2.0",
              "id": 11,
              "method": "tools/call",
              "params": {
                "name": "execute_terminal_command",
                "arguments": { "command": "systemctl status nginx" }
              }
            }
            """;

            var resp = await vm.McpServer.HandleJsonRpcMessageAsync(req);
            var json = JsonNode.Parse(resp!) as JsonObject;
            var isError = json?["result"]?["isError"]?.GetValue<bool>() ?? true;
            var text = json?["result"]?["content"]?[0]?["text"]?.GetValue<string>() ?? "";

            Assert.False(isError);
            Assert.Contains("Exit Code: 0", text);
            Assert.Contains("nginx is running", text);
            Assert.Equal("/etc/nginx", detectedPwd);

            // Verify the command and output were visibly echoed into the terminal tab
            Assert.Contains(terminalOutputs, o => o.Contains("systemctl status nginx"));
            Assert.Contains(terminalOutputs, o => o.Contains("nginx is running"));
        }

        [Fact]
        public async Task McpServer_ExecuteCommand_InReadAndConfirmMode_ShouldAwaitUserApprovalOrRejection()
        {
            var vm = new MainViewModel();
            var tab = vm.OpenTerminalTab("srv.example.com", 22, "debian", "pwd", "/home/debian");
            bool executed = false;

            tab.TerminalSession = new SshTerminalSession("srv.example.com", 22, "debian", "pwd")
            {
                CustomCommandExecutor = (cmd, timeout, ct) =>
                {
                    executed = true;
                    return Task.FromResult((true, (int?)0, "restarted", (string?)"/home/debian"));
                }
            };
            tab.AiPermission = AiPermissionLevel.ReadAndConfirm;

            var req = """
            {
              "jsonrpc": "2.0",
              "id": 12,
              "method": "tools/call",
              "params": {
                "name": "execute_terminal_command",
                "arguments": { "command": "sudo systemctl restart nginx" }
              }
            }
            """;

            // 1. Test Rejection
            var callTask1 = vm.McpServer.HandleJsonRpcMessageAsync(req);
            await Task.Delay(50);

            Assert.True(tab.HasPendingAiConfirmation);
            Assert.Contains("sudo systemctl restart nginx", tab.PendingAiCommandPreview);
            Assert.False(executed);

            tab.RejectAiActionCommand.Execute(null);
            var resp1 = await callTask1;
            var json1 = JsonNode.Parse(resp1!) as JsonObject;
            Assert.True(json1?["result"]?["isError"]?.GetValue<bool>());
            Assert.False(executed);
            Assert.False(tab.HasPendingAiConfirmation);

            // 2. Test Approval
            var callTask2 = vm.McpServer.HandleJsonRpcMessageAsync(req);
            await Task.Delay(50);

            Assert.True(tab.HasPendingAiConfirmation);
            tab.ApproveAiActionCommand.Execute(null);

            var resp2 = await callTask2;
            var json2 = JsonNode.Parse(resp2!) as JsonObject;
            Assert.False(json2?["result"]?["isError"]?.GetValue<bool>());
            Assert.True(executed);
            Assert.False(tab.HasPendingAiConfirmation);
        }

        [Fact]
        public async Task McpServer_ReadTerminalOutput_ShouldWorkWithoutConfirmationInReadAndConfirmMode()
        {
            var vm = new MainViewModel();
            var tab = vm.OpenTerminalTab("srv.example.com", 22, "debian", "pwd", "/var/log");
            var termSession = new SshTerminalSession("srv.example.com", 22, "debian", "pwd")
            {
                CustomCommandExecutor = (cmd, timeout, ct) => Task.FromResult((true, (int?)0, "", (string?)null))
            };
            termSession.AppendToScreenBuffer("line 1: server started\r\nline 2: listening on port 8080\r\n");
            tab.TerminalSession = termSession;
            tab.AiPermission = AiPermissionLevel.ReadAndConfirm;

            var req = """
            {
              "jsonrpc": "2.0",
              "id": 13,
              "method": "tools/call",
              "params": {
                "name": "read_terminal_output",
                "arguments": { "max_lines": 10 }
              }
            }
            """;

            var resp = await vm.McpServer.HandleJsonRpcMessageAsync(req);
            var json = JsonNode.Parse(resp!) as JsonObject;
            var isError = json?["result"]?["isError"]?.GetValue<bool>() ?? true;
            var text = json?["result"]?["content"]?[0]?["text"]?.GetValue<string>() ?? "";

            Assert.False(isError);
            Assert.Contains("listening on port 8080", text);
        }

        [Fact]
        public void SshTerminalSession_SentinelMarkerFiltering_ShouldHideInternalMarkersFromDisplay()
        {
            var raw = "ls -la; printf \"\\n__RZ_DONE_a1b2c3d4_%d_%s__\\n\" \"$?\" \"$(pwd)\"\r\ntotal 8\r\ndrwxr-xr-x 2 root root 4096 Nov 13 .\r\n\n__RZ_DONE_a1b2c3d4_0_/var/www__\n";
            var display = SshTerminalSession.CleanInternalMcpMarkersForDisplay(raw);

            Assert.DoesNotContain("__RZ_DONE_", display);
            Assert.DoesNotContain("printf", display);
            Assert.Contains("total 8", display);

            var regex = new Regex(@"__RZ_DONE_a1b2c3d4_(-?\d+)_([^\r\n]*?)__");
            var cleanOut = SshTerminalSession.ExtractCleanCommandOutput(raw, "ls -la", regex);
            Assert.DoesNotContain("__RZ_DONE_", cleanOut);
            Assert.Contains("total 8", cleanOut);
        }

        [Fact]
        public async Task McpServer_NamedPipeTransport_ShouldHandleClientRequestsEndToEnd()
        {
            var pipeName = $"RsyncZilla_TestPipe_{Guid.NewGuid():N}";
            var session = new RemoteSessionViewModel
            {
                IsTerminalTab = true,
                Host = "node1.internal",
                Username = "ubuntu",
                AiPermission = AiPermissionLevel.Auto
            };

            using var server = new McpServerService(
                () => new[] { session },
                () => session,
                pipeName: pipeName,
                tcpPort: -1);

            server.Start();
            try
            {
                using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
                await client.ConnectAsync(2000);

                var utf8 = new UTF8Encoding(false);
                using var writer = new StreamWriter(client, utf8, 4096, leaveOpen: true) { AutoFlush = true };
                using var reader = new StreamReader(client, utf8, false, 4096, leaveOpen: true);

                await writer.WriteLineAsync("""{"jsonrpc":"2.0","id":99,"method":"tools/call","params":{"name":"list_terminal_sessions","arguments":{}}}""");
                var responseLine = await reader.ReadLineAsync();

                Assert.NotNull(responseLine);
                Assert.Contains("ubuntu@node1.internal", responseLine);
                Assert.Contains("Auto", responseLine);
            }
            finally
            {
                server.Stop();
            }
        }

        [Fact]
        public async Task McpServer_TcpLoopbackTransport_ShouldHandleSandboxedClientRequests()
        {
            var pipeName = $"RsyncZilla_TestPipe_{Guid.NewGuid():N}";
            var session = new RemoteSessionViewModel
            {
                IsTerminalTab = true,
                McpName = "MCP1",
                Host = "sandbox.internal",
                Username = "debian",
                AiPermission = AiPermissionLevel.Auto
            };

            using var server = new McpServerService(
                () => new[] { session },
                () => session,
                pipeName: pipeName,
                tcpPort: 0);

            server.Start();
            try
            {
                using var tcpClient = new System.Net.Sockets.TcpClient();
                await tcpClient.ConnectAsync("127.0.0.1", server.TcpPort);

                var utf8 = new UTF8Encoding(false);
                await using var stream = tcpClient.GetStream();
                using var writer = new StreamWriter(stream, utf8, 4096, leaveOpen: true) { AutoFlush = true };
                using var reader = new StreamReader(stream, utf8, false, 4096, leaveOpen: true);

                await writer.WriteLineAsync("""{"jsonrpc":"2.0","id":100,"method":"tools/call","params":{"name":"list_terminal_sessions","arguments":{}}}""");
                var responseLine = await reader.ReadLineAsync();

                Assert.NotNull(responseLine);
                Assert.Contains("debian@sandbox.internal", responseLine);
                Assert.Contains("MCP1", responseLine);
            }
            finally
            {
                server.Stop();
            }
        }

        [Fact]
        public async Task McpServer_MultipleTabs_CanTargetSpecificTabByMcpName()
        {
            var vm = new MainViewModel();
            var tab1 = vm.OpenTerminalTab("srv1.example.com", 22, "root", "pwd", "/srv1");
            var tab2 = vm.OpenTerminalTab("srv2.example.com", 22, "root", "pwd", "/srv2");

            Assert.Equal("MCP1", tab1.McpName);
            Assert.Equal("MCP2", tab2.McpName);

            tab1.AiPermission = AiPermissionLevel.Auto;
            tab2.AiPermission = AiPermissionLevel.Auto;

            tab1.TerminalSession = new SshTerminalSession("srv1.example.com", 22, "root", "pwd")
            {
                CustomCommandExecutor = (cmd, timeout, ct) => Task.FromResult((true, (int?)0, $"from_tab1:{cmd}", (string?)"/srv1"))
            };
            tab2.TerminalSession = new SshTerminalSession("srv2.example.com", 22, "root", "pwd")
            {
                CustomCommandExecutor = (cmd, timeout, ct) => Task.FromResult((true, (int?)0, $"from_tab2:{cmd}", (string?)"/srv2"))
            };

            // Target MCP1 explicitly even though tab2 is currently active
            var resp1 = await vm.McpServer.HandleJsonRpcMessageAsync(
                """{"jsonrpc":"2.0","id":10,"method":"tools/call","params":{"name":"execute_terminal_command","arguments":{"command":"hostname","session_id":"MCP1"}}}""");
            Assert.Contains("from_tab1:hostname", resp1);

            // Target MCP2 using lowercase or number
            var resp2 = await vm.McpServer.HandleJsonRpcMessageAsync(
                """{"jsonrpc":"2.0","id":11,"method":"tools/call","params":{"name":"execute_terminal_command","arguments":{"command":"hostname","session_id":"mcp2"}}}""");
            Assert.Contains("from_tab2:hostname", resp2);
        }

        [Fact]
        public void SshTerminalSession_WriteAiNotice_ShouldPreserveAndRedrawShellPrompt()
        {
            Assert.True(SshTerminalSession.IsLikelyShellPrompt("root@ns3135789:/home/debian/oculus# "));
            Assert.True(SshTerminalSession.IsLikelyShellPrompt("\x1b]0;root@ns3135789: /home/debian/oculus\x07\x1b[01;32mroot@ns3135789\x1b[00m:\x1b[01;34m/home/debian/oculus\x1b[00m# "));
            Assert.False(SshTerminalSession.IsLikelyShellPrompt("[🤖 AI MCP1] $ ls"));
            Assert.False(SshTerminalSession.IsLikelyShellPrompt("total 48"));

            using var session = new SshTerminalSession("ns3135789", 22, "root", "pwd") { McpLabel = "MCP1" };
            var received = new List<string>();
            session.OutputReceived += text => received.Add(text);

            // Simulate Debian prompt arriving from SSH shell
            session.UpdatePromptTracking("\x1b]0;root@ns3135789: /home/debian/oculus\x07\x1b[01;32mroot@ns3135789\x1b[00m:\x1b[01;34m/home/debian/oculus\x1b[00m# ");

            // Write an AI notice (e.g. from read_remote_file or MCP config copy)
            session.WriteAiNoticeToTerminal("📄 Reading remote file: /home/debian/oculus/app.js");

            Assert.Single(received);
            Assert.StartsWith("\r\x1b[2K", received[0]);
            Assert.Contains("[🤖 AI MCP1]", received[0]);
            Assert.EndsWith("\x1b[01;32mroot@ns3135789\x1b[00m:\x1b[01;34m/home/debian/oculus\x1b[00m# ", received[0]);
        }

        [Fact]
        public async Task McpServer_UploadAndDownloadViaRsync_ShouldTransferBinaryFilesAndRespectPermissions()
        {
            var vm = new MainViewModel();
            var tab = vm.OpenTerminalTab("srv.example.com", 2222, "deploy", "secret", "/var/www/app");
            tab.AiPermission = AiPermissionLevel.Auto;

            // Verify tools/list exposes both rsync transfer tools
            var listResp = await vm.McpServer.HandleJsonRpcMessageAsync(
                """{"jsonrpc":"2.0","id":100,"method":"tools/list","params":{}}""");
            Assert.Contains("upload_to_remote", listResp);
            Assert.Contains("download_from_remote", listResp);

            var tempDir = Path.Combine(Path.GetTempPath(), "RsyncZillaMcpTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            var localBinaryFile = Path.Combine(tempDir, "firmware.bin");
            var downloadDir = Path.Combine(tempDir, "downloads");
            var binaryPayload = new byte[] { 0x00, 0x89, 0x50, 0x4E, 0x47, 0xFF, 0xFE, 0x01 };
            await File.WriteAllBytesAsync(localBinaryFile, binaryPayload);

            try
            {
                TransferTask? capturedTask = null;
                ConnectionProfile? capturedProfile = null;
                vm.McpServer.CustomRsyncExecutor = (task, profile, action, ct) =>
                {
                    capturedTask = task;
                    capturedProfile = profile;
                    task.Status = TransferStatus.Completed;
                    return Task.FromResult(true);
                };

                // 1. Upload binary file in Auto mode
                var escapedLocal = localBinaryFile.Replace("\\", "\\\\");
                var uploadResp = await vm.McpServer.HandleJsonRpcMessageAsync(
                    $$"""{"jsonrpc":"2.0","id":101,"method":"tools/call","params":{"name":"upload_to_remote","arguments":{"local_path":"{{escapedLocal}}","remote_dir":"releases"} } }""");

                Assert.NotNull(capturedTask);
                Assert.NotNull(capturedProfile);
                Assert.Equal(TransferDirection.Upload, capturedTask!.Direction);
                Assert.Equal(localBinaryFile, capturedTask.SourcePath);
                Assert.Equal("/var/www/app/releases", capturedTask.DestinationPath);
                Assert.Equal(binaryPayload.Length, capturedTask.TotalBytes);
                Assert.False(capturedTask.IsDirectory);
                Assert.Equal("srv.example.com", capturedProfile!.Host);
                Assert.Equal(2222, capturedProfile.Port);
                Assert.Contains("Upload via rsync over SSH", uploadResp);
                Assert.Contains("/var/www/app/releases/firmware.bin", uploadResp);

                // 2. Download binary file in Auto mode (creates missing local_dir automatically)
                capturedTask = null;
                var escapedDownloadDir = downloadDir.Replace("\\", "\\\\");
                var downloadResp = await vm.McpServer.HandleJsonRpcMessageAsync(
                    $$"""{"jsonrpc":"2.0","id":102,"method":"tools/call","params":{"name":"download_from_remote","arguments":{"remote_path":"backups/db.tar.gz","local_dir":"{{escapedDownloadDir}}"} } }""");

                Assert.NotNull(capturedTask);
                Assert.Equal(TransferDirection.Download, capturedTask!.Direction);
                Assert.Equal("/var/www/app/backups/db.tar.gz", capturedTask.SourcePath);
                Assert.Equal(downloadDir, capturedTask.DestinationPath);
                Assert.True(Directory.Exists(downloadDir));
                Assert.Contains("Download via rsync over SSH", downloadResp);

                // 3. ReadAndConfirm mode should prompt and reject when denied
                tab.AiPermission = AiPermissionLevel.ReadAndConfirm;
                capturedTask = null;
                var pendingUpload = vm.McpServer.HandleJsonRpcMessageAsync(
                    $$"""{"jsonrpc":"2.0","id":103,"method":"tools/call","params":{"name":"upload_to_remote","arguments":{"local_path":"{{escapedLocal}}"} } }""");

                for (int i = 0; i < 40 && !tab.HasPendingAiConfirmation; i++)
                {
                    await Task.Delay(25);
                }
                Assert.True(tab.HasPendingAiConfirmation);
                tab.RejectAiActionCommand.Execute(null);

                var rejectedResp = await pendingUpload;
                Assert.Null(capturedTask);
                Assert.Contains("Upload rejected by user", rejectedResp);

                // 4. Non-existent local_path should return an error cleanly
                tab.AiPermission = AiPermissionLevel.Auto;
                var missingResp = await vm.McpServer.HandleJsonRpcMessageAsync(
                    """{"jsonrpc":"2.0","id":104,"method":"tools/call","params":{"name":"upload_to_remote","arguments":{"local_path":"C:\\nonexistent_rsynczilla_file_12345.bin"}}}""");
                Assert.Contains("Local path does not exist", missingResp);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }
    }
}
