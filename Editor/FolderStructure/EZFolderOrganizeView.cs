/* Author:          ezhex1991@outlook.com
 * CreateTime:      2026-12-01
 * Organization:    #ORGANIZATION#
 * Description:     Prepares asset organization based on filenames.
 */
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace EZhex1991.EZEditorTools
{
    internal class EZFolderOrganizeView : IEZFolderStructureView
    {
        private enum Grouping { Range, Separator }
        private Grouping grouping;
        private int startIndex;
        private int maxLength = 8;
        private string separator = "_";
        private int maxDepth = 2;
        private bool removePrefix;

        private static string L(string key) => EZLocalization.Get<EZFolderStructureTool>(key);
        public string HintKey => "OrganizeHint";
        public string SelectionKey => "FilesOrFolders";
        public bool SettingsValid => grouping == Grouping.Range ? startIndex >= 0 && maxLength > 0 : !string.IsNullOrEmpty(separator) && maxDepth > 0;

        public void DrawSettings()
        {
            grouping = (Grouping)EditorGUILayout.Popup(L("Mode"), (int)grouping, EZLocalization.GetOptions<EZFolderStructureTool>("Range", "SeparatorMode"));
            if (grouping == Grouping.Range)
            {
                startIndex = EditorGUILayout.IntField(L("Start"), startIndex);
                maxLength = EditorGUILayout.IntField(L("MaxLength"), maxLength);
            }
            else
            {
                separator = EditorGUILayout.TextField(L("Separator"), separator);
                maxDepth = EditorGUILayout.IntField(L("Depth"), maxDepth);
                removePrefix = EditorGUILayout.Toggle(L("RemovePrefix"), removePrefix);
            }
        }

        public List<EZFolderMove> CreateMoves(out bool hasSelection)
        {
            List<string> folders;
            HashSet<string> files;
            EZFolderStructureUtility.GetSelection(true, out folders, out files);
            hasSelection = folders.Count > 0 || files.Count > 0;
            var moves = new List<EZFolderMove>();
            if (!SettingsValid) return moves;
            foreach (string folder in folders)
                foreach (string file in EZFolderStructureUtility.GetFiles(folder, SearchOption.TopDirectoryOnly)) files.Add(file);
            foreach (string file in files) moves.Add(CreateMove(file));
            return moves;
        }

        private EZFolderMove CreateMove(string path)
        {
            var move = new EZFolderMove { source = path };
            string name = Path.GetFileNameWithoutExtension(path);
            string extension = Path.GetExtension(path);
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (grouping == Grouping.Range)
            {
                if (startIndex >= name.Length) { move.error = "RangeError"; return move; }
                move.destination = parent + "/" + name.Substring(startIndex, Math.Min(maxLength, name.Length - startIndex)) + "/" + Path.GetFileName(path);
            }
            else
            {
                int offset = 0;
                var parts = new List<string>();
                while (parts.Count < maxDepth)
                {
                    int index = name.IndexOf(separator, offset, StringComparison.Ordinal);
                    if (index < 0) break;
                    string part = name.Substring(offset, index - offset);
                    if (!EZFolderStructureUtility.ValidName(part)) { move.error = "SeparatorError"; return move; }
                    parts.Add(part);
                    offset = index + separator.Length;
                }
                if (parts.Count == 0 || offset >= name.Length) { move.error = "SeparatorError"; return move; }
                string filename = removePrefix ? name.Substring(offset) + extension : Path.GetFileName(path);
                move.destination = parent + "/" + string.Join("/", parts.ToArray()) + "/" + filename;
            }
            return move;
        }

        public Action CreateCompletionAction() => null;
    }
}
