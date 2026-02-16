using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace AEVC.Core.Services
{
    public class PSResult
    {
        public bool Success { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
    }

    public class PowerShellService
    {
        public Task<PSResult> ExecuteScriptAsync(string script, string? argument = null)
        {
            if (string.IsNullOrWhiteSpace(script)) 
                return Task.FromResult(new PSResult { Success = true });

            return Task.Run(() =>
            {
                var result = new PSResult { Success = true };
                try
                {
                    // If an argument is provided, prepended it as a PS variable
                    string finalScript = script;
                    if (!string.IsNullOrEmpty(argument))
                    {
                        // Clean argument to prevent PS injection (single quotes)
                        string cleanArg = argument.Replace("'", "''");
                        finalScript = $"$arg = '{cleanArg}'; {script}";
                    }

                    // Escape double quotes for the command line
                    string escapedScript = finalScript.Replace("\"", "\\\"");
                    
                    var startInfo = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{escapedScript}\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };

                    using var process = Process.Start(startInfo);
                    if (process != null)
                    {
                        if (!process.WaitForExit(15000)) // 15s timeout
                        {
                             process.Kill();
                             result.Success = false;
                             result.ErrorMessage = "Timeout (15s)";
                             return result;
                        }

                        string error = process.StandardError.ReadToEnd();
                        
                        if (!string.IsNullOrEmpty(error) || process.ExitCode != 0)
                        {
                            result.Success = false;
                            result.ErrorMessage = error;
                            Logger.Log($"[PS] Error executing script: {error}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.ErrorMessage = ex.Message;
                    Logger.Log($"[PS] Exception executing script: {ex.Message}");
                }
                return result;
            });
        }
    }
}
