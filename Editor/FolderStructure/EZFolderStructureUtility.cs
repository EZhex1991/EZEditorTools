/* Author:          ezhex1991@outlook.com
 * CreateTime:      2026-12-01
 * Organization:    #ORGANIZATION#
 * Description:     Shared selection, validation and asset moving for folder tools.
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;

namespace EZhex1991.EZEditorTools
{
    internal interface IEZFolderStructureView
    {
        string HintKey { get; }
        string SelectionKey { get; }
        bool SettingsValid { get; }
        void DrawSettings();
        List<EZFolderMove> CreateMoves(out bool hasSelection);
        Action CreateCompletionAction();
    }

    internal class EZFolderMove
    {
        public string source;
        public string destination;
        public string error;
    }

    internal static class EZFolderStructureUtility
    {
        public static void GetSelection(bool includeFiles, out List<string> folders, out HashSet<string> files)
        {
            folders = new List<string>();
            files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (UnityEngine.Object obj in Selection.objects)
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (path != "Assets" && !path.StartsWith("Assets/", StringComparison.Ordinal)) continue;
                if (AssetDatabase.IsValidFolder(path)) folders.Add(path);
                else if (includeFiles && File.Exists(path)) files.Add(path);
            }
            folders = folders.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(path => path.Length).ToList();
        }

        public static IEnumerable<string> GetFiles(string folder, SearchOption search)
        {
            return Directory.GetFiles(folder, "*", search).Select(file => file.Replace('\\', '/'))
                .Where(path => !path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase));
        }

        public static void Validate(List<EZFolderMove> moves)
        {
            moves.Sort((a, b) => EditorUtility.NaturalCompare(a.source, b.source));
            var destinations = new HashSet<string>(moves.Where(move => !string.IsNullOrEmpty(move.destination)).Select(move => move.destination), StringComparer.OrdinalIgnoreCase);
            var counts = moves.Where(move => !string.IsNullOrEmpty(move.destination)).GroupBy(move => move.destination, StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
            foreach (EZFolderMove move in moves)
            {
                if (string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(move.source))) move.error = "Unimported";
                if (!string.IsNullOrEmpty(move.error)) continue;
                if (!ValidPath(move.destination)) move.error = "InvalidName";
                else if (counts[move.destination] > 1 || File.Exists(move.destination) || File.Exists(move.destination + ".meta") || Directory.Exists(move.destination) || HasFileInParentPath(move.destination, destinations)) move.error = "Conflict";
            }
        }

        public static bool ValidName(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && name != "." && name != ".." && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && name.IndexOfAny(new[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' }) < 0 && !name.EndsWith(".") && !name.EndsWith(" ");
        }

        private static bool ValidPath(string path) => !string.IsNullOrEmpty(path) && path.Split('/').All(ValidName);

        private static bool HasFileInParentPath(string path, HashSet<string> destinations)
        {
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            while (parent != "Assets" && parent.StartsWith("Assets/", StringComparison.Ordinal))
            {
                if (File.Exists(parent) || destinations.Contains(parent) || (!AssetDatabase.IsValidFolder(parent) && (Directory.Exists(parent) || File.Exists(parent + ".meta")))) return true;
                parent = Path.GetDirectoryName(parent).Replace('\\', '/');
            }
            return false;
        }

        public static string MoveAsset(EZFolderMove move)
        {
            string error = EnsureFolder(Path.GetDirectoryName(move.destination).Replace('\\', '/'));
            return string.IsNullOrEmpty(error) ? AssetDatabase.MoveAsset(move.source, move.destination) : error;
        }

        private static string EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return "";
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            string error = EnsureFolder(parent);
            if (!string.IsNullOrEmpty(error)) return error;
            return string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(folder))) ? "Could not create folder: " + folder : "";
        }
    }
}
