/* Author:          ezhex1991@outlook.com
 * CreateTime:      2018-02-22 17:44:56
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using static EZhex1991.EZEditorTools.EZScriptStatisticResult;

namespace EZhex1991.EZEditorTools
{
    [CustomEditor(typeof(EZScriptStatistics))]
    public class EZScriptStatisticsEditor : Editor
    {
        private EZScriptStatistics statistics;

        private SerializedProperty m_FilePatterns;
        private SerializedProperty m_IncludePaths;
        private SerializedProperty m_ExcludePaths;
        private SerializedProperty m_HeaderLineCount;
        private SerializedProperty m_AuthorRegex;
        private SerializedProperty m_CreateTimeRegex;
        private SerializedProperty m_ValidLineRegex;

        void OnEnable()
        {
            statistics = target as EZScriptStatistics;
            m_FilePatterns = serializedObject.FindProperty("filePatterns");
            m_IncludePaths = serializedObject.FindProperty("includePaths");
            m_ExcludePaths = serializedObject.FindProperty("excludePaths");
            m_HeaderLineCount = serializedObject.FindProperty("headerLineCount");
            m_AuthorRegex = serializedObject.FindProperty("authorRegex");
            m_CreateTimeRegex = serializedObject.FindProperty("createTimeRegex");
            m_ValidLineRegex = serializedObject.FindProperty("validLineRegex");
        }
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EZEditorGUIUtility.ScriptableObjectTitle(target as ScriptableObject, !serializedObject.isEditingMultipleObjects);

            EditorGUILayout.LabelField("File Scope", EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.PropertyField(m_FilePatterns, true);
                EditorGUILayout.PropertyField(m_IncludePaths, true);
                EditorGUILayout.PropertyField(m_ExcludePaths, true);
            }

            EditorGUILayout.LabelField("Analysis Settings", EditorStyles.boldLabel);
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.PropertyField(m_HeaderLineCount, new GUIContent("Header Line Count"));
                EditorGUILayout.PropertyField(m_AuthorRegex);
                EditorGUILayout.PropertyField(m_CreateTimeRegex);
                EditorGUILayout.PropertyField(m_ValidLineRegex);
                EditorGUILayout.HelpBox(new StringBuilder()
                    .AppendLine(@"'^\W*(\w+)[\S\s]*$': line contains word characters")
                    .AppendLine(@"'^\W*(\S+)[\S\s]*$': line contains non-white-space characters")
                    .ToString(), MessageType.Info);
            }

            if (GUILayout.Button("Generate Statistics"))
            {
                GenerateStatistics();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Results", EditorStyles.boldLabel);
            foreach (var subAsset in AssetDatabase.LoadAllAssetRepresentationsAtPath(AssetDatabase.GetAssetPath(target)))
            {
                if (subAsset == null) continue;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.ObjectField(subAsset.name, subAsset, typeof(EZScriptStatisticResult), false);
                    if (GUILayout.Button("Remove", GUILayout.Width(80)))
                    {
                        Undo.DestroyObjectImmediate(subAsset);
                        EditorUtility.SetDirty(target);
                        AssetDatabase.SaveAssets();
                        GUIUtility.ExitGUI();
                    }
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        public void GenerateStatistics()
        {
            try
            {
                GenerateStatisticsInternal();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void GenerateStatisticsInternal()
        {
            PathNormalize(statistics.includePaths);
            PathNormalize(statistics.excludePaths);
            EditorUtility.DisplayProgressBar("EZScriptStatistics", "Collecting files", 0);
            List<string> scriptFilePaths = new List<string>();
            for (int i = 0; i < statistics.includePaths.Length; i++)
            {
                string includePath = statistics.includePaths[i];
                if (string.IsNullOrEmpty(includePath)) continue;
                for (int j = 0; j < statistics.filePatterns.Length; j++)
                {
                    string pattern = statistics.filePatterns[j];
                    if (string.IsNullOrEmpty(pattern)) continue;
                    try
                    {
                        scriptFilePaths.AddRange(Directory.GetFiles(includePath, pattern, SearchOption.AllDirectories));
                    }
                    catch { }
                }
            }
            PathNormalize(scriptFilePaths);
            scriptFilePaths = scriptFilePaths.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            List<ScriptInfo> scriptInfoList = new List<ScriptInfo>();
            for (int i = 0; i < scriptFilePaths.Count; i++)
            {
                string filePath = scriptFilePaths[i];
                if (EditorUtility.DisplayCancelableProgressBar("EZScriptStatistics", filePath, (float)i / scriptFilePaths.Count))
                {
                    Debug.Log("Script statistics canceled");
                    return;
                }
                var scriptInfo = GetScriptInfo(filePath);
                if (scriptInfo != null) scriptInfoList.Add(scriptInfo);
            }
            if (scriptInfoList.Count == 0)
            {
                Debug.Log("No script file found");
                return;
            }

            EZScriptStatisticResult result = CreateInstance<EZScriptStatisticResult>();
            result.time = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            result.name = "Result-" + result.time;
            int totalValidLineCount = 0;
            foreach (var contribution in scriptInfoList.GroupBy(info => info.author))
            {
                Contributor contributor = new Contributor(contribution.Key);
                foreach (ScriptInfo info in contribution)
                {
                    contributor.scriptList.Add(info);
                    contributor.lineCount += info.lineCount;
                    contributor.validLineCount += info.validLineCount;
                    totalValidLineCount += info.validLineCount;
                }
                result.contributors.Add(contributor);
            }
            foreach (Contributor contributor in result.contributors)
            {
                contributor.proportion = totalValidLineCount > 0 ? (float)contributor.validLineCount / totalValidLineCount : 0;
            }
            AssetDatabase.AddObjectToAsset(result, target);
            AssetDatabase.SaveAssets();
            Selection.activeObject = result;
        }

        private bool IsValidPath(string filePath)
        {
            for (int i = 0; i < statistics.excludePaths.Length; i++)
            {
                string excludePath = statistics.excludePaths[i];
                if (string.IsNullOrEmpty(excludePath)) continue;
                excludePath = excludePath.TrimEnd('/');
                if (string.Equals(filePath, excludePath, StringComparison.OrdinalIgnoreCase)
                    || filePath.StartsWith(excludePath + "/", StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return true;
        }
        private ScriptInfo GetScriptInfo(string filePath)
        {
            if (!IsValidPath(filePath)) return null;
            ScriptInfo info = new ScriptInfo(filePath);
            info.fileObject = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(filePath);
            string[] lines = File.ReadAllLines(filePath);
            info.lineCount = lines.Length;
            for (int i = 0; i < lines.Length; i++)
            {
                if (i < statistics.headerLineCount)
                {
                    Match match;
                    match = Regex.Match(lines[i], statistics.authorRegex);
                    if (match.Success)
                    {
                        info.author = match.Groups[1].Value;
                    }
                    match = Regex.Match(lines[i], statistics.createTimeRegex);
                    if (match.Success)
                    {
                        info.createTime = match.Groups[1].Value;
                    }
                }
                if (Regex.IsMatch(lines[i], statistics.validLineRegex)) info.validLineCount++;
            }
            return info;
        }

        private static void PathNormalize(IList<string> stringList)
        {
            for (int i = 0; i < stringList.Count; i++)
            {
                stringList[i] = stringList[i].Replace("\\", "/");
            }
        }
    }
}

