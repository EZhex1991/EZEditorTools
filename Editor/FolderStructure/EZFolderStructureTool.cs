/* Author:          ezhex1991@outlook.com
 * CreateTime:      2026-12-01
 * Organization:    #ORGANIZATION#
 * Description:     Flattens folders and organizes assets by filename.
 */
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace EZhex1991.EZEditorTools
{
    public class EZFolderStructureTool : EditorWindow
    {
        private enum Operation { Flatten, Organize }

        private Operation operation;
        private readonly EZFolderFlattenView flattenView = new EZFolderFlattenView();
        private readonly EZFolderOrganizeView organizeView = new EZFolderOrganizeView();
        private List<EZFolderMove> moves = new List<EZFolderMove>();
        private bool hasSelection;
        private Vector2 scroll;

        private IEZFolderStructureView CurrentView => operation == Operation.Flatten ? (IEZFolderStructureView)flattenView : organizeView;
        private static string L(string key) => EZLocalization.Get<EZFolderStructureTool>(key);

        private void OnEnable()
        {
            EZLocalization.LanguageChanged += OnLanguageChanged;
            OnLanguageChanged();
            Refresh();
        }

        private void OnDisable() => EZLocalization.LanguageChanged -= OnLanguageChanged;
        private void OnSelectionChange() { Refresh(); Repaint(); }
        private void OnLanguageChanged() { titleContent = new GUIContent(L("Title")); Repaint(); }

        private void OnGUI()
        {
            EZEditorGUIUtility.WindowTitle(this);
            EditorGUI.BeginChangeCheck();
            operation = (Operation)EditorGUILayout.Popup(L("Operation"), (int)operation, EZLocalization.GetOptions<EZFolderStructureTool>("Flatten", "Organize"));
            EditorGUILayout.HelpBox(L(CurrentView.HintKey), MessageType.Info);
            CurrentView.DrawSettings();
            if (EditorGUI.EndChangeCheck()) Refresh();

            EditorGUILayout.Space();
            if (hasSelection && !CurrentView.SettingsValid)
                EditorGUILayout.HelpBox(L("InvalidSettings"), MessageType.Warning);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(L("Preview"), EditorStyles.boldLabel);
            if (!hasSelection)
                EditorGUILayout.HelpBox(string.Format(L("Selection"), L(CurrentView.SelectionKey)), MessageType.Info);
            else if (CurrentView.SettingsValid && moves.Count == 0)
                EditorGUILayout.HelpBox(L("Empty"), MessageType.Info);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(L("Refresh"))) Refresh();
            using (new EditorGUI.DisabledScope(moves.Count == 0 || moves.Any(move => !string.IsNullOrEmpty(move.error))))
                if (GUILayout.Button(L("Apply"))) Apply();
            EditorGUILayout.EndHorizontal();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (EZFolderMove move in moves)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.SelectableLabel(move.source, EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                GUILayout.Label("→", GUILayout.Width(18));
                EditorGUILayout.SelectableLabel(move.destination ?? "", EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                EditorGUILayout.EndHorizontal();
                if (!string.IsNullOrEmpty(move.error)) EditorGUILayout.HelpBox(L(move.error), MessageType.Warning);
            }
            EditorGUILayout.EndScrollView();
        }

        private void Refresh()
        {
            moves = CurrentView.CreateMoves(out hasSelection);
            EZFolderStructureUtility.Validate(moves);
        }

        private void Apply()
        {
            string[] previous = moves.Select(move => move.source + "\n" + move.destination + "\n" + move.error).ToArray();
            Refresh();
            if (!previous.SequenceEqual(moves.Select(move => move.source + "\n" + move.destination + "\n" + move.error)))
            {
                EditorUtility.DisplayDialog(L("Title"), L("Changed"), "OK");
                return;
            }
            if (moves.Count == 0 || moves.Any(move => !string.IsNullOrEmpty(move.error))) return;
            if (!EditorUtility.DisplayDialog(L("Title"), string.Format(L("Confirm"), moves.Count), L("ConfirmApply"), L("Cancel"))) return;

            Action onCompleted = CurrentView.CreateCompletionAction();
            int count = 0;
            // Create folders before pausing imports so subsequent folder checks see them.
            foreach (EZFolderMove move in moves.ToArray())
            {
                string error = EZFolderStructureUtility.EnsureDestinationFolder(move);
                if (!string.IsNullOrEmpty(error))
                {
                    Debug.LogError(string.Format(L("Failed"), move.source, error));
                    EditorUtility.DisplayDialog(L("Title"), string.Format(L("Failed"), move.source, error), "OK");
                    Refresh();
                    return;
                }
            }

            EZFolderMove failedMove = null;
            string moveError = null;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (EZFolderMove move in moves.ToArray())
                {
                    moveError = AssetDatabase.MoveAsset(move.source, move.destination);
                    if (!string.IsNullOrEmpty(moveError))
                    {
                        failedMove = move;
                        break;
                    }
                    count++;
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            if (failedMove != null)
            {
                Debug.LogError(string.Format(L("Failed"), failedMove.source, moveError));
                EditorUtility.DisplayDialog(L("Title"), string.Format(L("Failed"), failedMove.source, moveError), "OK");
                Refresh();
                return;
            }
            onCompleted?.Invoke();
            Refresh();
            EditorUtility.DisplayDialog(L("Title"), string.Format(L("Done"), count), "OK");
        }
    }
}
