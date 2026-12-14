/* Author:          ezhex1991@outlook.com
 * CreateTime:      2020-03-19 17:45:42
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EZhex1991.EZEditorTools
{
    public class EZHierachyDiffChecker : EditorWindow
    {
        [SerializeField]
        private Transform rootTransform1;
        [SerializeField]
        private Transform rootTransform2;

        private Dictionary<Transform, string> pathMap1 = new Dictionary<Transform, string>();
        private Dictionary<Transform, string> pathMap2 = new Dictionary<Transform, string>();
        private HashSet<string> pathSet1 = new HashSet<string>();
        private HashSet<string> pathSet2 = new HashSet<string>();

        private Vector2 scrollPostion;
        private Color colorNormal;
        private Color colorDiff = Color.red;

        private void OnEnable()
        {
            EZLocalization.LanguageChanged += OnLanguageChanged;
            OnLanguageChanged();
            RebuildPathMaps();
        }

        private void OnDisable() => EZLocalization.LanguageChanged -= OnLanguageChanged;

        private void OnHierarchyChange()
        {
            RebuildPathMaps();
            Repaint();
        }

        private void RebuildPathMaps()
        {
            RebuildPathMap(rootTransform1, pathMap1, pathSet1);
            RebuildPathMap(rootTransform2, pathMap2, pathSet2);
        }
        private static void RebuildPathMap(Transform root, Dictionary<Transform, string> pathMap, HashSet<string> pathSet)
        {
            pathMap.Clear();
            pathSet.Clear();
            if (root != null) GetChildPath("", root, pathMap, pathSet);
        }

        private static string L(string key) => EZLocalization.Get<EZHierachyDiffChecker>(key);

        private void OnLanguageChanged()
        {
            titleContent = new GUIContent(L("Title"));
            Repaint();
        }

        private void OnGUI()
        {
            EZEditorGUIUtility.WindowTitle(this);

            using (new EditorGUILayout.HorizontalScope())
            using (var check = new EditorGUI.ChangeCheckScope())
            {
                rootTransform1 = (Transform)EditorGUILayout.ObjectField(L("Target"), rootTransform1, typeof(Transform), true);
                rootTransform2 = (Transform)EditorGUILayout.ObjectField(L("Source"), rootTransform2, typeof(Transform), true);
                if (check.changed) RebuildPathMaps();
            }

            using (new EditorGUI.DisabledScope(rootTransform1 == null || rootTransform2 == null))
            {
                if (GUILayout.Button(new GUIContent(L("Copy"), L("CopyTooltip"))))
                {
                    rootTransform1.CopyTRSFrom(rootTransform2, true);
                }
            }

            EditorGUILayout.Space();
            colorNormal = GUI.backgroundColor;
            scrollPostion = EditorGUILayout.BeginScrollView(scrollPostion);
            EditorGUILayout.BeginHorizontal();
            if (rootTransform1 != null)
            {
                EditorGUILayout.BeginVertical();
                DrawTransformHierachy(rootTransform1, pathMap1, pathSet2);
                EditorGUILayout.EndVertical();
            }
            if (rootTransform2 != null)
            {
                EditorGUILayout.BeginVertical();
                DrawTransformHierachy(rootTransform2, pathMap2, pathSet1);
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
            GUI.backgroundColor = colorNormal;
        }

        private void DrawTransformHierachy(Transform t, Dictionary<Transform, string> pathMap, HashSet<string> checker)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform child = t.GetChild(i);
                if (child == null) continue;
                string childPath;
                GUI.backgroundColor = pathMap.TryGetValue(child, out childPath) && checker.Contains(childPath) ? colorNormal : colorDiff;
                EditorGUILayout.ObjectField(child, typeof(Transform), true);
                EditorGUI.indentLevel++;
                DrawTransformHierachy(child, pathMap, checker);
                EditorGUI.indentLevel--;
            }
        }

        private static void GetChildPath(string prefix, Transform t, Dictionary<Transform, string> dict, HashSet<string> set)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform child = t.GetChild(i);
                string path = prefix + child.name;
                dict.Add(child, path);
                set.Add(path);
                GetChildPath(path + "/", child, dict, set);
            }
        }
    }
}

