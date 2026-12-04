/* Author:          ezhex1991@outlook.com
 * CreateTime:      2017-03-08 19:42:27
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace EZhex1991.EZEditorTools.Build
{
    [CustomEditor(typeof(EZBundleBuilder))]
    public class EZBundleBuilderEditor : Editor
    {
        private EZBundleBuilder bundleBuilder;

        private SerializedProperty m_BuildTarget;
        private SerializedProperty m_BuildOptions;
        private SerializedProperty m_BuildNumber;
        private SerializedProperty m_OutputDirectory;
        private SerializedProperty m_OutputPattern;
        private SerializedProperty m_ForceRebuild;
        private SerializedProperty m_PreBuildCopyList;
        private SerializedProperty m_PostBuildCopyList;
        private SerializedProperty m_BundleList;

        private ReorderableList bundleList;
        private const float SourceWidth = 120f;
        private const float FilePatternWidth = 80f;
        private const float BuildModeWidth = 100f;
        private const float ColumnSpacing = 5f;

        void OnEnable()
        {
            bundleBuilder = target as EZBundleBuilder;
            m_BuildTarget = serializedObject.FindProperty("buildTarget");
            m_BuildOptions = serializedObject.FindProperty("buildOptions");
            m_BuildNumber = serializedObject.FindProperty("buildNumber");
            m_OutputDirectory = serializedObject.FindProperty("outputDirectory");
            m_OutputPattern = serializedObject.FindProperty("outputPattern");
            m_ForceRebuild = serializedObject.FindProperty("forceRebuild");
            m_PreBuildCopyList = serializedObject.FindProperty("preBuildCopyList");
            m_PostBuildCopyList = serializedObject.FindProperty("postBuildCopyList");
            m_BundleList = serializedObject.FindProperty("bundleList");
            bundleList = new ReorderableList(serializedObject, m_BundleList, true, true, true, true)
            {
                drawHeaderCallback = DrawBundleListHeader,
                drawElementCallback = DrawBundleListElement
            };
        }
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EZEditorGUIUtility.ScriptableObjectTitle(target as ScriptableObject, !serializedObject.isEditingMultipleObjects);

            if (!serializedObject.isEditingMultipleObjects)
            {
                EZBuilderGUIUtility.DrawQuickBuildButtons(
                    target => EditorApplication.delayCall += delegate () { bundleBuilder.Execute(target); });
                EditorGUILayout.Space();

                EditorGUILayout.LabelField("Build", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(m_BuildTarget);
                EditorGUI.BeginDisabledGroup((BuildTarget)m_BuildTarget.intValue == BuildTarget.NoTarget);
                if (GUILayout.Button("Build"))
                {
                    EditorApplication.delayCall += delegate () { bundleBuilder.Execute((BuildTarget)m_BuildTarget.intValue); };
                }
                EditorGUI.EndDisabledGroup();
                EditorGUILayout.Space();
            }

            EditorGUILayout.LabelField("Output", EditorStyles.boldLabel);
            DrawOutputProperties();
            EditorGUILayout.Space();

            EditorGUILayout.LabelField("Build Options", EditorStyles.boldLabel);
            DrawBuildOptions();

            DrawBundleList();

            EditorGUILayout.LabelField("Copy Lists", EditorStyles.boldLabel);
            EZBuilderGUIUtility.DrawPreBuildCopyListHelpBox();
            EditorGUILayout.PropertyField(m_PreBuildCopyList, new GUIContent("Pre-build Copy List"));
            EZBuilderGUIUtility.DrawPostBuildCopyListHelpBox();
            EditorGUILayout.PropertyField(m_PostBuildCopyList, new GUIContent("Post-build Copy List"));

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawOutputProperties()
        {
            DrawOutputDirectory(m_OutputDirectory);
            DrawOutputDirectoryPreview();
            EditorGUILayout.PropertyField(m_OutputPattern);
            DrawOutputPatternPreview();
        }

        private void DrawBuildOptions()
        {
            m_BuildOptions.intValue = (int)(BuildAssetBundleOptions)EditorGUILayout.EnumFlagsField("Build Options", (BuildAssetBundleOptions)m_BuildOptions.intValue);
            EZEditorGUIUtility.DrawBuildNumberField(m_BuildNumber);
            EditorGUILayout.PropertyField(m_ForceRebuild);
        }

        private static void DrawOutputDirectory(SerializedProperty property)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel("Output Directory");
            EZEditorGUIUtility.DrawFolderPathField(EditorGUILayout.GetControlRect(), property);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawOutputDirectoryPreview()
        {
            string fullPath = EZBuilderPathUtility.GetFullPath(m_OutputDirectory.stringValue);
            EditorGUI.indentLevel++;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(fullPath);
            EditorGUI.BeginDisabledGroup(string.IsNullOrEmpty(m_OutputDirectory.stringValue));
            if (GUILayout.Button("Open", GUILayout.Width(50)))
            {
                EZBuilderPathUtility.OpenFolder(m_OutputDirectory.stringValue);
            }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();
            EditorGUI.indentLevel--;
        }

        private void DrawOutputPatternPreview()
        {
            BuildTarget previewTarget = EZBuilderPathUtility.GetPreviewTarget((BuildTarget)m_BuildTarget.intValue);
            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField(bundleBuilder.GetOutputPattern(previewTarget));
            EditorGUI.indentLevel--;
        }

        private void DrawBundleListHeader(Rect rect)
        {
            rect = EZEditorGUIUtility.CalcReorderableListHeaderRect(rect, bundleList);
            rect.y += 1;

            EditorGUI.LabelField(new Rect(rect.x, rect.y, SourceWidth, rect.height), "Source");
            rect.x += SourceWidth + ColumnSpacing;
            EditorGUI.LabelField(new Rect(rect.x, rect.y, FilePatternWidth, rect.height), "File Pattern");
            rect.x += FilePatternWidth + ColumnSpacing;
            EditorGUI.LabelField(new Rect(rect.x, rect.y, BuildModeWidth, rect.height), "Build Mode");
            rect.x += BuildModeWidth + ColumnSpacing;
            EditorGUI.LabelField(new Rect(rect.x, rect.y, GetBundleNameWidth(rect), rect.height), "Bundle Name");
        }

        private void DrawBundleList()
        {
            Rect foldoutRect = EditorGUILayout.GetControlRect();
            Rect countRect = new Rect(foldoutRect.xMax - EZEditorGUIUtility.countRectWidth, foldoutRect.y + 2,
                EZEditorGUIUtility.countRectWidth, foldoutRect.height);
            int count = EditorGUI.DelayedIntField(countRect, GUIContent.none, bundleList.count);
            if (count != bundleList.count) m_BundleList.arraySize = count;
            foldoutRect.width -= EZEditorGUIUtility.countRectWidth;
            m_BundleList.isExpanded = EditorGUI.Foldout(foldoutRect, m_BundleList.isExpanded, m_BundleList.displayName, true);
            if (!m_BundleList.isExpanded)
            {
                HandleBundleListDragAndDrop(foldoutRect);
                return;
            }

            bundleList.DoLayoutList();
            HandleBundleListDragAndDrop(GUILayoutUtility.GetLastRect());
        }
        private void DrawBundleListElement(Rect rect, int index, bool isActive, bool isFocused)
        {
            rect = EZEditorGUIUtility.DrawReorderableListIndex(rect, index, bundleList);
            rect.y += 1; rect.height = EditorGUIUtility.singleLineHeight;

            SerializedProperty m_BundleInfo = m_BundleList.GetArrayElementAtIndex(index);
            SerializedProperty m_FilePattern = m_BundleInfo.FindPropertyRelative("filePattern");
            SerializedProperty m_BuildMode = m_BundleInfo.FindPropertyRelative("buildMode");
            SerializedProperty m_Directory = m_BundleInfo.FindPropertyRelative("directory");

            string bundleName = m_Directory.objectReferenceValue != null
                ? EZBundleBuilder.GetDefaultBundleName(AssetDatabase.GetAssetPath(m_Directory.objectReferenceValue))
                : "";

            EditorGUI.PropertyField(new Rect(rect.x, rect.y, SourceWidth, rect.height), m_Directory, GUIContent.none);
            rect.x += SourceWidth + ColumnSpacing;
            EditorGUI.PropertyField(new Rect(rect.x, rect.y, FilePatternWidth, rect.height), m_FilePattern, GUIContent.none);
            rect.x += FilePatternWidth + ColumnSpacing;
            EditorGUI.PropertyField(new Rect(rect.x, rect.y, BuildModeWidth, rect.height), m_BuildMode, GUIContent.none);
            rect.x += BuildModeWidth + ColumnSpacing;
            EditorGUI.LabelField(new Rect(rect.x, rect.y, GetBundleNameWidth(rect), rect.height), bundleName);
        }

        private static float GetBundleNameWidth(Rect rect)
        {
            return Mathf.Max(0f, rect.width - SourceWidth - FilePatternWidth - BuildModeWidth - ColumnSpacing * 3);
        }

        private void HandleBundleListDragAndDrop(Rect dropRect)
        {
            Event current = Event.current;
            if (current.type != EventType.DragUpdated && current.type != EventType.DragPerform) return;

            if (!dropRect.Contains(current.mousePosition)) return;

            Object[] directories = System.Array.FindAll(DragAndDrop.objectReferences, obj =>
            {
                return obj != null && AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(obj));
            });
            if (directories.Length == 0) return;

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (current.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                AddDirectories(directories);
                current.Use();
            }
        }

        private void AddDirectories(Object[] directories)
        {
            serializedObject.Update();
            int startIndex = m_BundleList.arraySize;
            m_BundleList.arraySize += directories.Length;
            for (int i = 0; i < directories.Length; i++)
            {
                SerializedProperty bundleInfo = m_BundleList.GetArrayElementAtIndex(startIndex + i);
                bundleInfo.FindPropertyRelative("filePattern").stringValue = "*.*";
                bundleInfo.FindPropertyRelative("buildMode").enumValueIndex = (int)BundleBuildMode.Single;
                bundleInfo.FindPropertyRelative("directory").objectReferenceValue = directories[i];
            }
            serializedObject.ApplyModifiedProperties();
        }

    }
}

