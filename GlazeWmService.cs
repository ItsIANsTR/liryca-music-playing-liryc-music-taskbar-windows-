
using System;
using System.Diagnostics;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace liryc_music.Integration
{
    public class WorkspaceInfo
    {
        public string Name { get; set; } = "";
        public bool IsActive { get; set; }
        public bool IsOccupied { get; set; }
    }
    public class GlazeWmService
    {
        public string GetActiveWorkspaceName()
        {
            try
            {
                using Process process = new();

                process.StartInfo.FileName = "glazewm.exe";
                process.StartInfo.ArgumentList.Add("query");
                process.StartInfo.ArgumentList.Add("workspaces");
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.CreateNoWindow = true;

                process.Start();

                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                using JsonDocument document = JsonDocument.Parse(output);

                JsonElement workspaces = document
                    .RootElement
                    .GetProperty("data")
                    .GetProperty("workspaces");

                foreach (JsonElement workspace in workspaces.EnumerateArray())
                {
                    if (workspace.GetProperty("hasFocus").GetBoolean())
                    {
                        return workspace.GetProperty("name").GetString() ?? "1";
                    }
                }
            }
            catch
            {
                return "1";
            }

            return "1";
        }

        public List<WorkspaceInfo> GetWorkspaces()
        {
            List<WorkspaceInfo> result = new();

            try
            {
                using Process process = new();

                process.StartInfo.FileName = "glazewm.exe";
                process.StartInfo.ArgumentList.Add("query");
                process.StartInfo.ArgumentList.Add("workspaces");
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.CreateNoWindow = true;

                process.Start();

                string output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();

                using JsonDocument document = JsonDocument.Parse(output);

                JsonElement workspaces = document.RootElement
                    .GetProperty("data")
                    .GetProperty("workspaces");

                foreach (JsonElement workspace in workspaces.EnumerateArray())
                {
                    result.Add(new WorkspaceInfo
                    {
                        Name = workspace.GetProperty("name").GetString() ?? "",
                        IsActive = workspace.GetProperty("hasFocus").GetBoolean(),
                        IsOccupied = workspace.GetProperty("children").GetArrayLength() > 0
                    });
                }
            }
            catch
            {
                // Jika query gagal, kembalikan daftar kosong.
            }

            return result;
        }
        public void FocusWorkspace(string workspaceName)
        {
            try
            {
                using Process process = new();

                process.StartInfo.FileName = "glazewm.exe";
                process.StartInfo.ArgumentList.Add("command");
                process.StartInfo.ArgumentList.Add("focus");
                process.StartInfo.ArgumentList.Add("--workspace");
                process.StartInfo.ArgumentList.Add(workspaceName);

                process.StartInfo.UseShellExecute = false;
                process.StartInfo.CreateNoWindow = true;

                process.Start();
                process.WaitForExit();

                System.Diagnostics.Debug.WriteLine(
                    $"GlazeWM exit code: {process.ExitCode}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }
        public async Task ListenWorkspaceChangesAsync(
            Action<string> onWorkspaceChanged,
            CancellationToken cancellationToken)
        {
            using Process process = new();

            process.StartInfo.FileName = "glazewm.exe";
            process.StartInfo.ArgumentList.Add("sub");
            process.StartInfo.ArgumentList.Add("--events");
            process.StartInfo.ArgumentList.Add("workspace_activated");
            process.StartInfo.ArgumentList.Add("workspace_deactivated");

            process.StartInfo.UseShellExecute = false;
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.CreateNoWindow = true;

            process.Start();

            using CancellationTokenRegistration registration =
                cancellationToken.Register(() =>
                {
                    try
                    {
                        if (!process.HasExited)
                            process.Kill();
                    }
                    catch
                    {
                        // Process may already have exited.
                    }
                });

            while (!cancellationToken.IsCancellationRequested)
            {
                string? line = await process.StandardOutput.ReadLineAsync(
                    cancellationToken);

                if (line == null)
                    break;

                string workspaceName = GetActiveWorkspaceName();

                if (!string.IsNullOrWhiteSpace(workspaceName))
                    onWorkspaceChanged(workspaceName);
            }
        }
    }
}
