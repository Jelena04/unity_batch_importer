using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public class BatchImporter : EditorWindow
{
    private VisualElement root;
    private BatchImporterLogic logic = new BatchImporterLogic();

    [MenuItem("Window/UI Toolkit/Batch Importer")]
    public static void ShowImporter()
    {
        BatchImporter wnd = GetWindow<BatchImporter>();
        wnd.titleContent = new GUIContent("Batch Importer");
    }

    public void CreateGUI()
    {
        root = rootVisualElement;

        var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Editor/BatchImporterUI.uxml");
        visualTree.CloneTree(root);

        var browseButton = root.Q<Button>("browse-button");
        browseButton.clicked += OnBrowseClicked;
    }

    private void OnBrowseClicked()
    {
        string path = EditorUtility.OpenFilePanel("Select Config File", "", "yaml");
        if (!string.IsNullOrEmpty(path))
        {
            var field = root.Q<TextField>("config-path-field");
            field.value = path;
        }
    }
}
