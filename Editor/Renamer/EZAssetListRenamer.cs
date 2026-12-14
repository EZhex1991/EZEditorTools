/* Author:          ezhex1991@outlook.com
 * CreateTime:      2019-05-22 19:09:38
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace EZhex1991.EZEditorTools
{
    [CreateAssetMenu(fileName = "EZAssetListRenamer", menuName = "EZEditorTools/Asset List Renamer", order = (int)EZAssetMenuOrder.AssetListRenamer)]
    public class EZAssetListRenamer : ScriptableObject
    {
        public float indexStep = 1;
        public float indexOffset = 1;
        public string indexFormat = "{0:D2}-";

        public string captureRegex = "([0-9]+)-";

        public UnityEngine.Object[] objectList;

        public void Execute()
        {
            Regex reg = new Regex(captureRegex);
            // oldPath, newName and the target path of every asset that needs a new name
            var operations = new List<RenameOperation>();
            var sources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var conflicts = new List<string>();
            for (int i = 0; i < objectList.Length; i++)
            {
                if (objectList[i] == null) continue;
                string oldPath = AssetDatabase.GetAssetPath(objectList[i]);
                if (string.IsNullOrEmpty(oldPath)) continue;
                sources.Add(oldPath);

                string oldName = objectList[i].name;
                int index = (int)(i * indexStep + indexOffset);
                string newName = reg.IsMatch(oldName)
                    ? reg.Replace(oldName, (match) => string.Format(indexFormat, index))
                    : string.Format(indexFormat, index) + oldName;

                RenameOperation operation = new RenameOperation(oldPath, newName);
                if (!targets.Add(operation.targetPath)) conflicts.Add(operation.targetPath);
                if (!string.Equals(oldPath, operation.targetPath, StringComparison.Ordinal)) operations.Add(operation);
            }
            // A target may only be occupied by an asset in the list, which is moved away first
            foreach (RenameOperation operation in operations)
            {
                if (!sources.Contains(operation.targetPath) && (File.Exists(operation.targetPath) || Directory.Exists(operation.targetPath)))
                    conflicts.Add(operation.targetPath);
            }
            if (conflicts.Count > 0)
            {
                Debug.LogError("Rename canceled, target names conflict with existing assets or each other:\n" + string.Join("\n", conflicts.ToArray()));
                return;
            }
            if (operations.Count == 0) return;

            // Batch all renames into one asset database update
            AssetDatabase.StartAssetEditing();
            try
            {
                // Phase 1: move every asset to a temporary name, so names held by other assets in the list become free
                var renamed = new List<RenameOperation>();
                foreach (RenameOperation operation in operations)
                {
                    string error = AssetDatabase.RenameAsset(operation.oldPath, operation.temporaryName);
                    if (!string.IsNullOrEmpty(error))
                    {
                        Debug.LogErrorFormat("Rename canceled, failed to rename {0}: {1}", operation.oldPath, error);
                        foreach (RenameOperation done in renamed)
                        {
                            AssetDatabase.RenameAsset(done.temporaryPath, done.oldName);
                        }
                        return;
                    }
                    renamed.Add(operation);
                }
                // Phase 2: move every asset to its final name
                foreach (RenameOperation operation in operations)
                {
                    string error = AssetDatabase.RenameAsset(operation.temporaryPath, operation.newName);
                    if (!string.IsNullOrEmpty(error)) Debug.LogErrorFormat("Failed to rename {0} to {1}: {2}", operation.oldPath, operation.newName, error);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        private class RenameOperation
        {
            public readonly string oldPath;
            public readonly string oldName;
            public readonly string newName;
            public readonly string targetPath;
            public readonly string temporaryName;
            public readonly string temporaryPath;

            public RenameOperation(string oldPath, string newName)
            {
                this.oldPath = oldPath;
                this.newName = newName;
                string directory = Path.GetDirectoryName(oldPath).Replace('\\', '/');
                bool isFolder = AssetDatabase.IsValidFolder(oldPath);
                string extension = isFolder ? "" : Path.GetExtension(oldPath);
                oldName = isFolder ? Path.GetFileName(oldPath) : Path.GetFileNameWithoutExtension(oldPath);
                targetPath = directory + "/" + newName + extension;
                temporaryName = "__rename_" + AssetDatabase.AssetPathToGUID(oldPath);
                temporaryPath = directory + "/" + temporaryName + extension;
            }
        }
    }
}


