/* Author:          ezhex1991@outlook.com
 * CreateTime:      2026-11-19
 * Organization:    #ORGANIZATION#
 * Description:     Checks image resolutions and expands image canvases.
 */
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace EZhex1991.EZEditorTools
{
    public class EZImageCanvasTool : EditorWindow
    {
        private enum ImagePivot
        {
            TopLeft,
            TopCenter,
            TopRight,
            MiddleLeft,
            Center,
            MiddleRight,
            BottomLeft,
            BottomCenter,
            BottomRight
        }

        private class TextureInfo
        {
            public string path;
            public int width;
            public int height;
            public string sourceFolder;

            public bool IsSupported => IsSupportedExtension(path);
        }

        private class FolderNode
        {
            public string path;
            public readonly List<FolderNode> children = new List<FolderNode>();
            public readonly List<TextureInfo> images = new List<TextureInfo>();
        }

        private enum CanvasMode { Multiple4, Multiple5, Multiple6, Multiple8, Multiple10, Multiple12, PowerOfTwo, Custom }
        private static readonly int[] multiples = { 4, 5, 6, 8, 10, 12 };

        private bool hasSelectedFolder;
        private bool hasSelectedImage;
        private CanvasMode canvasMode;
        private int customWidth = 256;
        private int customHeight = 256;
        private bool overwriteOriginal;
        private bool includeSubfolders = true;
        private Color fillColor = Color.clear;
        private ImagePivot pivot = ImagePivot.Center;
        private readonly List<TextureInfo> textures = new List<TextureInfo>();
        private readonly List<string> selectedFolders = new List<string>();
        private readonly List<TextureInfo> selectedImages = new List<TextureInfo>();
        private readonly List<FolderNode> folderRoots = new List<FolderNode>();
        private readonly Dictionary<string, bool> folderFoldouts = new Dictionary<string, bool>(System.StringComparer.OrdinalIgnoreCase);
        private Vector2 scrollPosition;

        protected void OnEnable()
        {
            LoadPreferences();
            EZLocalization.LanguageChanged += OnLanguageChanged;
            OnLanguageChanged();
            Refresh();
        }

        protected void OnDisable()
        {
            EZLocalization.LanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged()
        {
            titleContent = new GUIContent(EZLocalization.Get<EZImageCanvasTool>("Title"));
            Repaint();
        }

        private void LoadPreferences()
        {
            includeSubfolders = EditorPrefs.GetBool(EZEditorPreferenceKeys.ImageCanvasIncludeSubfolders, true);

            string pivotName = EditorPrefs.GetString(EZEditorPreferenceKeys.ImageCanvasPivot, ImagePivot.Center.ToString());
            ImagePivot savedPivot;
            if (System.Enum.TryParse(pivotName, out savedPivot) && System.Enum.IsDefined(typeof(ImagePivot), savedPivot))
                pivot = savedPivot;

            string colorName = EditorPrefs.GetString(EZEditorPreferenceKeys.ImageCanvasFillColor, ColorUtility.ToHtmlStringRGBA(Color.clear));
            Color savedColor;
            if (ColorUtility.TryParseHtmlString("#" + colorName, out savedColor))
                fillColor = savedColor;
        }

        private void SavePreferences()
        {
            EditorPrefs.SetBool(EZEditorPreferenceKeys.ImageCanvasIncludeSubfolders, includeSubfolders);
            EditorPrefs.SetString(EZEditorPreferenceKeys.ImageCanvasPivot, pivot.ToString());
            EditorPrefs.SetString(EZEditorPreferenceKeys.ImageCanvasFillColor, ColorUtility.ToHtmlStringRGBA(fillColor));
        }

        protected void OnSelectionChange()
        {
            Refresh();
        }

        protected void OnGUI()
        {
            EZEditorGUIUtility.WindowTitle(this);

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.LabelField(L("SourceSection"), EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            includeSubfolders = EditorGUILayout.Toggle(L("IncludeSubfolders"), includeSubfolders);
            bool sourceChanged = EditorGUI.EndChangeCheck();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(L("CanvasSection"), EditorStyles.boldLabel);
            canvasMode = (CanvasMode)EditorGUILayout.Popup(L("CanvasMode"), (int)canvasMode,
                EZLocalization.GetOptions<EZImageCanvasTool>("Mode.Multiple4", "Mode.Multiple5", "Mode.Multiple6", "Mode.Multiple8", "Mode.Multiple10", "Mode.Multiple12", "Mode.PowerOfTwo", "Mode.Custom"));
            if (canvasMode == CanvasMode.Custom)
            {
                customWidth = EditorGUILayout.IntField(L("CanvasWidth"), customWidth);
                customHeight = EditorGUILayout.IntField(L("CanvasHeight"), customHeight);
            }
            string[] pivotOptions = EZLocalization.GetOptions<EZImageCanvasTool>(
                "Pivot.TopLeft",
                "Pivot.TopCenter",
                "Pivot.TopRight",
                "Pivot.MiddleLeft",
                "Pivot.Center",
                "Pivot.MiddleRight",
                "Pivot.BottomLeft",
                "Pivot.BottomCenter",
                "Pivot.BottomRight");
            pivot = (ImagePivot)EditorGUILayout.Popup(
                EZLocalization.Get<EZImageCanvasTool>("Pivot"),
                (int)pivot,
                pivotOptions);
            fillColor = EditorGUILayout.ColorField(EZLocalization.Get<EZImageCanvasTool>("FillColor"), fillColor);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(L("OutputSection"), EditorStyles.boldLabel);
            overwriteOriginal = EditorGUILayout.Toggle(L("OverwriteOriginal"), overwriteOriginal);
            EditorGUILayout.HelpBox(L(overwriteOriginal ? "OverwriteWarning" : "CopyInfo"), overwriteOriginal ? MessageType.Warning : MessageType.Info);
            if (EditorGUI.EndChangeCheck())
            {
                SavePreferences();
                if (sourceChanged) Refresh();
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(L("ImagesSection"), EditorStyles.boldLabel);
            bool processAll = false;
            using (new EditorGUILayout.HorizontalScope())
            {
                bool guiEnabled = GUI.enabled;
                GUI.enabled = guiEnabled && (hasSelectedFolder || hasSelectedImage);
                if (GUILayout.Button(EZLocalization.Get<EZImageCanvasTool>("Refresh")))
                {
                    Refresh();
                }

                int invalidCount = textures.Count(NeedsProcessing);
                GUI.enabled = guiEnabled && invalidCount > 0 && IsValidSize();
                if (GUILayout.Button(EZLocalization.Get<EZImageCanvasTool>("ProcessAll")))
                {
                    processAll = true;
                }
                GUI.enabled = guiEnabled;

                EditorGUILayout.LabelField(
                    string.Format(EZLocalization.Get<EZImageCanvasTool>("ImagesSummary"), textures.Count, invalidCount),
                    EditorStyles.miniLabel);
            }

            if (!hasSelectedFolder && !hasSelectedImage)
            {
                EditorGUILayout.HelpBox(L("NoSelection"), MessageType.Info);
                return;
            }

            if (!IsValidSize()) EditorGUILayout.HelpBox(L("InvalidSize"), MessageType.Warning);

            if (textures.Count == 0)
            {
                EditorGUILayout.HelpBox(GetEmptyMessage(), MessageType.Info);
                if (!hasSelectedFolder) return;
            }

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label(EZLocalization.Get<EZImageCanvasTool>("AssetPath"), GUILayout.MinWidth(100));
                GUILayout.Label(EZLocalization.Get<EZImageCanvasTool>("Width"), GUILayout.Width(60));
                GUILayout.Label(EZLocalization.Get<EZImageCanvasTool>("Height"), GUILayout.Width(60));
                GUILayout.Label(string.Empty, GUILayout.Width(70));
            }

            TextureInfo textureToProcess = null;
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            foreach (TextureInfo info in selectedImages)
                DrawTextureRow(info, false, ref textureToProcess);
            foreach (FolderNode root in folderRoots) DrawFolder(root, 0, ref textureToProcess);
            EditorGUILayout.EndScrollView();

            if (processAll)
            {
                ProcessAll();
            }
            else if (textureToProcess != null)
            {
                ProcessImages(new[] { textureToProcess });
            }
        }

        private void DrawFolder(FolderNode folder, int depth, ref TextureInfo textureToProcess)
        {
            bool expanded;
            folderFoldouts.TryGetValue(folder.path, out expanded);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(depth * 15);
                expanded = EditorGUILayout.Foldout(expanded, depth == 0 ? folder.path : Path.GetFileName(folder.path), true);
            }
            folderFoldouts[folder.path] = expanded;
            if (!expanded) return;
            foreach (TextureInfo info in folder.images) DrawTextureRow(info, depth + 1, ref textureToProcess);
            foreach (FolderNode child in folder.children) DrawFolder(child, depth + 1, ref textureToProcess);
        }

        private void DrawTextureRow(TextureInfo info, bool indent, ref TextureInfo textureToProcess) => DrawTextureRow(info, indent ? 1 : 0, ref textureToProcess);

        private void DrawTextureRow(TextureInfo info, int indent, ref TextureInfo textureToProcess)
        {
            Color contentColor = GUI.contentColor;
            if (NeedsProcessing(info)) GUI.contentColor = Color.red;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (indent > 0) GUILayout.Space(indent * 15);
                EditorGUILayout.LabelField(info.path, GUILayout.MinWidth(100));
                EditorGUILayout.LabelField(info.width.ToString(), GUILayout.Width(60));
                EditorGUILayout.LabelField(info.height.ToString(), GUILayout.Width(60));
                using (new EditorGUI.DisabledScope(!NeedsProcessing(info) || !info.IsSupported || !IsValidSize()))
                {
                    if (GUILayout.Button(L("Process"), GUILayout.Width(70))) textureToProcess = info;
                }
            }
            GUI.contentColor = contentColor;
        }

        private static string L(string key) => EZLocalization.Get<EZImageCanvasTool>(key);

        private bool IsValidSize() => canvasMode != CanvasMode.Custom || (customWidth > 0 && customHeight > 0);

        private Vector2Int GetTargetSize(TextureInfo info)
        {
            switch (canvasMode)
            {
                case CanvasMode.PowerOfTwo: return new Vector2Int(Mathf.NextPowerOfTwo(info.width), Mathf.NextPowerOfTwo(info.height));
                case CanvasMode.Custom: return new Vector2Int(customWidth, customHeight);
                default:
                    int multiple = multiples[(int)canvasMode];
                    return new Vector2Int((info.width + multiple - 1) / multiple * multiple, (info.height + multiple - 1) / multiple * multiple);
            }
        }

        private bool NeedsProcessing(TextureInfo info)
        {
            Vector2Int size = GetTargetSize(info);
            return size.x != info.width || size.y != info.height;
        }

        private string GetEmptyMessage()
        {
            return hasSelectedFolder ? L("NoFolderImages") : L("NoSelectedImages");
        }

        private void Refresh()
        {
            textures.Clear();
            selectedFolders.Clear();
            selectedImages.Clear();
            folderRoots.Clear();
            hasSelectedFolder = false;
            hasSelectedImage = false;
            string[] selectedPaths = Selection.objects.Select(AssetDatabase.GetAssetPath)
                .Where(path => !string.IsNullOrEmpty(path)).Distinct(System.StringComparer.OrdinalIgnoreCase).ToArray();
            string[] folders = selectedPaths.Where(AssetDatabase.IsValidFolder).OrderBy(path => path.Length).ToArray();
            var seen = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (string selectedPath in folders)
            {
                hasSelectedFolder = true;
                if (includeSubfolders && selectedFolders.Any(parent => selectedPath.StartsWith(parent + "/", System.StringComparison.OrdinalIgnoreCase))) continue;
                selectedFolders.Add(selectedPath);
                HashSet<string> assetPaths = new HashSet<string>();
                AddAssetPaths(AssetDatabase.FindAssets("t:Texture2D", new[] { selectedPath }), assetPaths);
                AddAssetPaths(AssetDatabase.FindAssets("t:Sprite", new[] { selectedPath }), assetPaths);
                foreach (string path in assetPaths)
                {
                    if ((includeSubfolders || IsDirectChild(path, selectedPath)) && seen.Add(path)) AddTextureInfo(path, selectedPath);
                }
            }
            foreach (Object selectedObject in Selection.objects)
                if (selectedObject is Texture2D || selectedObject is Sprite)
                {
                    hasSelectedImage = true;
                    string path = AssetDatabase.GetAssetPath(selectedObject);
                    if (seen.Add(path)) AddTextureInfo(path, null);
                }

            textures.Sort((left, right) => EditorUtility.NaturalCompare(left.path, right.path));
            selectedFolders.Sort(EditorUtility.NaturalCompare);
            BuildFolderTree();
            Repaint();
        }

        private void AddTextureInfo(string path, string sourceFolder)
        {
            if (string.IsNullOrEmpty(path)) return;

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                texture = sprite == null ? null : sprite.texture;
            }
            if (texture == null) return;

            int width = texture.width;
            int height = texture.height;
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null) importer.GetSourceTextureWidthAndHeight(out width, out height);

            textures.Add(new TextureInfo
            {
                path = path,
                width = width,
                height = height,
                sourceFolder = sourceFolder
            });
        }

        private void BuildFolderTree()
        {
            var nodes = new Dictionary<string, FolderNode>(System.StringComparer.OrdinalIgnoreCase);
            foreach (string path in selectedFolders)
            {
                var node = new FolderNode { path = path };
                nodes[path] = node;
                folderRoots.Add(node);
            }
            foreach (TextureInfo info in textures)
            {
                if (info.sourceFolder == null) { selectedImages.Add(info); continue; }
                string directory = Path.GetDirectoryName(info.path).Replace('\\', '/');
                FolderNode node = nodes[info.sourceFolder];
                string relative = directory.Length > info.sourceFolder.Length ? directory.Substring(info.sourceFolder.Length + 1) : "";
                foreach (string part in relative.Split(new[] { '/' }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    string childPath = node.path + "/" + part;
                    FolderNode child;
                    if (!nodes.TryGetValue(childPath, out child))
                    {
                        child = new FolderNode { path = childPath };
                        nodes.Add(childPath, child);
                        node.children.Add(child);
                    }
                    node = child;
                }
                node.images.Add(info);
            }
            foreach (FolderNode node in nodes.Values) node.children.Sort((a, b) => EditorUtility.NaturalCompare(a.path, b.path));
        }

        private static bool IsDirectChild(string path, string folderPath)
        {
            string directory = Path.GetDirectoryName(path).Replace('\\', '/');
            return string.Equals(directory, folderPath, System.StringComparison.OrdinalIgnoreCase);
        }

        private void ProcessAll()
        {
            ProcessImages(textures.ToArray());
        }

        private void ProcessImages(IEnumerable<TextureInfo> images)
        {
            TextureInfo[] all = images.ToArray();
            TextureInfo[] candidates = all.Where(info => info.IsSupported && NeedsProcessing(info)).ToArray();
            int cropped = candidates.Count(info => { Vector2Int size = GetTargetSize(info); return size.x < info.width || size.y < info.height; });
            if (cropped > 0 && !EditorUtility.DisplayDialog(L("CropTitle"), string.Format(L("CropConfirm"), cropped), L("Continue"), L("Cancel"))) return;

            int succeeded = 0;
            var outputFolders = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
            var restoreSettings = new List<ImporterSettings>();
            try
            {
                AssetDatabase.StartAssetEditing();
                try
                {
                    // Formats that cannot be decoded from the source file are read from an uncompressed, full-size import.
                    foreach (TextureInfo info in candidates)
                    {
                        if (CanDecodeSourceFile(info.path)) continue;
                        TextureImporter importer = AssetImporter.GetAtPath(info.path) as TextureImporter;
                        if (importer == null) continue;
                        var saved = new ImporterSettings(info.path, importer);
                        if (!saved.NeedsOverride) continue;
                        restoreSettings.Add(saved);
                        importer.isReadable = true;
                        importer.npotScale = TextureImporterNPOTScale.None;
                        importer.maxTextureSize = MaxImportSize;
                        importer.textureCompression = TextureImporterCompression.Uncompressed;
                        AssetDatabase.WriteImportSettingsIfDirty(info.path);
                        AssetDatabase.ImportAsset(info.path, ImportAssetOptions.ForceUpdate);
                    }
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }

                foreach (TextureInfo info in candidates)
                {
                    Vector2Int size = GetTargetSize(info);
                    if (ProcessTexture(info, fillColor, pivot, size.x, size.y, overwriteOriginal, outputFolders)) succeeded++;
                }
            }
            finally
            {
                if (restoreSettings.Count > 0)
                {
                    AssetDatabase.StartAssetEditing();
                    try
                    {
                        foreach (ImporterSettings saved in restoreSettings)
                        {
                            try
                            {
                                TextureImporter importer = AssetImporter.GetAtPath(saved.path) as TextureImporter;
                                if (importer == null) continue;
                                saved.Restore(importer);
                                AssetDatabase.WriteImportSettingsIfDirty(saved.path);
                                AssetDatabase.ImportAsset(saved.path, ImportAssetOptions.ForceUpdate);
                            }
                            catch (System.Exception exception)
                            {
                                Debug.LogError($"Failed to restore import settings for '{saved.path}': {exception.Message}");
                            }
                        }
                    }
                    finally
                    {
                        AssetDatabase.StopAssetEditing();
                    }
                }
                if (succeeded > 0) AssetDatabase.Refresh();
            }
            int failed = candidates.Length - succeeded;
            int skipped = all.Length - candidates.Length;
            Refresh();
            EditorUtility.DisplayDialog(L("ResultTitle"), string.Format(L("ResultSummary"), succeeded, skipped, failed), "OK");
        }

        private static bool ProcessTexture(TextureInfo info, Color fillColor, ImagePivot pivot, int width, int height, bool overwrite, Dictionary<string, string> outputFolders = null)
        {
            if (!info.IsSupported) return false;

            Texture2D target = null;
            Texture2D decoded = null;

            try
            {
                Texture2D source;
                if (CanDecodeSourceFile(info.path))
                {
                    decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!decoded.LoadImage(File.ReadAllBytes(info.path)))
                        throw new IOException("Failed to decode the source image file.");
                    source = decoded;
                }
                else
                {
                    source = AssetDatabase.LoadAssetAtPath<Texture2D>(info.path);
                    if (source == null)
                    {
                        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(info.path);
                        source = sprite == null ? null : sprite.texture;
                    }
                    if (source != null && UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCompressedFormat(source.graphicsFormat))
                        throw new IOException("The imported texture is still compressed (check platform overrides); processing it would lose quality.");
                }
                if (source == null) return false;
                if (source.width != info.width || source.height != info.height)
                    throw new IOException("Image dimensions do not match the source file. Check platform import overrides, refresh the image list and try again.");
                if (width == source.width && height == source.height) return false;

                target = new Texture2D(width, height, TextureFormat.RGBA32, false);
                Color[] fillPixels = new Color[width * height];
                for (int i = 0; i < fillPixels.Length; i++)
                {
                    fillPixels[i] = fillColor;
                }
                target.SetPixels(fillPixels);

                Vector2 normalizedPivot = GetNormalizedPivot(pivot);
                int offsetX = Mathf.RoundToInt((width - source.width) * normalizedPivot.x);
                int offsetY = Mathf.RoundToInt((height - source.height) * normalizedPivot.y);
                int sourceX = Mathf.Max(0, -offsetX);
                int sourceY = Mathf.Max(0, -offsetY);
                int destinationX = Mathf.Max(0, offsetX);
                int destinationY = Mathf.Max(0, offsetY);
                int copyWidth = Mathf.Min(source.width - sourceX, width - destinationX);
                int copyHeight = Mathf.Min(source.height - sourceY, height - destinationY);
                if (copyWidth > 0 && copyHeight > 0)
                    target.SetPixels(destinationX, destinationY, copyWidth, copyHeight, source.GetPixels(sourceX, sourceY, copyWidth, copyHeight));
                target.Apply();

                string outputPath = info.path;
                if (!overwrite)
                {
                    if (info.sourceFolder == null)
                    {
                        string directory = Path.GetDirectoryName(info.path).Replace('\\', '/');
                        string name = Path.GetFileNameWithoutExtension(info.path) + "_CanvasAdjusted" + Path.GetExtension(info.path);
                        outputPath = GetUniqueOutputPath(directory + "/" + name);
                    }
                    else
                    {
                        if (!info.sourceFolder.StartsWith("Assets/", System.StringComparison.OrdinalIgnoreCase))
                            throw new IOException("Select a folder under Assets to create a sibling results folder.");
                        string outputFolder;
                        if (!outputFolders.TryGetValue(info.sourceFolder, out outputFolder))
                        {
                            outputFolder = GetUniqueOutputPath(info.sourceFolder + "_CanvasAdjusted");
                            outputFolders.Add(info.sourceFolder, outputFolder);
                        }
                        outputPath = outputFolder + info.path.Substring(info.sourceFolder.Length);
                        if (File.Exists(outputPath) || Directory.Exists(outputPath))
                            throw new IOException("Output path already exists: " + outputPath);
                        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
                    }
                }
                byte[] encoded = EncodeTexture(target, outputPath);
                using (FileStream output = new FileStream(outputPath, overwrite ? FileMode.Create : FileMode.CreateNew, FileAccess.Write))
                    output.Write(encoded, 0, encoded.Length);
                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"Failed to process image '{info.path}': {exception.Message}");
                return false;
            }
            finally
            {
                if (target != null) DestroyImmediate(target);
                if (decoded != null) DestroyImmediate(decoded);
            }
        }

        private const int MaxImportSize = 16384;

        private class ImporterSettings
        {
            public readonly string path;
            private readonly bool isReadable;
            private readonly TextureImporterNPOTScale npotScale;
            private readonly int maxTextureSize;
            private readonly TextureImporterCompression textureCompression;

            public ImporterSettings(string path, TextureImporter importer)
            {
                this.path = path;
                isReadable = importer.isReadable;
                npotScale = importer.npotScale;
                maxTextureSize = importer.maxTextureSize;
                textureCompression = importer.textureCompression;
            }

            public bool NeedsOverride => !isReadable || npotScale != TextureImporterNPOTScale.None
                || maxTextureSize != MaxImportSize || textureCompression != TextureImporterCompression.Uncompressed;

            public void Restore(TextureImporter importer)
            {
                importer.isReadable = isReadable;
                importer.npotScale = npotScale;
                importer.maxTextureSize = maxTextureSize;
                importer.textureCompression = textureCompression;
            }
        }

        private static bool CanDecodeSourceFile(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".png":
                case ".jpg":
                case ".jpeg":
                    return true;
                default:
                    return false;
            }
        }

        private static string GetUniqueOutputPath(string path)
        {
            string candidate = AssetDatabase.GenerateUniqueAssetPath(path);
            string directory = Path.GetDirectoryName(path).Replace('\\', '/');
            string name = Path.GetFileNameWithoutExtension(path);
            string extension = Path.GetExtension(path);
            int index = 1;
            while (File.Exists(candidate) || Directory.Exists(candidate) || File.Exists(candidate + ".meta"))
                candidate = AssetDatabase.GenerateUniqueAssetPath(directory + "/" + name + " " + index++ + extension);
            return candidate;
        }

        private static Vector2 GetNormalizedPivot(ImagePivot imagePivot)
        {
            switch (imagePivot)
            {
                case ImagePivot.TopLeft: return new Vector2(0, 1);
                case ImagePivot.TopCenter: return new Vector2(0.5f, 1);
                case ImagePivot.TopRight: return new Vector2(1, 1);
                case ImagePivot.MiddleLeft: return new Vector2(0, 0.5f);
                case ImagePivot.MiddleRight: return new Vector2(1, 0.5f);
                case ImagePivot.BottomLeft: return new Vector2(0, 0);
                case ImagePivot.BottomCenter: return new Vector2(0.5f, 0);
                case ImagePivot.BottomRight: return new Vector2(1, 0);
                default: return new Vector2(0.5f, 0.5f);
            }
        }

        private static byte[] EncodeTexture(Texture2D texture, string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".jpg":
                case ".jpeg":
                    return texture.EncodeToJPG(100);
                case ".tga":
                    return texture.EncodeToTGA();
                default:
                    return texture.EncodeToPNG();
            }
        }

        private static bool IsSupportedExtension(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".png":
                case ".jpg":
                case ".jpeg":
                case ".tga":
                    return true;
                default:
                    return false;
            }
        }

        private static void AddAssetPaths(string[] assetGuids, HashSet<string> assetPaths)
        {
            foreach (string assetGuid in assetGuids)
            {
                assetPaths.Add(AssetDatabase.GUIDToAssetPath(assetGuid));
            }
        }
    }
}
