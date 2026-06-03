using UnityEngine;
using UnityEditor;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using System.IO;
using System.Collections.Generic;


public class BatchImporterLogic
{
    public ConfigData Config { get; private set; }

    private Dictionary<string, TextureMode> suffixRules = new();

    // Texture Modes Enum
    public enum TextureMode
    {
        Color,
        Greyscale,
        ChannelPacked,
        Normal
    }

    // Config Data Classes
    public class ConfigData
    {
        public GameReadyData game_ready { get; set; }
    }

    public class GameReadyData
    {
        public string import_base_path { get; set; }
        public Dictionary<string, string> folders { get; set; }
        public NamingData naming { get; set; }
    }

    public class NamingData
    {
        public Dictionary<string, string> prefixes { get; set; }
        public Dictionary<string, string> suffixes { get; set; }
    }
   
    // Config Loading
    public void LoadConfig(string filePath)
    {
        var deserializer = new DeserializerBuilder()
            .IgnoreUnmatchedProperties()
            //.WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();

        using (var reader = new StringReader(File.ReadAllText(filePath)))
        {
            Config = deserializer.Deserialize<ConfigData>(reader);
        }
    }

    public void DebugPrintConfig()
    {
        if (Config == null)
        {
            Debug.Log("Config is null");
            return;
        }

        Debug.Log("=== FOLDERS ===");
        foreach (var f in Config.game_ready.folders)
        {
            Debug.Log($"{f.Key} - {f.Value}");
        }

        Debug.Log("=== SUFFIXES ===");
        foreach (var s in Config.game_ready.naming.suffixes)
        {
            Debug.Log($"{s.Key} - {s.Value}");
        }
    }

    // Suffix Rules
    public void SetSuffixRule(string suffix, TextureMode mode)
    {
        suffixRules[suffix] = mode;
    }

    // Config Queries
    public List<string> GetTextureSuffixList()
    {
        var result = new List<string>();

        if (Config?.game_ready?.naming?.suffixes == null)
            return result;

        foreach (var suffix in Config.game_ready.naming.suffixes)
        {
            if (!string.IsNullOrEmpty(suffix.Value))
                result.Add(suffix.Value);
        }

        return result;
    }

    public string GetAssetFolder(string fileName)
    {
        var prefixes = Config?.game_ready?.naming?.prefixes;
        var folders = Config?.game_ready?.folders;

        if (prefixes == null || folders == null)
            return null;

        foreach (var it in prefixes)
        {
            string type = it.Key;
            string prefix = it.Value;

            if (fileName.StartsWith(prefix))
            {
                // IMPORTANT: folder key is prefix in your YAML
                if (folders.TryGetValue(prefix, out var folder))
                    return folder;
            }
        }

        return null;
    }

    public string GetAssetType(string fileName)
    {
        var prefixes = Config?.game_ready?.naming?.prefixes;

        if (prefixes == null)
            return null;

        foreach (var kvp in prefixes)
        {
            string type = kvp.Key;     // texture / static_mesh / skeletal_mesh
            string prefix = kvp.Value; // T_ / SM_ / SKM_

            if (fileName.StartsWith(prefix))
                return type;
        }

        return null;
    }

    public string GetTextureType(string fileName)
    {
        var suffixes = Config?.game_ready?.naming?.suffixes;

        if (suffixes == null)
            return null;

        foreach (var it in suffixes)
        {
            string type = it.Key;
            string suffix = it.Value;

            if (string.IsNullOrEmpty(suffix))
                continue;

            if (fileName.Contains(suffix))
                return suffix;
        }

        return null;
    }

    // Import
    public void ImportFiles(string[] paths)
    {
        foreach (var path in paths)
        {
            var fileName = System.IO.Path.GetFileName(path);

            var assetType = GetAssetType(fileName);

            if (assetType == "texture")
            {
                ImportTexture(path, fileName);
                continue;
            }

            ImportGenericAsset(path, fileName);
        }

        AssetDatabase.Refresh();
    }

    private void ImportGenericAsset(string path, string fileName)
    {
        var folder = GetAssetFolder(fileName);

        if (string.IsNullOrEmpty(folder))
        {
            Debug.LogWarning($"No folder mapping for {fileName}");
            return;
        }

        var fullFolder = $"{Config.game_ready.import_base_path}/{folder}";
        EnsureFolderExists(fullFolder);

        var projectPath = $"{fullFolder}/{fileName}";
        File.Copy(path, projectPath, true);
    }

    public void ImportTexture(string path, string fileName)
    {
        var suffixType = GetTextureType(fileName);

        var folder = GetAssetFolder(fileName);

        if (string.IsNullOrEmpty(folder))
        {
            Debug.LogWarning($"No folder mapping for {fileName}");
            return;
        }

        var fullFolder = $"{Config.game_ready.import_base_path}/{folder}";
        EnsureFolderExists(fullFolder);

        var projectPath = $"{fullFolder}/{fileName}";

        File.Copy(path, projectPath, true);

        AssetDatabase.Refresh();

        ApplyTextureSettings(projectPath, suffixType);
    }

    // Texture Settings
    private void ApplyTextureSettings(string assetPath, string suffixType)
    {
       
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;

        Debug.Log($"ApplyTextureSettings called: path={assetPath}, suffix={suffixType}, importer={importer}");

        if (importer == null)
        {
            Debug.LogWarning($"No TextureImporter found for {assetPath}");
            return;
        }

        var mode = GetModeForSuffix(suffixType);
        Debug.Log($"Resolved mode: {mode}");

        // ... rest of the method
        importer.textureType = TextureImporterType.Default;

        switch (mode)
        {
            case TextureMode.Color:
                importer.sRGBTexture = true;
                break;

            case TextureMode.Greyscale:
                importer.sRGBTexture = false;
                break;

            case TextureMode.ChannelPacked:
                importer.sRGBTexture = false;
                break;

            case TextureMode.Normal:
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
                break;
        }

        importer.SaveAndReimport();
    }

    private TextureMode GetModeForSuffix(string suffixType)
    {
        if (string.IsNullOrEmpty(suffixType))
            return TextureMode.Color;

        if (suffixRules.TryGetValue(suffixType, out var mode))
            return mode;

        return TextureMode.Color;
    }

    // Folder Util
    private void EnsureFolderExists(string fullPath)
    {
        if (AssetDatabase.IsValidFolder(fullPath))
            return;

        string parent = System.IO.Path.GetDirectoryName(fullPath);
        string folderName = System.IO.Path.GetFileName(fullPath);

        if (!AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolderExists(parent);
        }

        AssetDatabase.CreateFolder(parent, folderName);
    }







}
