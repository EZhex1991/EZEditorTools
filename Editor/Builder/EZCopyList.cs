/* Author:          ezhex1991@outlook.com
 * CreateTime:      2019-05-27 16:35:04
 * Organization:    ezhex1991@outlook.com
 * Description:     Configurable pre/post-build file copy list.
 */
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace EZhex1991.EZEditorTools
{
    [CreateAssetMenu(fileName = "EZCopyList", menuName = "EZEditorTools/Copy List", order = (int)EZAssetMenuOrder.CopyList)]
    public class EZCopyList : ScriptableObject
    {
        [SerializeField]
        private EZCopyPath[] m_CopyPaths;
        public EZCopyPath[] copyPaths { get { return m_CopyPaths; } }

        [SerializeField]
        private string[] m_BlackList = new string[] {
            "\\.meta$",
            "\\.tmp$",
            "^~",
        };
        public string[] blackList { get { return m_BlackList; } }

        public void CopyFiles(string destination = null)
        {
            int total = copyPaths == null ? 0 : copyPaths.Length;
            int copiedCount = 0;
            int skippedCount = 0;
            int failedCount = 0;
            string projectPath = null;
            List<Regex> patterns = new List<Regex>();

            try
            {
                projectPath = GetProjectPath();
                patterns = CompileBlackList();
                string destinationRoot = string.IsNullOrEmpty(destination)
                    ? projectPath
                    : ResolvePath(destination, projectPath);

                for (int i = 0; i < total; i++)
                {
                    EditorUtility.DisplayProgressBar("Copy Files", copyPaths[i] == null ? string.Empty : copyPaths[i].sourcePath,
                        total == 0 ? 1f : (float)i / total);

                    EZCopyPath copyPath = copyPaths[i];
                    if (copyPath == null || string.IsNullOrEmpty(copyPath.sourcePath) || string.IsNullOrEmpty(copyPath.destinationPath))
                    {
                        skippedCount++;
                        continue;
                    }

                    try
                    {
                        string source = ResolvePath(copyPath.sourcePath, projectPath);
                        string target = ResolvePath(copyPath.destinationPath, destinationRoot);

                        if (File.Exists(source))
                        {
                            if (ShouldSkip(Path.GetFileName(source), patterns))
                            {
                                skippedCount++;
                                continue;
                            }

                            if (Directory.Exists(target))
                                target = Path.Combine(target, Path.GetFileName(source));

                            if (PathsEqual(source, target))
                            {
                                skippedCount++;
                                Debug.LogWarningFormat("Copy List skipped identical source and destination: {0}", source);
                                continue;
                            }

                            string parent = Path.GetDirectoryName(target);
                            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                            File.Copy(source, target, true);
                            copiedCount++;
                        }
                        else if (Directory.Exists(source))
                        {
                            if (IsSameOrChildPath(source, target))
                            {
                                failedCount++;
                                Debug.LogErrorFormat("Copy List refused to copy '{0}' into itself or a subfolder: '{1}'.", source, target);
                                continue;
                            }

                            string[] files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
                            foreach (string sourceFile in files)
                            {
                                try
                                {
                                    string relativePath = GetRelativePath(source, sourceFile);
                                    if (ShouldSkip(relativePath, patterns))
                                    {
                                        skippedCount++;
                                        continue;
                                    }

                                    string targetFile = Path.Combine(target, relativePath);
                                    if (PathsEqual(sourceFile, targetFile))
                                    {
                                        skippedCount++;
                                        Debug.LogWarningFormat("Copy List skipped identical source and destination: {0}", sourceFile);
                                        continue;
                                    }

                                    string parent = Path.GetDirectoryName(targetFile);
                                    if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                                    File.Copy(sourceFile, targetFile, true);
                                    copiedCount++;
                                }
                                catch (Exception e)
                                {
                                    failedCount++;
                                    Debug.LogWarningFormat("Copy List failed to copy '{0}': {1}", sourceFile, e.Message);
                                }
                            }
                        }
                        else
                        {
                            skippedCount++;
                            Debug.LogWarningFormat("Copy List source does not exist: {0}", source);
                        }
                    }
                    catch (Exception e)
                    {
                        failedCount++;
                        Debug.LogWarningFormat("Copy List entry {0} failed: {1}", i, e.Message);
                    }
                }
            }
            catch (Exception e)
            {
                failedCount++;
                Debug.LogErrorFormat("Copy List could not complete: {0}", e.Message);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Debug.LogFormat("Copy List completed: {0} copied, {1} skipped, {2} failed.", copiedCount, skippedCount, failedCount);
        }

        private static string ResolvePath(string path, string rootPath)
        {
            return Path.IsPathRooted(path)
                ? Path.GetFullPath(path)
                : Path.GetFullPath(Path.Combine(rootPath, path));
        }

        private static string GetProjectPath()
        {
            return Directory.GetParent(Application.dataPath).FullName;
        }

        public bool IsInBlackList(string relativePath)
        {
            return ShouldSkip(relativePath, CompileBlackList());
        }

        private List<Regex> CompileBlackList()
        {
            List<Regex> patterns = new List<Regex>();
            if (blackList == null) return patterns;

            foreach (string pattern in blackList)
            {
                if (string.IsNullOrEmpty(pattern)) continue;
                try
                {
                    patterns.Add(new Regex(pattern, RegexOptions.Compiled));
                }
                catch (ArgumentException)
                {
                    Debug.LogWarningFormat("Copy List ignored invalid blacklist pattern '{0}'.", pattern);
                }
            }
            return patterns;
        }

        private static bool ShouldSkip(string relativePath, List<Regex> patterns)
        {
            string normalizedPath = relativePath.Replace('\\', '/').Trim('/');
            string[] segments = normalizedPath.Split('/');
            foreach (Regex pattern in patterns)
            {
                if (pattern.IsMatch(normalizedPath)) return true;
                foreach (string segment in segments)
                {
                    if (pattern.IsMatch(segment)) return true;
                }
            }
            return false;
        }

        private static string GetRelativePath(string root, string path)
        {
            return path.Substring(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Length)
                .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static bool PathsEqual(string first, string second)
        {
            StringComparison comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            return string.Equals(Path.GetFullPath(first).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                Path.GetFullPath(second).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), comparison);
        }

        private static bool IsSameOrChildPath(string root, string candidate)
        {
            string normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string normalizedCandidate = Path.GetFullPath(candidate).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            StringComparison comparison = Path.DirectorySeparatorChar == '\\'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            return string.Equals(normalizedRoot, normalizedCandidate, comparison) || normalizedCandidate.StartsWith(normalizedRoot, comparison);
        }
    }
}
