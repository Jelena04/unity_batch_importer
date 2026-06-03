using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using SFB;

public class BatchImporter : EditorWindow
{
    private VisualElement root;
    private BatchImporterLogic logic = new BatchImporterLogic();

    private BatchImporterState state;

    public BatchImporterState GetOrCreateState()
    {
        var state = AssetDatabase.LoadAssetAtPath<BatchImporterState>(
            "Assets/Editor/BatchImporterState.asset");

        if (state == null)
        {
            state = ScriptableObject.CreateInstance<BatchImporterState>();
            AssetDatabase.CreateAsset(state, "Assets/Editor/BatchImporterState.asset");
            AssetDatabase.SaveAssets();
        }

        return state;
    }

    [MenuItem("Window/UI Toolkit/Batch Importer")]
    public static void ShowImporter()
    {
        BatchImporter wnd = GetWindow<BatchImporter>();
        wnd.titleContent = new GUIContent("Batch Importer");
    }

    public void CreateGUI()
    {
        root = rootVisualElement;

        rootVisualElement.style.paddingLeft = 10;
        rootVisualElement.style.paddingRight = 10;
        rootVisualElement.style.paddingTop = 10;
        rootVisualElement.style.paddingBottom = 10;

        var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Editor/BatchImporterUI.uxml");
        visualTree.CloneTree(root);

        var browseButton = root.Q<Button>("browse-button");
        if (browseButton != null)
            browseButton.clicked += OnBrowseClicked;
        else
            Debug.LogError("Browse button not found!");

        var importButton = root.Q<Button>("import-button");
        if (importButton != null)
            importButton.clicked += OnImportClicked;
        else
            Debug.LogError("Import button not found");

        state = GetOrCreateState();
        if (!string.IsNullOrEmpty(state.configPath))
        {
            root.Q<TextField>("config-path-field").value = state.configPath;
            logic.LoadConfig(state.configPath);
            BuildSuffixUI(); // rebuilds dropdowns, then we restore their values below
        }

    }

    private void OnBrowseClicked()
    {
        string path = EditorUtility.OpenFilePanel("Select Config File", "", "yaml");

        if (!string.IsNullOrEmpty(path))
        {
            var field = root.Q<TextField>("config-path-field");
            field.value = path;

            logic.LoadConfig(path);

            BuildSuffixUI();

            //logic.DebugPrintConfig();

            //var suffixes = logic.GetTextureSuffixList();
            //Debug.Log(string.Join(", ", suffixes));
        }

        SaveState();
    }

    private void BuildSuffixUI()
    {
        var suffixContainer = root.Q<VisualElement>("suffix-container");
        suffixContainer.Clear();

        var suffixes = logic.GetTextureSuffixList();
        var modeOptions = System.Enum.GetNames(typeof(BatchImporterLogic.TextureMode)).ToList();

        foreach (var suffix in suffixes)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;

            var label = new Label(suffix);
            label.style.width = 60;
            label.style.minWidth = 60;

            var dropdown = new DropdownField(modeOptions, 0);
            dropdown.style.flexGrow = 1;

            int savedIndex = state.suffixKeys.IndexOf(suffix);
            if (savedIndex != -1)
            {
                dropdown.value = state.suffixModes[savedIndex];
                var savedMode = (BatchImporterLogic.TextureMode)System.Enum.Parse(
                    typeof(BatchImporterLogic.TextureMode), state.suffixModes[savedIndex]);
                logic.SetSuffixRule(suffix, savedMode);
            }
            else
            {
                logic.SetSuffixRule(suffix, BatchImporterLogic.TextureMode.Color);
            }

            row.Add(label);
            row.Add(dropdown);

            suffixContainer.Add(row);

            var capturedSuffix = suffix;
            dropdown.RegisterValueChangedCallback(evt =>
            {
                var mode = (BatchImporterLogic.TextureMode)System.Enum.Parse(
                    typeof(BatchImporterLogic.TextureMode), evt.newValue);
                logic.SetSuffixRule(capturedSuffix, mode);
                SaveState(); // save on every change
            });
        }
    }

    private void SaveState()
    {
        state.configPath = root.Q<TextField>("config-path-field").value;

        state.suffixKeys.Clear();
        state.suffixModes.Clear();

        var suffixes = logic.GetTextureSuffixList();
        foreach (var suffix in suffixes)
        {
            // We need to read back what's in the dropdowns
            state.suffixKeys.Add(suffix);
        }

        // Grab dropdown values from the UI
        var container = root.Q<VisualElement>("suffix-container");
        foreach (var row in container.Children())
        {
            var dropdown = row.Q<DropdownField>();
            if (dropdown != null)
                state.suffixModes.Add(dropdown.value);
        }

        EditorUtility.SetDirty(state);
        AssetDatabase.SaveAssets();
    }

    private void OnImportClicked()
    {
        Debug.Log("Import started");

        var paths = StandaloneFileBrowser.OpenFilePanel(
            "Select Assets to Import",
            "",
            new[] { new ExtensionFilter("Assets", "fbx", "obj", "png", "tga") },
            true
        );

        logic.ImportFiles(paths);
    }




}
