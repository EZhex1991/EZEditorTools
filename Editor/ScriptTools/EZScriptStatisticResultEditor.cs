/* Author:          ezhex1991@outlook.com
 * CreateTime:      2020-04-24 15:52:28
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using UnityEditor;
using UnityEngine;
using static EZhex1991.EZEditorTools.EZScriptStatisticResult;

namespace EZhex1991.EZEditorTools
{
    [CustomEditor(typeof(EZScriptStatisticResult))]
    public class EZScriptStatisticResultEditor : Editor
    {
        private EZScriptStatisticResult result;

        private const float FirstColumnWidth = 180f;
        private const float SecondColumnWidth = 100f;
        private const float LineCountColumnWidth = 60f;
        private const float LastColumnMinWidth = 100f;

        private void OnEnable()
        {
            result = target as EZScriptStatisticResult;
        }
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EZEditorGUIUtility.ScriptableObjectTitle(target as ScriptableObject, !serializedObject.isEditingMultipleObjects);

            DrawTableHeader();
            foreach (Contributor contributor in result.contributors)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.IndentLevelScope())
                    {
                        Rect authorRect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight, GUILayout.Width(FirstColumnWidth));
                        contributor.foldout = EditorGUI.Foldout(authorRect, contributor.foldout, contributor.author, true);
                    }
                    EditorGUILayout.LabelField(string.Format("{0:P2}", contributor.proportion), GUILayout.Width(SecondColumnWidth));
                    EditorGUILayout.LabelField(contributor.lineCount.ToString(), GUILayout.Width(LineCountColumnWidth));
                    EditorGUILayout.LabelField(contributor.validLineCount.ToString(), GUILayout.Width(LineCountColumnWidth));
                    EditorGUILayout.LabelField(contributor.scriptList.Count.ToString(), GUILayout.MinWidth(LastColumnMinWidth));
                }

                if (contributor.foldout)
                {
                    foreach (ScriptInfo script in contributor.scriptList)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            using (new EditorGUI.IndentLevelScope())
                            using (new EditorGUI.DisabledScope(true))
                            {
                                EditorGUILayout.ObjectField(script.fileObject, typeof(UnityEngine.Object), true, GUILayout.Width(FirstColumnWidth));
                            }
                            EditorGUILayout.TextField(script.createTime, GUILayout.Width(SecondColumnWidth));
                            EditorGUILayout.TextField(script.lineCount.ToString(), GUILayout.Width(LineCountColumnWidth));
                            EditorGUILayout.TextField(script.validLineCount.ToString(), GUILayout.Width(LineCountColumnWidth));
                            EditorGUILayout.TextField(script.filePath, GUILayout.MinWidth(LastColumnMinWidth));
                        }
                    }
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawTableHeader()
        {
            GUILayoutOption height = GUILayout.Height(EditorGUIUtility.singleLineHeight * 2f);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Author", GUILayout.Width(FirstColumnWidth), height);
                EditorGUILayout.LabelField("Proportion", GUILayout.Width(SecondColumnWidth), height);
                EditorGUILayout.LabelField("Lines\nTotal", GUILayout.Width(LineCountColumnWidth), height);
                EditorGUILayout.LabelField("Lines\nValid", GUILayout.Width(LineCountColumnWidth), height);
                EditorGUILayout.LabelField("File Count / File Path", GUILayout.MinWidth(LastColumnMinWidth), height);
            }
        }
    }
}


