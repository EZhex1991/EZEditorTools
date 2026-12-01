/* Author:          ezhex1991@outlook.com
 * CreateTime:      2026-12-01
 * Organization:    #ORGANIZATION#
 * Description:     Prepares folder flattening and removes empty subfolders.
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;

namespace EZhex1991.EZEditorTools
{
    internal class EZFolderFlattenView : IEZFolderStructureView
    {
        private List<string> folders = new List<string>();

        public string HintKey => "FlattenHint";
        public string SelectionKey => "Folders";
        public bool SettingsValid => true;
        public void DrawSettings() { }

        public List<EZFolderMove> CreateMoves(out bool hasSelection)
        {
            HashSet<string> unused;
            EZFolderStructureUtility.GetSelection(false, out folders, out unused);
            folders = folders.Where(folder => !folders.Any(parent => folder.Length > parent.Length && folder.StartsWith(parent + "/", StringComparison.OrdinalIgnoreCase))).ToList();
            hasSelection = folders.Count > 0;
            var moves = new List<EZFolderMove>();
            foreach (string folder in folders)
            {
                foreach (string path in EZFolderStructureUtility.GetFiles(folder, SearchOption.AllDirectories))
                {
                    string relative = path.Substring(folder.Length + 1);
                    if (relative.IndexOf('/') < 0) continue;
                    moves.Add(new EZFolderMove { source = path, destination = folder + "/" + relative.Replace('/', '_') });
                }
            }
            return moves;
        }

        public Action CreateCompletionAction()
        {
            string[] selectedFolders = folders.ToArray();
            return () =>
            {
                foreach (string root in selectedFolders)
                    foreach (string folder in Directory.GetDirectories(root, "*", SearchOption.AllDirectories).OrderByDescending(path => path.Length))
                        if (Directory.GetFileSystemEntries(folder).Length == 0) AssetDatabase.DeleteAsset(folder.Replace('\\', '/'));
            };
        }
    }
}
