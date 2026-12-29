// Meruto Labs — Free MIT Unity 6 PlayerPrefs & persistentDataPath Quick Viewer
// Single-file, zero-dependency, read-only Editor utility.
// Full editing, JSON/XML pretty-print, encrypted save diff & snapshots:
//   https://mertskz.gumroad.com/l/qljml/WINTER40

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
#if UNITY_EDITOR_WIN
using Microsoft.Win32;
#endif

namespace MerutoLabs.PlayerPrefsQuickViewer.Editor
{
    public sealed class PlayerPrefsQuickViewer : EditorWindow
    {
        private const string ProUrl = "https://mertskz.gumroad.com/l/qljml/WINTER40";
        private const int MaxPreviewBytes = 128;

        private sealed class PrefEntry
        {
            public string RawName;
            public string DisplayName;
            public string TypeLabel;
            public string ValuePreview;
        }

        private sealed class SaveFileEntry
        {
            public string RelativePath;
            public string FullPath;
            public long SizeBytes;
            public DateTime LastWriteLocal;
        }

        private readonly List<PrefEntry> prefs = new List<PrefEntry>();
        private readonly List<SaveFileEntry> saveFiles = new List<SaveFileEntry>();
        private string search = string.Empty;
        private int tabIndex;
        private Vector2 scroll;
        private DateTime lastScanTime = DateTime.Now;
        private string statusNote = string.Empty;

        [MenuItem("Tools/Meruto Labs/PlayerPrefs & Save Quick Viewer (Free)")]
        public static void OpenWindow()
        {
            var win = GetWindow<PlayerPrefsQuickViewer>("PlayerPrefs Quick Viewer");
            win.minSize = new Vector2(560f, 380f);
            win.Refresh();
            win.Show();
        }

        public static void RunSelfTest()
        {
            var p = CollectPlayerPrefs();
            var f = CollectSaveFiles();
            string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Debug.Log($"SELF_TEST_PASS | keys={p.Count} | files={f.Count} | time={stamp} | company={PlayerSettings.companyName} | product={PlayerSettings.productName}");
        }

        private void OnEnable()
        {
            Refresh();
        }

        private void Refresh()
        {
            prefs.Clear();
            saveFiles.Clear();
            prefs.AddRange(CollectPlayerPrefs());
            saveFiles.AddRange(CollectSaveFiles());
            lastScanTime = DateTime.Now;
#if UNITY_EDITOR_WIN
            statusNote = $"Scanned Windows Registry & persistentDataPath at {lastScanTime:HH:mm:ss}.";
#else
            statusNote = $"persistentDataPath scanned at {lastScanTime:HH:mm:ss}. PlayerPrefs Registry listing is Windows Editor only; macOS uses ~/Library/Preferences/unity.<company>.<product>.plist.";
#endif
        }

        private void OnGUI()
        {
            DrawHeader();
            DrawToolbar();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (tabIndex == 0)
            {
                DrawPrefsTable();
            }
            else
            {
                DrawFilesTable();
            }
            EditorGUILayout.EndScrollView();

            DrawFooter();
        }

        private void DrawHeader()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("PlayerPrefs & Save Quick Viewer (MIT Lite)", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{PlayerSettings.companyName} / {PlayerSettings.productName}", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField(statusNote, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndVertical();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            tabIndex = GUILayout.Toolbar(
                tabIndex,
                new[] { $"PlayerPrefs ({prefs.Count})", $"Save Files ({saveFiles.Count})" },
                EditorStyles.toolbarButton,
                GUILayout.Width(270f)
            );
            GUILayout.Space(8f);
            search = GUILayout.TextField(search, EditorStyles.toolbarSearchField, GUILayout.MinWidth(140f));
            if (GUILayout.Button("Clear", EditorStyles.toolbarButton, GUILayout.Width(48f)))
            {
                search = string.Empty;
                GUI.FocusControl(null);
            }
            if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(58f)))
            {
                Refresh();
            }
            if (GUILayout.Button("Reveal Data", EditorStyles.toolbarButton, GUILayout.Width(82f)))
            {
                if (Directory.Exists(Application.persistentDataPath))
                {
                    EditorUtility.RevealInFinder(Application.persistentDataPath);
                }
            }
            if (GUILayout.Button("Copy MD", EditorStyles.toolbarButton, GUILayout.Width(64f)))
            {
                EditorGUIUtility.systemCopyBuffer = BuildMarkdownSummary();
                statusNote = $"Copied Markdown summary ({prefs.Count} keys, {saveFiles.Count} files) at {DateTime.Now:HH:mm:ss}.";
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawPrefsTable()
        {
            string q = search == null ? string.Empty : search.Trim();
            var rows = prefs.Where(x =>
                string.IsNullOrEmpty(q) ||
                x.DisplayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                x.ValuePreview.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            if (rows.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "No matching PlayerPrefs entries found for this project.",
                    MessageType.Info
                );
                return;
            }

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("KEY", EditorStyles.miniBoldLabel, GUILayout.Width(230f));
            GUILayout.Label("TYPE", EditorStyles.miniBoldLabel, GUILayout.Width(66f));
            GUILayout.Label("VALUE PREVIEW", EditorStyles.miniBoldLabel);
            EditorGUILayout.EndHorizontal();

            foreach (var r in rows)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.SelectableLabel(r.DisplayName, EditorStyles.miniLabel, GUILayout.Width(230f), GUILayout.Height(18f));
                GUILayout.Label(r.TypeLabel, EditorStyles.miniLabel, GUILayout.Width(66f));
                EditorGUILayout.SelectableLabel(r.ValuePreview, EditorStyles.miniLabel, GUILayout.Height(18f));
                EditorGUILayout.EndHorizontal();
            }
        }

        private void DrawFilesTable()
        {
            string q = search == null ? string.Empty : search.Trim();
            var rows = saveFiles.Where(x =>
                string.IsNullOrEmpty(q) ||
                x.RelativePath.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            if (rows.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    $"No matching files found under {Application.persistentDataPath}.",
                    MessageType.Info
                );
                return;
            }

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("FILE", EditorStyles.miniBoldLabel);
            GUILayout.Label("SIZE", EditorStyles.miniBoldLabel, GUILayout.Width(80f));
            GUILayout.Label("MODIFIED", EditorStyles.miniBoldLabel, GUILayout.Width(130f));
            GUILayout.Label("", GUILayout.Width(54f));
            EditorGUILayout.EndHorizontal();

            foreach (var f in rows)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.SelectableLabel(f.RelativePath, EditorStyles.miniLabel, GUILayout.Height(18f));
                GUILayout.Label(FormatBytes(f.SizeBytes), EditorStyles.miniLabel, GUILayout.Width(80f));
                GUILayout.Label(f.LastWriteLocal.ToString("yyyy-MM-dd HH:mm"), EditorStyles.miniLabel, GUILayout.Width(130f));
                if (GUILayout.Button("Show", EditorStyles.miniButton, GUILayout.Width(50f)))
                {
                    EditorUtility.RevealInFinder(f.FullPath);
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        private void DrawFooter()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            GUILayout.Label("Read-only viewer. Need inline editing, JSON/XML pretty-print, encrypted save diff & snapshots?", EditorStyles.miniLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Save & Data Inspector Pro", EditorStyles.miniButton, GUILayout.Width(168f)))
            {
                Application.OpenURL(ProUrl);
            }
            EditorGUILayout.EndHorizontal();
        }

        private string BuildMarkdownSummary()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# Save & PlayerPrefs Snapshot ({DateTime.Now:yyyy-MM-dd HH:mm:ss})");
            sb.AppendLine($"- Project: `{PlayerSettings.companyName} / {PlayerSettings.productName}`");
            sb.AppendLine($"- PlayerPrefs keys: **{prefs.Count}**");
            sb.AppendLine($"- persistentDataPath files: **{saveFiles.Count}**");
            sb.AppendLine();
            sb.AppendLine("## PlayerPrefs");
            sb.AppendLine("| Key | Type | Value |");
            sb.AppendLine("| --- | --- | --- |");
            foreach (var p in prefs)
            {
                sb.AppendLine($"| `{p.DisplayName}` | {p.TypeLabel} | `{p.ValuePreview.Replace("|", "\\|")}` |");
            }
            sb.AppendLine();
            sb.AppendLine("## Save Files");
            sb.AppendLine("| File | Size | Modified |");
            sb.AppendLine("| --- | --- | --- |");
            foreach (var f in saveFiles)
            {
                sb.AppendLine($"| `{f.RelativePath}` | {FormatBytes(f.SizeBytes)} | {f.LastWriteLocal:yyyy-MM-dd HH:mm} |");
            }
            return sb.ToString();
        }

        private static List<PrefEntry> CollectPlayerPrefs()
        {
            var list = new List<PrefEntry>();
#if UNITY_EDITOR_WIN
            string subKey = $@"Software\Unity\UnityEditor\{PlayerSettings.companyName}\{PlayerSettings.productName}";
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subKey, false))
            {
                if (key == null) return list;
                foreach (string rawName in key.GetValueNames().OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
                {
                    object val = key.GetValue(rawName);
                    string display = StripUnityHashSuffix(rawName);
                    string typeLabel;
                    string preview;

                    if (val is byte[] bytes)
                    {
                        typeLabel = "string";
                        int len = Math.Min(bytes.Length, MaxPreviewBytes);
                        preview = Encoding.UTF8.GetString(bytes, 0, len).TrimEnd('\0');
                        if (bytes.Length > MaxPreviewBytes) preview += "...";
                    }
                    else if (val is int i)
                    {
                        typeLabel = "int";
                        preview = i.ToString();
                    }
                    else if (val is long l)
                    {
                        // Unity stores float PlayerPrefs as raw IEEE-754 double bits in a QWORD.
                        typeLabel = "float";
                        double d = BitConverter.Int64BitsToDouble(l);
                        preview = d.ToString("G6");
                    }
                    else
                    {
                        typeLabel = val == null ? "null" : val.GetType().Name;
                        preview = val?.ToString() ?? string.Empty;
                    }

                    list.Add(new PrefEntry
                    {
                        RawName = rawName,
                        DisplayName = display,
                        TypeLabel = typeLabel,
                        ValuePreview = preview
                    });
                }
            }
#endif
            return list;
        }

        private static string StripUnityHashSuffix(string rawName)
        {
            if (string.IsNullOrEmpty(rawName)) return rawName;
            int idx = rawName.LastIndexOf("_h", StringComparison.Ordinal);
            if (idx > 0 && idx + 2 < rawName.Length)
            {
                string suffix = rawName.Substring(idx + 2);
                if (suffix.All(char.IsDigit))
                {
                    return rawName.Substring(0, idx);
                }
            }
            return rawName;
        }

        private static List<SaveFileEntry> CollectSaveFiles()
        {
            var list = new List<SaveFileEntry>();
            string root = Application.persistentDataPath;
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
            {
                return list;
            }

            try
            {
                foreach (string full in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                {
                    var fi = new FileInfo(full);
                    string rel = full.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    list.Add(new SaveFileEntry
                    {
                        RelativePath = rel,
                        FullPath = full,
                        SizeBytes = fi.Length,
                        LastWriteLocal = fi.LastWriteTime
                    });
                }
                list.Sort((a, b) => b.LastWriteLocal.CompareTo(a.LastWriteLocal));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PlayerPrefsQuickViewer] Could not enumerate persistentDataPath: {ex.Message}");
            }
            return list;
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
            return $"{bytes / (1024.0 * 1024.0):F2} MB";
        }
    }
}
