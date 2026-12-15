/* Author:          ezhex1991@outlook.com
 * CreateTime:      2023-07-01 15:31:10
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using UnityEditor;
using UnityEngine;

namespace EZhex1991.EZEditorTools
{
    [CreateAssetMenu(
        fileName = "EZMaterialMap",
        menuName = "EZEditorTools/Material Map",
        order = (int)EZAssetMenuOrder.MaterialMap
        )]
    public class EZMaterialMap : EZMapAsset<string, Material>
    {
        [SerializeField, EZButtonProperty("Apply Material Map", nameof(SetMaterials), EZButtonPropertyAttribute.ButtonLayout.Below)]
        private GameObject m_TargetModelAsset;
        public GameObject targetModelAssets { get { return m_TargetModelAsset; } }

        public ModelImporter GetModelImporter()
        {
            if (m_TargetModelAsset == null) return null;
            return AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(m_TargetModelAsset)) as ModelImporter;
        }

        public void SetMaterials()
        {
            if (m_TargetModelAsset == null) return;
            ModelImporter modelImporter = GetModelImporter();
            if (modelImporter == null)
            {
                Debug.LogWarning("Target is not a model asset, no changes will be made", m_TargetModelAsset);
                return;
            }
            if (modelImporter.materialImportMode == ModelImporterMaterialImportMode.None)
            {
                Debug.LogWarning("Material Creation Mode is [None], no changes will be made", m_TargetModelAsset);
                return;
            }

            Undo.RegisterImporterUndo(modelImporter.assetPath, "Set Materials in Model");
            foreach (var pair in this)
            {
                if (!string.IsNullOrEmpty(pair.Key))
                {
                    var materialIdentifier = new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key);
                    modelImporter.RemoveRemap(materialIdentifier);
                    if (pair.Value != null)
                    {
                        modelImporter.AddRemap(materialIdentifier, pair.Value);
                    }
                }
            }
            modelImporter.SaveAndReimport();
        }
    }
}
