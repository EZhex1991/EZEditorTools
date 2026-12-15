/* Author:          ezhex1991@outlook.com
 * CreateTime:      2023-07-01 16:30:39
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace EZhex1991.EZEditorTools
{
    [CustomEditor(typeof(EZMaterialMap))]
    public class EZMaterialMapEditor : EZMapAssetEditor
    {
        protected EZMaterialMap materialMap;
        protected SerializedProperty m_TargetModelAsset;

        protected override void OnEnable()
        {
            base.OnEnable();
            materialMap = target as EZMaterialMap;
            m_TargetModelAsset = serializedObject.FindProperty(nameof(m_TargetModelAsset));
        }
        public override void OnInspectorGUI()
        {
            EZEditorGUIUtility.ScriptableObjectTitle(target as ScriptableObject);

            serializedObject.Update();

            EZEditorGUIUtility.DoLayoutReorderableList(itemList, "Material Map");
            EditorGUILayout.PropertyField(m_TargetModelAsset);

            serializedObject.ApplyModifiedProperties();

            DrawSourceMaterials();
        }

        protected override void DrawKeyLabel(Rect rect)
        {
            EditorGUI.LabelField(rect, "Source Material");
        }
        protected override void DrawValueLabel(Rect rect)
        {
            EditorGUI.LabelField(rect, "Material");
        }

        private void DrawSourceMaterials()
        {
            if (materialMap.targetModelAssets == null) return;
            ModelImporter modelImporter = materialMap.GetModelImporter();
            if (modelImporter == null)
            {
                EditorGUILayout.HelpBox("Target is not a model asset", MessageType.Warning);
                return;
            }
            if (modelImporter.materialImportMode == ModelImporterMaterialImportMode.None)
            {
                EditorGUILayout.HelpBox("Material Creation Mode is [None]", MessageType.Warning);
                return;
            }

            // Source materials = remapped materials in the external object map + materials still imported as sub-assets
            var currentMaterials = new SortedDictionary<string, Object>();
            foreach (Material material in AssetDatabase.LoadAllAssetsAtPath(modelImporter.assetPath).OfType<Material>())
            {
                currentMaterials[material.name] = material;
            }
            foreach (var pair in modelImporter.GetExternalObjectMap())
            {
                if (pair.Key.type == typeof(Material)) currentMaterials[pair.Key.name] = pair.Value;
            }
            if (currentMaterials.Count == 0) return;

            EditorGUILayout.LabelField("Source Materials (Current Material)");
            using (new EditorGUI.IndentLevelScope())
            {
                foreach (var pair in currentMaterials)
                {
                    EditorGUILayout.ObjectField(pair.Key, pair.Value, typeof(Material), false);
                }
            }
        }
    }
}
