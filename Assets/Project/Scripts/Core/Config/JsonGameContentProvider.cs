using System;
using System.IO;
using UnityEngine;

namespace Project.LarpCore
{
    public class JsonGameContentProvider : IGameContentProvider
    {
        public const string RelativeConfigPath = "Config/game_content.json";

        private readonly string _overrideFullPath;

        public JsonGameContentProvider(string overrideFullPath = null)
        {
            _overrideFullPath = overrideFullPath;
        }

        public string GetConfigPath()
        {
            return string.IsNullOrWhiteSpace(_overrideFullPath)
                ? Path.Combine(Application.streamingAssetsPath, RelativeConfigPath)
                : _overrideFullPath;
        }

        public GameContentLoadResult LoadContent()
        {
            string fullPath = GetConfigPath();
            var report = new ContentValidationReport
            {
                SourcePath = fullPath,
                LoadedFromExternalFile = false,
                UsedFallback = false
            };

            GameContentConfig parsed = null;

            try
            {
                if (File.Exists(fullPath))
                {
                    string json = File.ReadAllText(fullPath);
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        report.Errors.Add($"Config file '{fullPath}' is empty.");
                    }
                    else
                    {
                        parsed = JsonUtility.FromJson<GameContentConfig>(json);
                        if (parsed == null)
                        {
                            report.Errors.Add("JsonUtility.FromJson returned null.");
                        }
                        else
                        {
                            report.LoadedFromExternalFile = true;
                        }
                    }
                }
                else
                {
                    report.Warnings.Add($"External config not found at '{fullPath}' -> using built-in default content.");
                }
            }
            catch (Exception ex)
            {
                report.Errors.Add($"Failed to parse JSON config: {ex.Message}");
                parsed = null;
            }

            if (parsed != null)
            {
                var validated = GameContentValidator.ValidateAndBuild(parsed, report);
                if (validated.Servers.Count > 0)
                {
                    LogReport(report);
                    return validated;
                }

                report.Errors.Add("External config contained 0 valid servers after validation -> activating safe fallback.");
            }

                  report.UsedFallback = true;
            var fallbackRaw = Day1Content.CreateDefaultConfig();
            var fallbackResult = GameContentValidator.ValidateAndBuild(fallbackRaw, report);
            LogReport(report);
            return fallbackResult;
        }

        private static void LogReport(ContentValidationReport report)
        {
            if (report.Errors.Count > 0)
            {
                Debug.LogWarning($"[L.A.R.P. Config] Loaded with {report.Errors.Count} error(s) and {report.Warnings.Count} warning(s). Fallback={report.UsedFallback}\n{report.BuildLogText()}");
            }
            else if (report.Warnings.Count > 0)
            {
                Debug.LogWarning($"[L.A.R.P. Config] Config '{report.ConfigName}' sanitized ({report.Warnings.Count} warnings):\n{report.BuildLogText()}");
            }
            else
            {
                Debug.Log($"[L.A.R.P. Config] Loaded '{report.ConfigName}' cleanly (Servers={report.AcceptedServers}, Pages={report.AcceptedPages}, Jobs={report.AcceptedJobs}).");
            }
        }
    }
}
