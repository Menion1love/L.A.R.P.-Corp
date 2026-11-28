#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using Project.LarpCore;

namespace Project.EditorTools
{
    public static class LarpConfigToolsEditor
    {
        private static string ConfigDir => Path.Combine(Application.streamingAssetsPath, "Config");
        private static string ActivePath => Path.Combine(ConfigDir, "game_content.json");
        private static string ExamplesDir => Path.Combine(ConfigDir, "examples");

        [MenuItem("L.A.R.P. Corp/Config/1. Apply Base Config (3 Servers)")]
        public static void ApplyBaseConfig() => CopyExample("game_content_base.json", "Базовый конфиг (3 сервера)");

        [MenuItem("L.A.R.P. Corp/Config/2. Apply Extended Config (+SRV-LAB-04, No Code Change)")]
        public static void ApplyExtendedConfig() => CopyExample("game_content_extended.json", "Расширенный конфиг (+SRV-LAB-04)");

        [MenuItem("L.A.R.P. Corp/Config/3. Apply Invalid & Boundary Test Config")]
        public static void ApplyInvalidConfig() => CopyExample("game_content_invalid_test.json", "Тестовый ошибочный/граничный конфиг");

        [MenuItem("L.A.R.P. Corp/Config/Run Validation Self-Test (All 3 Configs)")]
        public static void RunValidationSelfTest()
        {
            string[] files =
            {
                Path.Combine(ExamplesDir, "game_content_base.json"),
                Path.Combine(ExamplesDir, "game_content_extended.json"),
                Path.Combine(ExamplesDir, "game_content_invalid_test.json")
            };

            foreach (var f in files)
            {
                var provider = new JsonGameContentProvider(f);
                var res = provider.LoadContent();
                Debug.Log($"[Self-Test] {Path.GetFileName(f)} -> Servers={res.Servers.Count}, Pages={res.Pages.Count}, Jobs={res.FreelanceJobs.Count}, Warnings={res.Report.Warnings.Count}, Errors={res.Report.Errors.Count}, Fallback={res.Report.UsedFallback}");
            }
        }

        private static void CopyExample(string exampleFileName, string label)
        {
            string src = Path.Combine(ExamplesDir, exampleFileName);
            if (!File.Exists(src))
            {
                Debug.LogError($"[L.A.R.P. Config] Не найден файл примера: {src}");
                return;
            }

            Directory.CreateDirectory(ConfigDir);
            File.Copy(src, ActivePath, overwrite: true);
            AssetDatabase.Refresh();

            if (Application.isPlaying && GameManager.Instance != null)
            {
                GameManager.Instance.ReloadContentFromConfig();
            }

            Debug.Log($"[L.A.R.P. Config] Активирован: {label} ({ActivePath}). В Play Mode можно также нажать F9.");
        }
    }
}
#endif
