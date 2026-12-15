# PalEditor

[简体中文](README.md) · [English](README.en.md) · [Localization / 本地化](docs/Localization.md)

PalEditor is a Windows mod editor for Palworld single-player worlds and custom servers. It reads Unreal data tables and blueprints and exports changes as Pak files. The editor leaves the original game archive and save files untouched.

The interface and bundled game text are currently in **Simplified Chinese**. The Chinese labels below match the application. See the [localization guide](docs/Localization.md) to translate the editor or target another in-game language. There is no runtime language selector.

## What can I change?

| Label in the editor | Examples |
| --- | --- |
| 词条 · 伙伴技能 · 技能 | Passive effects, surgery prices, partner cooldowns and costs, combat skills |
| 帕鲁 · NPC · 配种 | Base stats, names, drops, learned skills, breeding combinations |
| 怪物分布 | Spawn weights, times, levels and group sizes |
| 基地 · 建筑 | Base levels, worker limits, requirements and construction materials |
| 帕鲁商店 · 物品商店 · 物品 | Stock, prices, shop lotteries and item properties |
| 亲密度 · 科技 · 竞技场 | Affinity thresholds, unlock conditions, technology costs and NPC teams |

### What gets extracted?

The repository includes 16 original `.uasset` / `.uexp` pairs and a matching `Mappings.usmap`. **Passives, combat skills and Pals** work offline. The startup set includes shared lookup tables for item names, IDs and passive bindings. The active partner skill page needs additional game data.

Other modules extract files from your local game archive on first use. A batch export can initialize a module before you visit its page. The spawner list loads first and the selected spawner's blueprint loads on demand. Extracted originals are cached locally.

## Quick start

1. Install the x64 [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) on Windows. Extract a compiled build into a new writable folder and start `PalEditor.exe`. If you downloaded GitHub's source ZIP, build it first.
2. Under **设置** (Settings), choose **自动识别** (Auto-detect) or select the Steam folder `…\steamapps\common\Palworld\Pal\Content\Paks` containing `Pal-Windows.pak`. See the local tools below for extraction and export.
3. In **帕鲁编辑** (Pals), record a Pal's internal ID and HP stat. Change one value, move focus out of the input and save. Restart the editor and verify the value using that ID.
4. Leave **直接导出到该路径** (Export directly to this path) off. Export to a separate folder, inspect the Pak, then try it with a backed-up test save. For multiplayer, check which changes need to be installed on the server and on clients.

**Save** writes your local edits. **Export** builds a Pak that the game can load. Batch export can create one merged Pak or individual files. Spawners require a separate Pak. Check for other mods overwriting the same game paths.

> **删除已安装Mod** (Remove installed mods) removes all Pak files with the `kzy_` prefix in the configured game directory, including older exports. To undo a single export, back it up and move only that Pak out of the game directory.

## Build from source

Use Windows, Git and a .NET SDK supporting `net8.0-windows`. This is a C# WPF application. Open [PalEditor.sln](PalEditor.sln) in Visual Studio or run these commands in PowerShell.

```powershell
git clone https://github.com/KirachiZY/PalEditor.git
Set-Location PalEditor
dotnet restore .\PalEditor.sln
dotnet test .\PalEditor.sln -c Release --no-restore
dotnet build .\PalEditor\PalEditor.csproj -c Release --no-restore
& .\PalEditor\bin\Release\net8.0-windows\PalEditor.exe
```

### Local tools for extraction and export

Building the project, running its automated tests and opening the three offline pages require no game installation or engine checkout. Supply these tools from an installation you have permission to use. Both are excluded from Git.

| Local file | Purpose | Put it here before building |
| --- | --- | --- |
| `oo2core_9_win64.dll` | Decompress game data for on-demand extraction and synchronization | `PalEditor\Util\oo2core_9_win64.dll` |
| `UnrealPak.exe` and its runtime dependencies | Optional. Package mods using the Unreal Engine 5.1.1 toolchain | `PalEditor\Tools\UnrealPak.exe` |

**No manual UnrealPak setup is necessary.** The built-in writer exports uncompressed, unencrypted Pak v3 files for individual and combined modules. A locally supplied UnrealPak takes precedence. Oodle is only needed for extracting game data.

## After a game update

1. Close PalEditor. Back up saves, exported Paks, the `Asset` directory and `setting.config` if present.
2. Check the mapping against the new game version. **从游戏同步版本** (Sync from game) replaces local copies of startup and previously cached tables. It does **not** generate a new USMAP. A changed schema may require [maintenance work](Agent.md#跟进游戏更新).
3. If you have JSON snapshots, **同步历史更改** (Replay previous changes) resets the workspace to originals and attempts to replay saved edits. Some fields lack independent snapshots. Review partner skills and custom rows carefully.
4. Inspect, re-export and test with a separate save.

| Symptom | What to check |
| --- | --- |
| Only the three offline pages open | Verify the Paks folder, Oodle and game version, then reopen the page. |
| Empty table, unexpected fields or incomplete pair | Check that both files came from one version. A `Mappings.usmap` beside the executable takes priority over `Seed/Mappings.usmap`. |
| Export fails | Check output permissions, asset pairs and any optional local tool dependencies. |
| Text appears in the wrong language | Check the target locale inside the Pak and isolate old caches. `Asset/zh` and `Asset/en` denote edit layers. |
| Game ignores an export | Check the installation path, final Pak contents and competing mods. |

## Dependencies and credits

| Upstream project | Role |
| --- | --- |
| [CUE4Parse](https://github.com/FabianFG/CUE4Parse) | Pak index and file access, NuGet 1.2.2, Apache-2.0 |
| [UAssetAPI](https://github.com/atenfyr/UAssetAPI) | Unreal asset parsing, editing and USMAP support. The tested local build is `PalUasset.dll`, file version 1.0.2.0. [MIT license](licenses/UAssetAPI.txt) |
| [Unreal Engine 5.1.1](https://github.com/EpicGames/UnrealEngine/tree/5.1.1-release) | Engine source and UnrealPak. Access requires [linking your Epic and GitHub accounts](https://www.unrealengine.com/en-US/ue-on-github) and accepting the invitation. [5.1.1 release announcement](https://forums.unrealengine.com/t/5-1-1-hotfix-released/765638) |
| [Newtonsoft.Json](https://github.com/JamesNK/Newtonsoft.Json) · [ZstdSharp](https://github.com/oleg-st/ZstdSharp) | JSON snapshots, settings and compression |
| [Costura.Fody](https://github.com/Fody/Costura) · [XAML Behaviors for WPF](https://github.com/microsoft/XamlBehaviorsWpf) | Dependency packaging and WPF interactions |
| [xUnit](https://github.com/xunit/xunit) | Automated tests |

See the [application](PalEditor/PalEditor.csproj) and [test](PalEditor.Tests/PalEditor.Tests.csproj) projects for package versions. The original project code retains its [CC0 1.0 dedication](LICENSE). Third-party libraries, game data, images, mappings and engine tools retain their respective rights and terms. PalEditor is an independent community project.

## Contributing and AI-assisted maintenance

Start with [Agent.md](Agent.md) for the architecture, data flow, module checklist, game updates and regression steps. Tell your coding assistant the target module, a reproducible row ID, the behavior to preserve and what you expect after save, reopen and export. Keep changes in an isolated working directory and run both Debug and Release tests.

When [reporting a bug](https://github.com/KirachiZY/PalEditor/issues), include the game version, module, ID, steps, expected result and actual result. Keep credentials, personal settings, complete game archives and private saves out of reports and commits.
