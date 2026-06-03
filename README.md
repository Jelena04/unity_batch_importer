# Unity Batch Importer

A Unity Editor tool that automates asset importing by reading a shared `my_config.yaml` 
configuration file. It sorts files into the correct folders and applies texture import 
settings automatically, based on naming conventions defined in the config.

## Features
- Auto-places assets into the correct folder based on filename prefix
- Applies texture import settings (color, greyscale, channel packed, normal map) per suffix
- Creates missing folders automatically
- Remembers config path and texture settings between sessions

## Installation
1. Copy the following files into your Unity project's `Assets/Editor` folder:
   - `BatchImporter.cs`
   - `BatchImporterLogic.cs`
   - `BatchImporterState.cs`
   - `BatchImporterUI.uxml`
   - `BatchImportersStyle.uss`
2. Make sure [YamlDotNet](https://github.com/aaubry/YamlDotNet) and 
   [StandaloneFileBrowser](https://github.com/gkngkc/UnityStandaloneFileBrowser) 
   are installed in your project.

## Usage
1. Open the tool via **Window → UI Toolkit → Batch Importer**
2. Click **Browse** and select your `my_config.yaml` file
3. Assign a texture mode to each suffix using the dropdowns
4. Click **Import Files** and select the assets to import

## Config Structure
The tool expects a `my_config.yaml` with the following structure:

```yaml
game_ready:
  import_base_path: "Assets"
  folders:
    T_: Textures
    SM_: Meshes
    SKM_: Meshes/Skeletal
  naming:
    prefixes:
      texture: T_
      static_mesh: SM_
      skeletal_mesh: SKM_
    suffixes:
      base_color: _BC
      normal: _N
      roughness: _R
```
