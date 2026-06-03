using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "BatchImporterState", menuName = "Batch Importer/State")]
public class BatchImporterState : ScriptableObject
{
    public string configPath;
    public string importBasePath;
    public List<string> suffixKeys = new();
    public List<string> suffixModes = new();
}
