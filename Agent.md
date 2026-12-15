# PalEditor 开发与 AI 维护指南

本文件供接手项目的开发者和 AI 编程助手使用。先读 [README](README.md) 确认环境、游戏版本和本地工具，再按要修改的功能找入口。请把自动测试、实际导出测试和游戏内验证分别记录。

## 开始一次修改

1. 在仓库根目录执行 `git status --short --branch`。保留已有改动，找出本次任务涉及的模块、数据表、快照和输出文件。
2. 在 Windows 上运行 `dotnet test .\PalEditor.sln -c Debug`，记录基线。已有警告与本次引入的错误分开处理。
3. 写出一个可复现的例子，包括记录 ID、原值、新值和预期结果。优先把可独立验证的规则放进 `PalEditor.Tests`。
4. 按最短路径完成一项修改，验证读取、编辑、保存、重开、还原和导出。涉及旧数据时，另外验证一次快照重放。
5. 交接时列出变化的文件、执行过的命令、验证结果、未覆盖的场景和已知限制。不要把只通过编译写成已进游戏验证。

## 代码地图

以下路径均相对 [PalEditor/](PalEditor/)。

| 要解决的问题 | 先看这里 | 关键行为 |
| --- | --- | --- |
| 启动、旧目录迁移、视图绑定 | `App.xaml.cs`、`MainWindow.xaml(.cs)`、`MainViewModel.cs` | 窗口创建共享视图模型，命令入口保持稳定 |
| 首次加载、页签切换 | `Workspace/MainViewModel.Loading.cs`、`MainViewModel.Navigation.cs` | `ReloadWorkspace`、`EnsureModule` 和 `TrySelectTab` 决定何时初始化 |
| 游戏内路径和表名 | `Assets/AssetCatalog.cs`、`Util/GamePakSync.cs` | `ContentDirectories` 登记固定资源，`SyncMap` 生成双文件索引 |
| 启动与动态依赖 | `Assets/ModuleAssets.cs`、`LocalGameAssets.cs` | `Startup` 固定三页，`Required` 包含只读索引。缓存命中时无需打开游戏主包 |
| 原版、编辑版与映射 | `Assets/AssetStore.cs`、`Util/AssetMask.cs`、`Util/AssetVault.cs` | 选择读取层、转换路径、调用 UAssetAPI |
| 字段、列表与筛选 | `Features/<模块>/`、项目根目录的 `*Item.cs`、`*Info.cs` | `*Rows.cs` 处理表行转换，`MainViewModel.*.cs` 协调选择、模型与命令 |
| 共享界面 | `Workspace/EditorTab.cs`、`Themes/EditorResources.xaml`、`Controls/PickerView.xaml` 和 `Controls/SearchPicker.cs` | 复用资源字典及选择器，避免每页各建一份索引 |
| 历史修改 | `Assets/SnapshotPaths.cs`、`SnapshotReader.cs`、`Workspace/MainViewModel.SnapshotReplay.cs` | 读取 JSON，按 ID 重放到当前资产，最后刷新视图 |
| 保存、批量导出 | `Workspace/MainViewModel.Export.cs`、`Export/ModuleCatalog.cs`、`Export/ExportPlanner.cs` | 先准备所选模块，再保存，再计算实际需要打包的文件 |
| Pak 生成 | `Util/PakBatchExporter.cs`、`Util/PakPacker.cs` | 恢复游戏内目录和原名，默认用 PakV3Writer 写包，本机有 UnrealPak 时优先使用 |

当前有 14 个顶层页签和 15 个可保存模块。基地与建筑、帕鲁商店与物品商店、亲密度与科技共用页面。设置与使用说明不导出。修改页签顺序时，同步检查导航索引、子页选择和加载失败后的设置页跳转。

### 前端维护

- 页面布局优先放在 `Features/<模块>/*Tab.xaml`，通用样式放在 `Themes/EditorResources.xaml`，顶层窗口负责组合和导航。保持现有命令、绑定名称和数据上下文稳定。
- 七类选择器共用 `PickerView.xaml` 和 `SearchPicker<T>`。新增类型先看 `Controls/Pickers.cs`，只定义 ID 属性、显示名、搜索和清空规则。技能查找可匹配行名，写回必须用 `WazaType`。关闭时释放过滤列表，切页后需要重新订阅集合变化。
- 更新 [PickerTests.cs](PalEditor.Tests/PickerTests.cs)，检查中文名和 ID 搜索、双向绑定、空项、卸载重载。在真实窗口中另测滚动、点击外部关闭和切页重开。
- 涉及翻译时先读[本地化指南](docs/Localization.md)。区分界面词条、内部 ID、游戏文本和本地缓存，避免全仓库字符串替换。

## 数据如何流转

```text
游戏主包 → GamePakSync.Source → Asset/en ─┐
随程序提供的 Seed/en ─────────────────────┼→ AssetStore → AssetVault → 表行与编辑模型
用户保存的 Asset/zh ──────────────────────┘                         │
                    保存 ← 编辑模型 → Asset/zh 和适用的 Asset/vm 快照
                    导出 → ExportPlanner → PakBatchExporter → PakPacker → PakV3Writer 或本机 UnrealPak
```

- **路径优先级**为编辑副本 `Asset/zh`、已同步原版 `Asset/en`、内置原版 `Seed/en`。`zh` 和 `en` 是历史目录名。代码使用 `Asset\Editor\…` 等逻辑名，物理路径由 `AssetMask` 转换。不要凭混淆文件名推测游戏内路径。
- **每对文件必须来自同一层。** 缺少一半时停止并报告。绝不能把编辑过的头文件与原版导出数据拼接。保存后应使用相同映射重新读取。
- **共享依赖与导出文件分别维护。** 例如，帕鲁掉落选择器要读取物品名称和 ID。修改帕鲁不会因此把整张物品表打进模组。
- **保留只读字段。** 更新现有行使用原行名和类型，保留未建模属性、枚举宽度、数组余项、未知尾部和对象引用。新增行优先克隆同版本模板并重新绑定目标资产中的 FName。
- **避免重复初始化。** 只有成功加载后才登记 `_initialized`。缺少路径时允许修复并重试。切回已编辑的页面不能重新读取原版而覆盖内存修改。
- **快照不是完整备份。** 检查 `SnapshotModules` 与各 `Replay*` 方法。某些共享字段和伙伴主动数据没有独立 JSON，改变快照结构时保留旧数据的读取路径。

## 修改已有字段

以帕鲁属性为例，先找到 `MonsterItem.cs` 的属性和 `Features/Monster/MonsterTab.xaml` 的绑定，再看 `MonsterRows.cs` 中对应的读取与写回分支。搜索 `SaveMonsterCore`、`ReplayMonsters` 和 `ModuleId.Monster`，确认保存、重放及打包使用的是同一条记录。

1. 区分 UI 显示值、内部 ID、表属性类型，明确空值和 `None` 的含义。数字序列化沿用现有文化无关的转换方式。
2. 修改模型及其变更通知。处理输入校验，计算属性尽量用 `Mode=OneWay`。特别检查 WPF 的 `Run.Text` 默认双向绑定。
3. 同时覆盖读取和写回路径。如果字段保存在其他表中，核对共享索引、脏标记、还原范围、批量依赖和快照路径。
4. 用同一行 ID 验证往返，核对相邻行和未修改字段。只读过滤器不应触发写盘或扩大导出范围。

## 新增模块

1. 在 `AssetCatalog` 中登记逻辑资源名及游戏内目录，确保 `.uasset` 和 `.uexp` 有唯一映射。需要新的物理分类时补充 `AssetMask.Categories`，避免改变已有文件的映射。
2. 在 `ModuleCatalog` 增加稳定的 `ModuleId`、标题、文件名前缀和输出文件。把加载所需的额外索引登记在 `ModuleAssets.Required`。一般保持三项 `Startup` 不变。
3. 在 `Features` 下添加行转换、视图模型分部文件及页面。接入 `EnsureModule`、导航、命令、`SaveInitializedModule` 和模块级还原。未访问时不提取资源。
4. 需要跨版本保留的字段加入 `SnapshotPaths` 和回放逻辑。先测试没有旧快照、缺少新增字段、记录被删除三种情况。
5. 在 `ExportPlanner` 处理可选或动态文件。为单独、分别和合并打包补齐断言。失败时不要显示导出成功。
6. 更新使用说明、README 和测试。资源名、枚举和映射变更要单独说明对旧工作目录的影响。

## 跟进游戏更新

### 读取新版本

1. 保留上一版程序、映射、启动表和测试快照。在单独目录使用新版本游戏主包及同版本的 USMAP。请勿在日常编辑目录中做首次迁移。
2. 先核对 `AssetCatalog.SyncMap` 中的路径和本地化目录。检查代表性表能否解析成预期的 `DataTableExport`。仅仅能打开 UAsset 不代表字段可编辑。若表退化为 `RawExport`，先排查映射、引擎版本和表结构。
3. 对比字段类型、数组长度、默认值、枚举底层宽度、行 ID 和引用关系。先验证不改值的读取与回写，再只修改一个值并重新打开。记录意外的字节差异并排查原因。
4. 选择「从游戏同步版本」只会刷新启动表和已使用的资源，不能生成新映射。程序根目录的 `Mappings.usmap` 优先于 `Seed/Mappings.usmap`，隔离测试时确保加载了预期文件。

### 更新随仓库提供的启动资源

同一套表名和分类下，使用干净程序目录完成一次成功的「从游戏同步版本」。确认没有跳过文件，再在仓库根目录使用 PowerShell 7 运行以下脚本。请将两个示例输入路径改为实际路径。

```powershell
.\tools\New-Seed.ps1 -RuntimeDirectory 'D:\PalTest' -MappingsFile 'D:\PalDump\Mappings.usmap' -Destination '.\artifacts\Seed'
```

[脚本](tools/New-Seed.ps1) 按现有 `PalEditor/Seed/en` 的相对路径从 `Asset/en` 筛选双文件，核对每一份副本的 SHA-256。目标目录必须尚不存在。脚本不会读取 `Asset/zh`，也不会覆盖仓库里的旧表。哈希一致只说明复制正确，仍需验证版本和字段语义。

检查候选目录后，在单独的开发分支中更新 `PalEditor/Seed`，配套提交 `Mappings.usmap`。如果启动依赖、类型或路径有变化，先调整 `ModuleAssets.SeedFiles` 的来源及目录映射，按新依赖准备表，不能直接沿用旧文件名清单。用 `LocalGameAssetsTests.SeedContainsOnlyStartupDependencies` 核对最终集合。当前基线是 16 对资源和一份映射。

### 容易破坏兼容性的地方

- 词条与伙伴技能共用参数和文本。先处理数据库分叉，再写回绑定。首次打开伙伴主动页不能重置已经编辑的被动组。
- 基地任务曾从单个 Name 变成 Name 数组。目前界面只编辑首项，保留其余候选。改选择器时应同时测试空数组和多候选。
- 怪物分布以表建立列表，选中后加载同名 Sheets 蓝图。按生成器分组并按行名排序。`SpawnerSheetsBpIO` 处理未版本化属性、零值掩码和未编辑的前后数据。遇到未知布局要停止写入，避免用推测的偏移覆盖原数据。
- 怪物分布仅单独打包。必须在保存后计算本次修改的蓝图集合，否则首次导出会漏文件。还原后确认修改清单也被清理。

## 验证和交付

```powershell
dotnet restore .\PalEditor.sln
dotnet test .\PalEditor.sln -c Debug --no-restore
dotnet test .\PalEditor.sln -c Release --no-restore
git diff --check
git status --short
```

| 检查范围 | 怎么验收 |
| --- | --- |
| 纯源码环境 | 无游戏、无 Oodle 及 UnrealPak 也能构建和运行测试。三页可读取，其他页面缺资源时有提示 |
| 本地游戏环境 | 首次打开 NPC、商店、基地与点数子页，验证按需提取。切回页面保留未保存值，重启命中缓存 |
| 数据回归 | 选一行改值，保存后重开，核对 ID、类型、其他行、单模块还原及历史重放 |
| 导出 | 在隔离目录分别测试单独、合并、按模块打包。用读取工具核对包内路径、非空双文件和修改值，确认未带入只读依赖 |
| 真实游戏 | 关闭直接导出，使用测试存档和独立服务器验证。说明验证过的版本及未测试的范围 |

仓库不接收运行时缓存、用户设置、游戏主包、私人存档、访问令牌、Oodle 或 UnrealPak。不要将本机完整 `bin` 目录当成可公开的发行版。生成发布文件时使用干净目录，核对第三方组件的分发条件。

## 给 AI 的任务示例

> 请先读 Agent.md。为帕鲁页加一个只读筛选项，只显示带传说掉落的记录。沿用已有筛选、名称搜索和数据模型，不增加启动资源。验证筛选开关不会改变行 ID、未保存修改或导出范围。运行 Debug 和 Release 测试，列出需要我手动验证的界面操作。

换成其他任务时，请写清改动的模块、要保留的行为、最小测试数据和验收标准。必要时补充你实际使用的游戏版本与错误信息。
