/* Author:          ezhex1991@outlook.com
 * CreateTime:      2017-09-02 18:23:42
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace EZhex1991.EZEditorTools
{
    public class EZRenamerWindow : EditorWindow
    {
        public enum CaseConversion
        {
            None = 0,
            ToUpper = 1,
            ToLower = 2,
        }

        private CaseConversion caseConversion = CaseConversion.None;
        private string oldValue, newValue;
        private string prefix, suffix;

        private static bool useRegex = false;
        private static bool showLog = false;
        private static bool mergeSameNames = false;

        private bool assetListFoldOut = true;
        private List<Object> assetList = new List<Object>();
        private List<string> assetNameList = new List<string>();
        private Dictionary<string, int> assetNameDict = new Dictionary<string, int>();

        private bool sceneObjectListFoldOut = true;
        private List<GameObject> sceneObjectList = new List<GameObject>();
        private List<string> sceneObjectNameList = new List<string>();
        private Dictionary<string, int> sceneObjectNameDict = new Dictionary<string, int>();

        private Vector2 scrollView;

        private void ResetConfigs()
        {
            GUI.FocusControl(null);
            caseConversion = CaseConversion.None;
            oldValue = ""; newValue = "";
            prefix = ""; suffix = "";
            GetObjects();
        }

        private void GetAssets()
        {
            assetList.Clear();
            assetNameList.Clear();
            assetNameDict.Clear();
            foreach (Object asset in Selection.GetFiltered<Object>(SelectionMode.Assets | SelectionMode.TopLevel))
            {
                assetList.Add(asset);
                assetNameList.Add(GetAssetName(asset));
            }
            assetList.Sort((left, right) => EditorUtility.NaturalCompare(AssetDatabase.GetAssetPath(left), AssetDatabase.GetAssetPath(right)));
            assetNameList.Sort(EditorUtility.NaturalCompare);
            foreach (string assetName in assetNameList)
            {
                if (assetNameDict.ContainsKey(assetName)) assetNameDict[assetName]++;
                else assetNameDict[assetName] = 1;
            }
        }
        private void GetSceneObjects()
        {
            sceneObjectList.Clear();
            sceneObjectNameList.Clear();
            sceneObjectNameDict.Clear();
            foreach (GameObject go in Selection.GetFiltered<GameObject>(SelectionMode.Editable))
            {
                sceneObjectList.Add(go);
                sceneObjectNameList.Add(go.name);
            }
            sceneObjectNameList.Sort();
            foreach (string sceneObjectName in sceneObjectNameList)
            {
                if (sceneObjectNameDict.ContainsKey(sceneObjectName)) sceneObjectNameDict[sceneObjectName]++;
                else sceneObjectNameDict[sceneObjectName] = 1;
            }
        }
        private void GetObjects()
        {
            GetAssets();
            GetSceneObjects();
            Repaint();
        }

        private string GetNewName(string oldName)
        {
            switch (caseConversion)
            {
                case CaseConversion.None:
                    break;
                case CaseConversion.ToUpper:
                    oldName = oldName.ToUpper();
                    break;
                case CaseConversion.ToLower:
                    oldName = oldName.ToLower();
                    break;
            }
            if (oldValue != "")
            {
                if (useRegex)
                {
                    try
                    {
                        Regex reg = new Regex(oldValue);
                        oldName = reg.Replace(oldName, newValue);
                    }
                    catch
                    {
                        oldName = oldName.Replace(oldValue, newValue);
                    }
                }
                else
                {
                    oldName = oldName.Replace(oldValue, newValue);
                }
            }
            oldName = prefix + oldName + suffix;
            return oldName;
        }
        private string GetAssetName(Object asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            return Path.GetFileNameWithoutExtension(path);
        }

        private void RenameAssets()
        {
            var operations = new List<(string path, string oldName, string newName)>();
            foreach (Object obj in assetList)
            {
                if (obj == null) continue;
                string oldName = obj.name;
                string newName = GetNewName(oldName);
                if (oldName == newName) continue;
                operations.Add((AssetDatabase.GetAssetPath(obj), oldName, newName));
            }

            try
            {
                EditorUtility.DisplayProgressBar(EZLocalization.Get<EZRenamerWindow>("Processing"), "", 0);
                AssetDatabase.StartAssetEditing();
                try
                {
                    for (int i = 0; i < operations.Count; i++)
                    {
                        var operation = operations[i];
                        if (showLog) Debug.LogFormat("rename -> \t{0}\nto -> \t{1}", operation.oldName, operation.newName);
                        EditorUtility.DisplayProgressBar(EZLocalization.Get<EZRenamerWindow>("Processing"), operation.oldName, (float)i / operations.Count);
                        string error = AssetDatabase.RenameAsset(operation.path, operation.newName);
                        if (error != string.Empty) Debug.Log(error);
                    }
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private List<string> GetAssetNameConflicts()
        {
            var destinations = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            var conflicts = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (Object asset in assetList)
            {
                if (asset == null) continue;
                string sourcePath = AssetDatabase.GetAssetPath(asset);
                string directory = Path.GetDirectoryName(sourcePath)?.Replace('\\', '/');
                if (string.IsNullOrEmpty(directory)) continue;
                string extension = AssetDatabase.IsValidFolder(sourcePath) ? "" : Path.GetExtension(sourcePath);
                string targetPath = directory + "/" + GetNewName(asset.name) + extension;
                if (!destinations.Add(targetPath)) conflicts.Add(targetPath);
                if (!string.Equals(sourcePath, targetPath, System.StringComparison.OrdinalIgnoreCase) &&
                    (AssetDatabase.LoadMainAssetAtPath(targetPath) != null || File.Exists(targetPath) || Directory.Exists(targetPath)))
                    conflicts.Add(targetPath);
            }
            return conflicts.OrderBy(path => path, Comparer<string>.Create(EditorUtility.NaturalCompare)).ToList();
        }
        private void RenameSceneObjects()
        {
            EditorUtility.DisplayProgressBar(EZLocalization.Get<EZRenamerWindow>("Processing"), "", 0);
            int process = 0;
            foreach (Object obj in sceneObjectList)
            {
                string oldValue = obj.name;
                string newValue = GetNewName(oldValue);
                if (showLog) Debug.LogFormat("rename -> \t{0}\nto -> \t{1}", oldValue, newValue);
                EditorUtility.DisplayProgressBar(EZLocalization.Get<EZRenamerWindow>("Processing"), oldValue, process++ / sceneObjectList.Count);
                // set name won't mark the scene as dirty
                // obj.name = newValue;
                SerializedObject so = new SerializedObject(obj);
                SerializedProperty sp = so.FindProperty("m_Name");
                sp.stringValue = newValue;
                so.ApplyModifiedProperties();
            }
            EditorUtility.ClearProgressBar();
        }

        protected void OnEnable()
        {
            EZLocalization.LanguageChanged += OnLanguageChanged;
            OnLanguageChanged();
            ResetConfigs();
        }
        protected void OnDisable()
        {
            EZLocalization.LanguageChanged -= OnLanguageChanged;
        }
        private void OnLanguageChanged()
        {
            titleContent = new GUIContent(EZLocalization.Get<EZRenamerWindow>("Title"));
            Repaint();
        }
        protected void OnSelectionChange()
        {
            GetObjects();
        }
        protected void OnGUI()
        {
            EZEditorGUIUtility.WindowTitle(this);

            EditorGUILayout.Space();
            if (GUILayout.Button(EZLocalization.Get<EZRenamerWindow>("Reset")))
            {
                ResetConfigs();
            }
            DrawConfig();

            scrollView = EditorGUILayout.BeginScrollView(scrollView);

            EditorGUILayout.Space();
            List<string> conflicts = GetAssetNameConflicts();
            if (assetListFoldOut = EditorGUILayout.Foldout(assetListFoldOut, string.Format(EZLocalization.Get<EZRenamerWindow>("AssetList"), assetNameList.Count.ToString("(00)"))))
            {
                if (assetNameList.Count == 0)
                    EditorGUILayout.HelpBox(EZLocalization.Get<EZRenamerWindow>("NoAssetsSelected"), MessageType.Info);
                else
                {
                    if (conflicts.Count > 0)
                        EditorGUILayout.HelpBox(string.Format(EZLocalization.Get<EZRenamerWindow>("AssetNameConflicts"), string.Join("\n", conflicts.ToArray())), MessageType.Warning);
                    using (new EditorGUI.DisabledScope(conflicts.Count > 0))
                    {
                        if (GUILayout.Button(EZLocalization.Get<EZRenamerWindow>("RenameAssets")))
                        {
                            RenameAssets();
                            GetObjects();
                        }
                    }
                }
                if (mergeSameNames) DrawNameDict(assetNameDict);
                else DrawNameList(assetNameList);
            }

            EditorGUILayout.Space();
            if (sceneObjectListFoldOut = EditorGUILayout.Foldout(sceneObjectListFoldOut, string.Format(EZLocalization.Get<EZRenamerWindow>("SceneObjectList"), sceneObjectNameList.Count.ToString("(00)"))))
            {
                if (sceneObjectNameList.Count == 0)
                    EditorGUILayout.HelpBox(EZLocalization.Get<EZRenamerWindow>("NoSceneObjectsSelected"), MessageType.Info);
                else if (GUILayout.Button(EZLocalization.Get<EZRenamerWindow>("RenameSceneObjects")))
                {
                    RenameSceneObjects();
                    GetObjects();
                }
                if (mergeSameNames) DrawNameDict(sceneObjectNameDict);
                else DrawNameList(sceneObjectNameList);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawConfig()
        {
            string[] caseOptions = EZLocalization.GetOptions<EZRenamerWindow>("Case.None", "Case.ToUpper", "Case.ToLower");
            caseConversion = (CaseConversion)EditorGUILayout.Popup(
                EZLocalization.Get<EZRenamerWindow>("CaseConversion"),
                (int)caseConversion,
                caseOptions);
            useRegex = EditorGUILayout.Toggle(EZLocalization.Get<EZRenamerWindow>("UseRegex"), useRegex);
            {
                EditorGUILayout.BeginHorizontal();
                oldValue = EditorGUILayout.TextField(EZLocalization.Get<EZRenamerWindow>("Replace"), oldValue);
                newValue = EditorGUILayout.TextField(EZLocalization.Get<EZRenamerWindow>("To"), newValue);
                EditorGUILayout.EndHorizontal();
            }
            {
                EditorGUILayout.BeginHorizontal();
                prefix = EditorGUILayout.TextField(EZLocalization.Get<EZRenamerWindow>("Prefix"), prefix);
                suffix = EditorGUILayout.TextField(EZLocalization.Get<EZRenamerWindow>("Suffix"), suffix);
                EditorGUILayout.EndHorizontal();
            }
            {
                EditorGUILayout.BeginHorizontal();
                showLog = EditorGUILayout.Toggle(EZLocalization.Get<EZRenamerWindow>("ShowLog"), showLog);
                mergeSameNames = EditorGUILayout.Toggle(EZLocalization.Get<EZRenamerWindow>("MergeSameNames"), mergeSameNames);
                EditorGUILayout.EndHorizontal();
            }
        }
        private void DrawNameDict(Dictionary<string, int> nameDict)
        {
            foreach (var nameInfo in nameDict.OrderBy(entry => entry.Key, Comparer<string>.Create(EditorUtility.NaturalCompare)))
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(nameInfo.Value.ToString(), new GUILayoutOption[] { GUILayout.Width(20), });
                EditorGUILayout.TextField(nameInfo.Key);
                EditorGUILayout.TextField(GetNewName(nameInfo.Key));
                EditorGUILayout.EndHorizontal();
            }
        }
        private void DrawNameList(List<string> nameList)
        {
            for (int i = 0; i < nameList.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label(i.ToString("00"), new GUILayoutOption[] { GUILayout.Width(20), });
                EditorGUILayout.TextField(nameList[i]);
                EditorGUILayout.TextField(GetNewName(nameList[i]));
                EditorGUILayout.EndHorizontal();
            }
        }
    }
}


