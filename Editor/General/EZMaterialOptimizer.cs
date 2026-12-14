/* Author:          ezhex1991@outlook.com
 * CreateTime:      2019-10-11 10:53:48
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using UnityEditor;
using UnityEngine;

namespace EZhex1991.EZEditorTools
{
    public class EZMaterialOptimizer : EditorWindow
    {
        private Material[] materials;
        private SerializedObject[] serializedMaterials;
        private SerializedProperty[] texEnvs;
        private SerializedProperty[] floats;
        private SerializedProperty[] colors;
        private Vector2 scrollPosition;
        // Shared by all listed materials, so a group is expanded or collapsed for every material at once
        [SerializeField]
        private MaterialGroupFoldouts foldouts = new MaterialGroupFoldouts();

        private string propertyName1;
        private string propertyName2;

        private void GetMaterials()
        {
            materials = Selection.GetFiltered<Material>(SelectionMode.Editable | SelectionMode.Assets);
            int count = materials.Length;
            serializedMaterials = new SerializedObject[count];
            texEnvs = new SerializedProperty[count];
            floats = new SerializedProperty[count];
            colors = new SerializedProperty[count];
            for (int i = 0; i < count; i++)
            {
                serializedMaterials[i] = new SerializedObject(materials[i]);
                SerializedProperty m_SavedProperties = serializedMaterials[i].FindProperty("m_SavedProperties");
                texEnvs[i] = m_SavedProperties.FindPropertyRelative("m_TexEnvs");
                floats[i] = m_SavedProperties.FindPropertyRelative("m_Floats");
                colors[i] = m_SavedProperties.FindPropertyRelative("m_Colors");
            }
        }

        private void OnEnable()
        {
            EZLocalization.LanguageChanged += OnLanguageChanged;
            OnLanguageChanged();
            propertyName1 = EditorPrefs.GetString(EZEditorPreferenceKeys.MaterialPropertyName1, string.Empty);
            propertyName2 = EditorPrefs.GetString(EZEditorPreferenceKeys.MaterialPropertyName2, string.Empty);
            GetMaterials();
            Undo.undoRedoPerformed += Repaint;
        }
        private void OnDisable()
        {
            EZLocalization.LanguageChanged -= OnLanguageChanged;
            Undo.undoRedoPerformed -= Repaint;
        }

        private static string L(string key) => EZLocalization.Get<EZMaterialOptimizer>(key);

        private void OnLanguageChanged()
        {
            titleContent = new GUIContent(L("Title"));
            Repaint();
        }

        private void OnSelectionChange()
        {
            GetMaterials();
            Repaint();
        }

        protected void OnGUI()
        {
            EZEditorGUIUtility.WindowTitle(this);

            if (materials.Length == 0)
            {
                EditorGUILayout.HelpBox(L("NoMaterialSelected"), MessageType.Info);
                return;
            }

            if (GUILayout.Button(L("RemoveUnusedProperties")))
            {
                for (int i = 0; i < materials.Length; i++)
                {
                    EZShaderGUIUtility.OptimizeProperties(materials[i], texEnvs[i], floats[i], colors[i]);
                    serializedMaterials[i].ApplyModifiedProperties();
                }
            }

            EditorGUILayout.Space();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            propertyName1 = EditorGUILayout.TextField(L("CopyFrom"), propertyName1);
            propertyName2 = EditorGUILayout.TextField(L("CopyTo"), propertyName2);
            EditorGUILayout.EndHorizontal();
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetString(EZEditorPreferenceKeys.MaterialPropertyName1, propertyName1);
                EditorPrefs.SetString(EZEditorPreferenceKeys.MaterialPropertyName2, propertyName2);
            }
            GUI.enabled = !(string.IsNullOrEmpty(propertyName1) || string.IsNullOrEmpty(propertyName2) || propertyName1 == propertyName2);
            if (GUILayout.Button(L("CopyProperty")))
            {
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    for (int j = 0; j < texEnvs[i].arraySize; j++)
                    {
                        SerializedProperty property1 = texEnvs[i].GetArrayElementAtIndex(j);
                        if (property1.FindPropertyRelative("first").stringValue == propertyName1)
                        {
                            Undo.RecordObject(material, "Copy Material Properties");
                            SerializedProperty texture = property1.FindPropertyRelative("second.m_Texture");
                            SerializedProperty scale = property1.FindPropertyRelative("second.m_Scale");
                            SerializedProperty offset = property1.FindPropertyRelative("second.m_Offset");
                            material.SetTexture(propertyName2, texture.objectReferenceValue as Texture);
                            material.SetTextureScale(propertyName2, scale.vector2Value);
                            material.SetTextureOffset(propertyName2, offset.vector2Value);
                            serializedMaterials[i].Update();
                        }
                    }
                    for (int j = 0; j < floats[i].arraySize; j++)
                    {
                        Undo.RecordObject(material, "Copy Material Properties");
                        SerializedProperty property1 = floats[i].GetArrayElementAtIndex(j);
                        if (property1.FindPropertyRelative("first").stringValue == propertyName1)
                        {
                            SerializedProperty second = property1.FindPropertyRelative("second");
                            material.SetFloat(propertyName2, second.floatValue);
                        }
                    }
                    for (int j = 0; j < colors[i].arraySize; j++)
                    {
                        Undo.RecordObject(material, "Copy Material Properties");
                        SerializedProperty property1 = colors[i].GetArrayElementAtIndex(j);
                        if (property1.FindPropertyRelative("first").stringValue == propertyName1)
                        {
                            SerializedProperty second = property1.FindPropertyRelative("second");
                            material.SetVector(propertyName2, second.colorValue);
                        }
                    }
                    serializedMaterials[i].Update();
                }
            }
            GUI.enabled = true;

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(L("ExpandAll"))) foldouts.SetAll(true);
                if (GUILayout.Button(L("CollapseAll"))) foldouts.SetAll(false);
            }
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            // EditorWindows default to a fixed label width of 150; use the Inspector's proportional width for the property list
            EditorGUIUtility.labelWidth = Mathf.Max(position.width * 0.45f - 40f, 120f);
            for (int i = 0; i < materials.Length; i++)
            {
                EditorGUI.indentLevel++;
                serializedMaterials[i].Update();

                GUI.enabled = false;
                EditorGUILayout.ObjectField(materials[i], typeof(Material), true);
                GUI.enabled = true;

                EZShaderGUIUtility.PropertiesGUI(materials[i], texEnvs[i], floats[i], colors[i], MaterialPropertyFilter.All, foldouts);
                EZShaderGUIUtility.KeywordsGUI(serializedMaterials[i], foldouts);

                serializedMaterials[i].ApplyModifiedProperties();
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
