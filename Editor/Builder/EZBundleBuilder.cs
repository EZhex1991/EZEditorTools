/* Author:          ezhex1991@outlook.com
 * CreateTime:      2017-03-06 14:13:28
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace EZhex1991.EZEditorTools.Build
{
    [CreateAssetMenu(fileName = "EZBundleBuilder", menuName = "EZEditorTools/Bundle Builder", order = (int)EZAssetMenuOrder.BundleBuilder)]
    public class EZBundleBuilder : ScriptableObject
    {
        [AttributeUsage(AttributeTargets.Method)]
        public class OnPreBuildAttribute : Attribute
        {
            public int priority;
        }
        [AttributeUsage(AttributeTargets.Method)]
        public class OnPostBuildAttribute : Attribute
        {
            public int priority;
        }

        protected const char DELIMITER = '|';

        public BuildTarget buildTarget = BuildTarget.NoTarget;
        public BuildAssetBundleOptions buildOptions = BuildAssetBundleOptions.None;
        public int buildNumber;
        public string outputDirectory = "Builds/AssetBundles";
        public string outputPattern = "<BuildTarget>-<BuildNumber>";
        public bool forceRebuild = false;

        [EZNestedEditor]
        public EZCopyList preBuildCopyList;
        [EZNestedEditor]
        public EZCopyList postBuildCopyList;
        public BundleInfo[] bundleList;

        public void Execute(BuildTarget buildTarget)
        {
            string buildPath = GetOutputPath(buildTarget);
            bool deleteOutput = false;
            if (forceRebuild)
            {
                string fullPath;
                if (!IsSafeToDelete(buildPath, out fullPath))
                {
                    Debug.LogErrorFormat("Force rebuild refused: output path '{0}' is empty, the project root, or inside a protected project folder.", buildPath);
                    return;
                }
                if (Directory.Exists(fullPath))
                {
                    if (!EditorUtility.DisplayDialog("Force Rebuild", "Delete the output folder and all of its contents before building?\n" + fullPath, "Delete", "Cancel"))
                    {
                        Debug.Log("Build Canceled");
                        return;
                    }
                    deleteOutput = true;
                }
            }
            OnPreBuild();
            if (deleteOutput && Directory.Exists(buildPath)) Directory.Delete(buildPath, true);
            Directory.CreateDirectory(buildPath);
            AssetDatabase.Refresh();
            if (preBuildCopyList != null)
            {
                preBuildCopyList.CopyFiles();
            }

            AssetDatabase.Refresh();
            AssetBundleManifest manifest = BuildPipeline.BuildAssetBundles(buildPath, GetBuildList(), buildOptions, buildTarget);
            OnPostBuild(manifest);
            CreateFileList(buildPath);
            AssetDatabase.Refresh();
            if (postBuildCopyList != null)
            {
                postBuildCopyList.CopyFiles(buildPath);
            }

            Debug.Log("build complete.");
        }

        public string GetOutputPath(BuildTarget buildTarget)
        {
            return EZBuilderPathUtility.CombinePath(outputDirectory, GetOutputPattern(buildTarget));
        }

        public string GetOutputPattern(BuildTarget buildTarget)
        {
            return EZBuilderPathUtility.ResolvePlaceholders(
                outputPattern,
                buildTarget: EZBuilderPathUtility.GetTargetName(buildTarget),
                buildNumber: buildNumber.ToString());
        }

        private static bool IsSafeToDelete(string path, out string fullPath)
        {
            fullPath = null;
            if (string.IsNullOrWhiteSpace(path)) return false;
            string projectPath = NormalizeFullPath(Directory.GetParent(Application.dataPath).FullName);
            fullPath = NormalizeFullPath(Path.IsPathRooted(path) ? path : Path.Combine(projectPath, path));
            if (IsSameOrInside(projectPath, fullPath)) return false;
            foreach (string folder in new[] { "Assets", "Packages", "ProjectSettings", "Library" })
            {
                if (IsSameOrInside(fullPath, projectPath + "/" + folder)) return false;
            }
            return true;
        }

        private static string NormalizeFullPath(string path)
        {
            return Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');
        }

        // True if "path" equals "folder" or is located inside it.
        private static bool IsSameOrInside(string path, string folder)
        {
            return string.Equals(path, folder, StringComparison.OrdinalIgnoreCase)
                || path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase);
        }

        protected void OnPreBuild()
        {
            foreach (MethodInfo method in TypeCache.GetMethodsWithAttribute<OnPreBuildAttribute>())
            {
                if (method.IsStatic) method.Invoke(null, null);
            }
        }
        protected void OnPostBuild(AssetBundleManifest manifest)
        {
            foreach (MethodInfo method in TypeCache.GetMethodsWithAttribute<OnPostBuildAttribute>())
            {
                if (method.IsStatic) method.Invoke(null, new object[] { manifest });
            }
        }

        protected AssetBundleBuild[] GetBuildList()
        {
            List<AssetBundleBuild> buildList = new List<AssetBundleBuild>();
            foreach (BundleInfo bundleInfo in bundleList)
            {
                if (bundleInfo.filePattern == "") bundleInfo.filePattern = "*.*";
                string rootPath = AssetDatabase.GetAssetPath(bundleInfo.directory);
                if (!AssetDatabase.IsValidFolder(rootPath)) continue;

                string bundleName = GetDefaultBundleName(rootPath);
                switch (bundleInfo.buildMode)
                {
                    case BundleBuildMode.Single:
                        AddBuild(buildList, bundleName, rootPath, bundleInfo.filePattern, SearchOption.AllDirectories);
                        break;
                    case BundleBuildMode.DirectSubfolders:
                        AddBuild(buildList, GetBundleName(bundleName, rootPath, rootPath, true), rootPath, bundleInfo.filePattern, SearchOption.TopDirectoryOnly);
                        foreach (string directory in Directory.GetDirectories(rootPath))
                        {
                            AddBuild(buildList, GetBundleName(bundleName, rootPath, directory, true), directory, bundleInfo.filePattern, SearchOption.AllDirectories);
                        }
                        break;
                    case BundleBuildMode.AllSubfolders:
                        AddBuild(buildList, GetBundleName(bundleName, rootPath, rootPath, true), rootPath, bundleInfo.filePattern, SearchOption.TopDirectoryOnly);
                        foreach (string directory in Directory.GetDirectories(rootPath, "*", SearchOption.AllDirectories))
                        {
                            AddBuild(buildList, GetBundleName(bundleName, rootPath, directory, true), directory, bundleInfo.filePattern, SearchOption.TopDirectoryOnly);
                        }
                        break;
                }
            }
            return buildList.ToArray();
        }

        public static string GetDefaultBundleName(string folderPath)
        {
            return folderPath.Replace('\\', '/').TrimEnd('/').Replace('/', '_');
        }

        private static void AddBuild(List<AssetBundleBuild> buildList, string bundleName, string directory, string filePattern, SearchOption searchOption)
        {
            string[] files = Directory.GetFiles(directory, filePattern, searchOption)
                .Select(file => file.Replace('\\', '/'))
                .Where(file => !file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                .Where(file =>
                {
                    Type assetType = AssetDatabase.GetMainAssetTypeAtPath(file);
                    return assetType != null && assetType != typeof(MonoScript);
                })
                .ToArray();
            if (files.Length == 0) return;
            buildList.Add(new AssetBundleBuild()
            {
                assetBundleName = bundleName,
                assetNames = files
            });
        }

        private static string GetBundleName(string bundleName, string rootPath, string directory, bool replaceSeparators)
        {
            string relativePath = directory.Substring(rootPath.Length).TrimStart('/', '\\');
            string name = string.IsNullOrEmpty(relativePath) ? bundleName : bundleName + "/" + relativePath;
            return replaceSeparators ? name.Replace('/', '_').Replace('\\', '_') : name;
        }

        protected static void CreateFileList(string dirPath)
        {
            const string fileListName = "_files.json";
            string listFilePath = Path.Combine(dirPath, fileListName);
            if (File.Exists(listFilePath)) File.Delete(listFilePath);

            List<string> fileList = new List<string>();
            DirTraverse(dirPath, fileList);

            List<FileInfo> fileInfos = new List<FileInfo>();
            foreach (string filePath in fileList)
            {
                if (filePath.EndsWith(".meta") || filePath.EndsWith(".manifest")) continue;
                fileInfos.Add(new FileInfo()
                {
                    fileName = filePath.Substring(dirPath.Length + 1),
                    md5 = GetFileMD5(filePath),
                    size = Mathf.CeilToInt(new System.IO.FileInfo(filePath).Length >> 10)
                });
            }
            File.WriteAllText(listFilePath, JsonUtility.ToJson(new FileInfoCollection()
            {
                files = fileInfos.ToArray()
            }, true));
        }
        protected static void DirTraverse(string dirPath, List<string> fileList)
        {
            if (!Directory.Exists(dirPath)) return;
            string[] files = Directory.GetFiles(dirPath);
            string[] dirs = Directory.GetDirectories(dirPath);
            foreach (string file in files)
            {
                if (file.EndsWith(".meta")) continue;
                fileList.Add(file.Replace('\\', '/'));
            }
            foreach (string dir in dirs)
            {
                DirTraverse(dir, fileList);
            }
        }
        protected static string GetFileMD5(string filePath)
        {
            try
            {
                FileStream fs = new FileStream(filePath, FileMode.Open);
                MD5CryptoServiceProvider md5Hasher = new MD5CryptoServiceProvider();
                byte[] md5Data = md5Hasher.ComputeHash(fs);
                StringBuilder sBuilder = new StringBuilder();
                for (int i = 0; i < md5Data.Length; i++)
                {
                    sBuilder.Append(md5Data[i].ToString("x2"));
                }
                fs.Close();
                return sBuilder.ToString();
            }
            catch (Exception ex)
            {
                Debug.Log("MD5File() fail, error: " + ex.Message);
                return null;
            }
        }
    }
}

