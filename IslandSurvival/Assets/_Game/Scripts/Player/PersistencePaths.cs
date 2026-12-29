using System;
using System.IO;
using UnityEngine;

namespace IslandSurvival.Player
{
    internal static class PersistencePaths
    {
        internal const string DataDirectoryEnvironmentVariable = "ISLAND39_DATA_DIR";

        internal static string WorldSnapshotPath(string kind, string sceneName, bool sandbox, string profileId = null)
            => WorldSnapshotPath(RootDirectory, kind, sceneName, sandbox, profileId);

        internal static string WorldSnapshotPath(string root, string kind, string sceneName, bool sandbox,
            string profileId = null)
        {
            if (string.IsNullOrWhiteSpace(root) || string.IsNullOrWhiteSpace(kind) ||
                string.IsNullOrWhiteSpace(sceneName))
                throw new ArgumentException("Каталог, тип снимка и имя сцены обязательны.");

            string prefix = sandbox ? "sandbox-" : string.Empty;
            string profile = string.IsNullOrWhiteSpace(profileId) ? string.Empty : profileId + "-";
            return Path.Combine(root, prefix + kind + "-" + profile + sceneName + ".json");
        }

        internal static string RootDirectory
        {
            get
            {
                if (SandboxNetwork.OfflineSandbox)
                {
                    var path = Path.Combine(Application.persistentDataPath, "island39-workshop");
                    Directory.CreateDirectory(path);
                    return path;
                }
                string configured = Environment.GetEnvironmentVariable(DataDirectoryEnvironmentVariable);
                if (string.IsNullOrWhiteSpace(configured)) return Application.persistentDataPath;
                if (!TryResolveRoot(configured, Application.persistentDataPath, out string root, out string error))
                    throw new InvalidOperationException(error);
                return root;
            }
        }

        internal static bool TryResolveRoot(string configured, string fallback, out string root, out string error)
        {
            root = null;
            error = null;
            if (string.IsNullOrWhiteSpace(configured))
            {
                root = fallback;
                return !string.IsNullOrWhiteSpace(root);
            }

            try
            {
                if (!Path.IsPathRooted(configured))
                {
                    error = "ISLAND39_DATA_DIR должен содержать абсолютный путь.";
                    return false;
                }

                string full = Path.GetFullPath(configured);
                string volumeRoot = Path.GetPathRoot(full);
                if (string.IsNullOrWhiteSpace(volumeRoot) ||
                    string.Equals(full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                        volumeRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                        StringComparison.OrdinalIgnoreCase))
                {
                    error = "ISLAND39_DATA_DIR не может указывать на корень диска.";
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(fallback) && PathsOverlap(full, Path.GetFullPath(fallback)))
                {
                    error = "ISLAND39_DATA_DIR должен быть отдельным от каталога сохранений Unity.";
                    return false;
                }

                root = full;
                return true;
            }
            catch (Exception exception) when (exception is ArgumentException || exception is IOException ||
                                               exception is NotSupportedException || exception is PathTooLongException)
            {
                error = "ISLAND39_DATA_DIR содержит недопустимый путь (" + exception.GetType().Name + ").";
                return false;
            }
        }

        private static bool PathsOverlap(string first, string second)
        {
            string normalizedFirst = TrimEndingSeparators(Path.GetFullPath(first));
            string normalizedSecond = TrimEndingSeparators(Path.GetFullPath(second));
            return IsSameOrChild(normalizedFirst, normalizedSecond) ||
                   IsSameOrChild(normalizedSecond, normalizedFirst);
        }

        private static string TrimEndingSeparators(string path)
        {
            string volumeRoot = Path.GetPathRoot(path);
            if (string.Equals(path, volumeRoot, StringComparison.OrdinalIgnoreCase)) return path;
            return path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static bool IsSameOrChild(string path, string parent)
        {
            if (string.Equals(path, parent, StringComparison.OrdinalIgnoreCase)) return true;
            string parentPrefix = parent.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal) ||
                                  parent.EndsWith(Path.AltDirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? parent
                : parent + Path.DirectorySeparatorChar;
            return path.StartsWith(parentPrefix, StringComparison.OrdinalIgnoreCase);
        }

#if UNITY_EDITOR
        internal static void CheckRootResolution()
        {
            string fallbackPath = Path.Combine(Path.GetTempPath(), "island39-default");
            string configuredPath = Path.Combine(Path.GetTempPath(), "island39-configured");
            string normalizedPath = Path.GetFullPath(Path.Combine(configuredPath, "..", "island39-normalized"));
            string volumeRoot = Path.GetPathRoot(Path.GetFullPath(Path.GetTempPath()));
            if (!TryResolveRoot(null, fallbackPath, out string fallback, out _) ||
                fallback != fallbackPath ||
                !TryResolveRoot(configuredPath, fallbackPath, out string configured, out _) ||
                configured != Path.GetFullPath(configuredPath) ||
                !TryResolveRoot(Path.Combine(configuredPath, "..", "island39-normalized"), fallbackPath,
                    out string normalized, out _) || normalized != normalizedPath ||
                TryResolveRoot("relative/island39", fallbackPath, out _, out _) ||
                TryResolveRoot(volumeRoot, fallbackPath, out _, out _))
                throw new InvalidOperationException("Проверка каталога данных Dedicated Server");

            string fallbackChild = Path.Combine(fallbackPath, "Island39Server");
            string fallbackParent = Path.GetDirectoryName(fallbackPath.TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (TryResolveRoot(fallbackPath, fallbackPath, out _, out _) ||
                TryResolveRoot(fallbackChild, fallbackPath, out _, out _) ||
                TryResolveRoot(fallbackParent, fallbackPath, out _, out _))
                throw new InvalidOperationException("Каталог Dedicated Server не изолирован от обычных сохранений Unity");

            if (WorldSnapshotPath(fallbackPath, "resources", "Island 39", false) !=
                    Path.Combine(fallbackPath, "resources-Island 39.json") ||
                WorldSnapshotPath(fallbackPath, "drops", "Island 39", true) !=
                    Path.Combine(fallbackPath, "sandbox-drops-Island 39.json") ||
                WorldSnapshotPath(fallbackPath, "buildings", "Island 39", true, "player-7") !=
                    Path.Combine(fallbackPath, "sandbox-buildings-player-7-Island 39.json"))
                throw new InvalidOperationException("Проверка изоляции снимков мира");
        }
#endif
    }
}
