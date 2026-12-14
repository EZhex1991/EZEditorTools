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
            try
            {
                var operations = new List<KeyValuePair<string, string>>();
                var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var conflicts = new List<string>();
                for (int i = 0; i < objectList.Length; i++)
                {
                    if (objectList[i] == null) continue;
                    string oldName = objectList[i].name;
                    string oldPath = AssetDatabase.GetAssetPath(objectList[i]);
                    if (string.IsNullOrEmpty(oldPath)) continue;
                    int index = (int)(i * indexStep + indexOffset);
                    string newName;
                    if (reg.IsMatch(oldName))
                    {
                        newName = reg.Replace(oldName, (match) => string.Format(indexFormat, index));
                    }
                    else
                    {
                        newName = string.Format(indexFormat, index) + oldName;
                    }
                    string extension = AssetDatabase.IsValidFolder(oldPath) ? "" : Path.GetExtension(oldPath);
                    string targetPath = Path.GetDirectoryName(oldPath).Replace('\\', '/') + "/" + newName + extension;
                    if (!targets.Add(targetPath)) conflicts.Add(targetPath);
                    if (string.Equals(oldPath, targetPath, StringComparison.Ordinal)) continue;
                    if (!string.Equals(oldPath, targetPath, StringComparison.OrdinalIgnoreCase) && (File.Exists(targetPath) || Directory.Exists(targetPath)))
                        conflicts.Add(targetPath);
                    operations.Add(new KeyValuePair<string, string>(oldPath, newName));
                }
                if (conflicts.Count > 0)
                {
                    Debug.LogError("Rename canceled, target names conflict with existing assets or each other:\n" + string.Join("\n", conflicts.ToArray()));
                    return;
                }
                foreach (var operation in operations)
                {
                    string error = AssetDatabase.RenameAsset(operation.Key, operation.Value);
                    if (!string.IsNullOrEmpty(error)) Debug.LogErrorFormat("Failed to rename {0} to {1}: {2}", operation.Key, operation.Value, error);
                }
            }
            catch (Exception e)
            {
                Debug.LogError(e.Message);
            }
            AssetDatabase.Refresh();
        }
    }
}


