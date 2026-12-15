# PalEditor 本地化指南 / Localization guide

[简体中文 README](../README.md) · [English README](../README.en.md) · [Agent.md](../Agent.md) · [English instructions](#english-instructions)

当前版本的编辑器界面和游戏文本均为简体中文。界面语言、游戏文本语言和本地存储是三件独立的事。可以翻译工具按钮，同时保留中文游戏名称。也可以使用中文界面，制作英文游戏文本模组。以下说明适用于开发者维护自己的分支，当前版本没有语言切换按钮。

## 先确定要改哪一层

| 目标 | 修改位置 | 保持不变 |
| --- | --- | --- |
| 翻译界面、帮助和报错 | WPF 页面、控件、C# 提示和帮助文案 | ID、命令名、Binding 路径、存档键、游戏路径 |
| 修改特定游戏语言的名称或描述 | 对应语言的文本表、加载和导出路径、启动资源 | 表行 ID、枚举值、占位符、原有格式 |
| 改数值，如生命值或价格 | 对应数据表的属性 | 不需要为每种语言复制数值表 |

**不要重命名缓存目录。** [AssetStore.cs](../PalEditor/Assets/AssetStore.cs) 优先读取 `Asset/zh`（用户编辑），再读取 `Asset/en`（从本机游戏提取的原版），最后回退至 `Seed/en`（随程序提供的原版）。这些目录都能存放简体中文。`Asset/vm` 是历史快照，重放时也可能带回旧语言的文本。

## 游戏语言路径 / Game text paths

检查本次适配使用的本机 `Pal-Windows.pak` 时，在以下 16 个 `L10N` 目录和一个默认目录中，分别找到了 [AssetCatalog.cs](../PalEditor/Assets/AssetCatalog.cs) 登记的 10 张文本表的 `.uasset` 与 `.uexp`。这些是本次包内的结果，升级游戏后请重新核对，文件存在也不保证每一行都已翻译。

The inspected game build contained all ten registered text table pairs in each directory below. Check your own game archive after updates. A complete pair does not guarantee a translated value for every row.

| 语言 / Language | 目录 / Folder | 语言 / Language | 目录 / Folder |
| --- | --- | --- | --- |
| 简体中文 / Simplified Chinese | `zh-Hans` | 繁體中文 / Traditional Chinese | `zh-Hant` |
| 英语 / English | `en` | 韩语 / Korean | `ko` |
| 法语 / French | `fr` | 德语 / German | `de` |
| 西班牙语 / Spanish | `es` | 墨西哥西班牙语 / Mexican Spanish | `es-MX` |
| 意大利语 / Italian | `it` | 巴西葡萄牙语 / Brazilian Portuguese | `pt-BR` |
| 波兰语 / Polish | `pl` | 俄语 / Russian | `ru` |
| 印尼语 / Indonesian | `id` | 泰语 / Thai | `th` |
| 土耳其语 / Turkish | `tr` | 越南语 / Vietnamese | `vi` |
| 日语 / Japanese | 默认路径 / Base path | | |

以同一条帕鲁名称为例，下方依次是简中、英文和日文路径。抽查名称分别为「棉悠悠」「Lamball」「モコロン」。日文样本来自默认目录，请勿假定存在 `L10N\ja`。

```text
Pal\Content\L10N\zh-Hans\Pal\DataTable\Text\DT_PalNameText_Common.uasset
Pal\Content\L10N\en\Pal\DataTable\Text\DT_PalNameText_Common.uasset
Pal\Content\Pal\DataTable\Text\DT_PalNameText_Common.uasset
```

## 翻译编辑器界面

1. 从 [MainWindow.xaml](../PalEditor/MainWindow.xaml)、[Features](../PalEditor/Features)、[Controls](../PalEditor/Controls) 和 [共享样式](../PalEditor/Themes/EditorResources.xaml) 找到显示文案。另查 [HelpGuideCatalog.cs](../PalEditor/HelpGuideCatalog.cs)、对话框、校验提示、转换器及 C# 拼接的显示名。不要把中文注释或模型属性当成待翻译的界面文本。
2. 先处理用中文标签做逻辑判断的地方。搜索 `SelectedBaseCampSubTab`、`SelectedShopSubTab`、`SelectedEquipmentSubTab` 和导航代码。应先用固定枚举或键表示选择状态，再把翻译结果绑定到显示层，否则改一个标题就可能打开错误的模块。
3. 建议逐页引入 WPF 资源字典或 .resx。以下是一个新字典的写法示例，项目暂未加载此键。每种语言复用相同键，应用先加载默认语言，再合并目标语言字典。保留原来的命令绑定。
4. [DisplaySort.cs](../PalEditor/Util/DisplaySort.cs) 当前偏向汉字开头的记录。按目标语言测试排序、重音、大小写、字体、长按钮和换行。搜索仍要支持原始 ID。界面数字可按目标地区格式呈现，写回表和序列化时沿用原有数值格式。

```xml
<!-- Example entries in separate resource dictionaries. Use one value per locale. -->
<sys:String x:Key="Action.Save">Save</sys:String>
<!-- In a view, keep its existing Command and bindings. -->
<Button Content="{DynamicResource Action.Save}" />
```

示例中的 `sys` 指向 `clr-namespace:System;assembly=mscorlib`。中文资源字典使用同一个 `Action.Save` 键，值为「保存」。

## 制作另一种游戏文本版本

以英文为例。请为目标语言新建独立的工作目录，始终保留原语言的完整备份。

1. 在游戏包内检查上表路径。用 [AssetCatalog.cs](../PalEditor/Assets/AssetCatalog.cs) 中 `ChineseText` 的引用找到 10 张表，核对每对文件。它们涵盖技能名称和描述、帕鲁名与称号、长介绍与首次激活介绍、物品、NPC、建筑和科技名称。
2. 将 `ChineseText` 常量值改为 `@"Pal\Content\L10N\en\Pal\DataTable\Text"`，也可把该符号重命名为 `LocalizedTextDirectory` 并同步所有引用。保留非文本表原有路径。`ContentDirectories` 同时服务于 `SyncMap` 和 [ExportPlanner](../PalEditor/Export/ExportPlanner.cs)。同步调整 [AssetCatalogTests](../PalEditor.Tests/AssetCatalogTests.cs) 和 [ExportPlannerTests](../PalEditor.Tests/ExportPlannerTests.cs) 的目标路径断言，保留双文件和共享路径检查。
3. 在干净目录构建并配置本机游戏、Oodle 及匹配的 USMAP。程序根目录的映射优先于 `Seed/Mappings.usmap`。初次启动仍可能读到原语言的种子。先执行「从游戏同步版本」，检查无遗漏，再核对新提取的 `Asset/en`。这一步之前不要保存或导出。
4. 按 [启动资源更新流程](../Agent.md#更新随仓库提供的启动资源) 用 [New-Seed.ps1](../tools/New-Seed.ps1) 生成候选目录。核实语言、文件对和映射后，在目标语言分支更新 `PalEditor/Seed`，重新构建到空目录。保持三页离线启动和其他模块按需提取。不要沿用旧 `Asset/zh`、`Asset/en` 或快照。
5. 表之间用原始行 ID 关联。保持 `RowName`、`FName`、`None`、`WazaType`、枚举前缀、文本键和命名空间原样。保留 `{EffectValue1}` 等占位符、颜色标记和换行。检查 [ItemInfo.cs](../PalEditor/ItemInfo.cs) 和 [TechInfo.cs](../PalEditor/TechInfo.cs) 对未翻译占位文本的识别。缺少翻译时显示可追踪的 ID，避免将回退文本写回原表。
6. 选同一行完成搜索、改名、保存、重开、还原和导出。在独立目录打开 Pak，检查目标语言路径、文件对和写入值。分别测单模块与批量导出。帕鲁单模块导出会跳过共享首次激活介绍，批量导出会包含它。最后切换游戏语言验证效果，同时检查其他语言未被意外覆盖。

**将来增加运行时切换时**，应先把静态初始化的 `ContentDirectories` 和 `SyncMap` 改成按语言生成的映射，再按游戏版本和语言隔离缓存及快照。切换时处理未保存更改，重建名称索引、选择器和模块加载状态。只改变系统区域设置会留下旧语言索引和错误的导出路径。

## English instructions

### Choose a layer

The UI and bundled game text currently use Simplified Chinese. You can translate the UI independently of game content. Numeric gameplay tables usually apply across languages. The application has no runtime language selector.

**Keep the storage names intact.** [AssetStore](../PalEditor/Assets/AssetStore.cs) reads edited files from `Asset/zh` first, extracted originals from `Asset/en` next and bundled originals from `Seed/en` last. Any of them can contain Chinese or English. Old JSON snapshots in `Asset/vm` can restore text in a previous language.

### Translate the UI

- Start in [MainWindow.xaml](../PalEditor/MainWindow.xaml), [Features](../PalEditor/Features), [Controls](../PalEditor/Controls) and [Themes](../PalEditor/Themes). Include [help text](../PalEditor/HelpGuideCatalog.cs), dialogs, converters, validation messages and labels built in C#.
- Search for `SelectedBaseCampSubTab`, `SelectedShopSubTab` and `SelectedEquipmentSubTab`. Some routing and filters compare Chinese labels directly. Move those decisions to stable keys or enums before translating captions. Retain binding paths, property names, commands, settings keys and persisted identifiers.
- Introduce resource dictionaries or .resx incrementally. The XML example above illustrates a proposed WPF resource key. Bind the button's content to `{DynamicResource Action.Save}` and keep its existing command. Load a fallback dictionary before locale overrides. Test long strings, fonts, line wrapping, diacritics and decimal separators. [DisplaySort](../PalEditor/Util/DisplaySort.cs) currently favors CJK characters. Preserve ID search and the existing on-disk numeric format.

### Target a different game language

1. Use the language table above and check all ten text pairs in your archive. For English use `Pal\Content\L10N\en\Pal\DataTable\Text`. The Japanese sample, モコロン, came from `Pal\Content\Pal\DataTable\Text` without an L10N segment. Preserve spelling and case.
2. On a separate branch, change `ChineseText` in [AssetCatalog.cs](../PalEditor/Assets/AssetCatalog.cs) to the intended directory. Keep non-text paths intact. Both `SyncMap` and [ExportPlanner](../PalEditor/Export/ExportPlanner.cs) rely on `ContentDirectories`. Update the expected paths in [AssetCatalogTests](../PalEditor.Tests/AssetCatalogTests.cs) and [ExportPlannerTests](../PalEditor.Tests/ExportPlannerTests.cs).
3. Build in a clean folder. Configure the game archive, Oodle and a matching USMAP. A root-level USMAP overrides the bundled one. The initial seed may still be Chinese. Run **从游戏同步版本** (Sync from game) before saving or exporting. Check for skipped files and inspect the refreshed `Asset/en` text.
4. Run the following PowerShell 7 command from the repository root with your own paths. The [script](../tools/New-Seed.ps1) copies only current startup pairs and the supplied mapping into a new destination. Verify the language and IDs, replace `PalEditor/Seed` on your language branch and build again in an empty directory. Keep the original language workspace separate.

```powershell
.\tools\New-Seed.ps1 -RuntimeDirectory 'D:\PalTest' -MappingsFile 'D:\PalDump\Mappings.usmap' -Destination '.\artifacts\Seed'
```

5. Join tables by stable IDs. Preserve `RowName`, `FName`, `None`, `WazaType`, enum prefixes, text namespaces, keys, placeholders such as `{EffectValue1}`, markup and line breaks. Review placeholder checks in [ItemInfo.cs](../PalEditor/ItemInfo.cs) and [TechInfo.cs](../PalEditor/TechInfo.cs). Display a stable ID when a translation is missing and keep that fallback out of the saved text.
6. Test offline startup and first access to an uncached module. Search for the same row by name and ID. Edit, save, reopen, restore and export it. Inspect the Pak for correct paths, pairs and values. Test both single and batch exports. The single Pal export omits the shared first-activation description, while the batch includes it. Verify the result in the target game language and check another language for unintended changes.

For a future live selector, generate the currently static path maps per language. Isolate caches and snapshots by game version and locale, handle unsaved edits, then rebuild lookup indexes, picker contents and module state. Changing the process culture alone leaves previous data and output paths in use.
