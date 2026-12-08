/* Author:          ezhex1991@outlook.com
 * CreateTime:      2017-07-03 18:44:14
 * Organization:    #ORGANIZATION#
 * Description:     
 */
using System.IO;
using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace EZhex1991.EZEditorTools
{
    public class EZScriptTemplateProcessor : UnityEditor.AssetModificationProcessor
    {
        public enum FileType
        {
            Unknown,
            Template,
            Script,
        }

        private static EZScriptTemplateSettings settings { get { return EZScriptTemplateSettings.Instance; } }

        private static void OnWillCreateAsset(string metaPath)
        {
            if (!settings.enableOnCreate) return;
            if (string.IsNullOrEmpty(metaPath) || !metaPath.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) return;

            string filePath = metaPath.Substring(0, metaPath.Length - ".meta".Length);
            if (!File.Exists(filePath)) return;

            Replace(filePath);
        }

        public static void Replace(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;
            if (GetFileType(filePath) == FileType.Script)
            {
                string content;
                try
                {
                    content = File.ReadAllText(filePath);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"Failed to read script template file '{filePath}': {exception.Message}");
                    return;
                }

                content = content.Replace("#SCRIPTNAME#", Path.GetFileNameWithoutExtension(filePath));
                content = content.Replace("#CREATETIME#", DateTime.Now.ToString(settings.timeFormat));
                if (settings.patternList != null)
                {
                    foreach (EZScriptTemplateSettings.Pattern pattern in settings.patternList)
                    {
                        if (pattern != null && !string.IsNullOrEmpty(pattern.Key) && !string.IsNullOrEmpty(pattern.Value))
                            content = content.Replace(pattern.Key, pattern.Value);
                    }
                }
                try
                {
                    File.WriteAllText(filePath, content);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"Failed to write script template file '{filePath}': {exception.Message}");
                }
            }
        }

        public static FileType GetFileType(string filePath)
        {
            string fileName = Path.GetFileName(filePath.ToLower());
            string[] info = fileName.Split('-');
            string[] extensions = (settings.fileExtensions ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (info.Length == 3 && Regex.IsMatch(info[0], @"^[0-9]+$"))
            {
                foreach (string value in extensions)
                {
                    string ext = NormalizeExtension(value);
                    if (!string.IsNullOrEmpty(ext) && info[2].EndsWith(ext + ".txt")) return FileType.Template;
                }
            }
            foreach (string value in extensions)
            {
                string ext = NormalizeExtension(value);
                if (!string.IsNullOrEmpty(ext) && fileName.EndsWith(ext)) return FileType.Script;
            }
            return FileType.Unknown;
        }

        private static string NormalizeExtension(string value)
        {
            string extension = value.Trim().ToLowerInvariant();
            if (extension.Length == 0 || extension.StartsWith(".")) return extension;
            return "." + extension;
        }
    }
}
