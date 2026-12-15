# PalEditor

[简体中文](README.md) · [English](README.en.md) · [本地化 / Localization](docs/Localization.md)

PalEditor 是面向《幻兽帕鲁》（Palworld）单机玩家和服务器维护者的 Windows 模组编辑器。它读取游戏的 Unreal 数据表和蓝图，提供中文编辑界面，把修改导出为 Pak 文件。编辑器不直接修改游戏主包或存档。

[快速开始](#快速开始) · [从源码构建](#从源码构建) · [更新游戏后](#更新游戏后) · [开发与 AI 维护指南](Agent.md) · [反馈问题](https://github.com/KirachiZY/PalEditor/issues)

## 可以编辑什么

| 入口 | 可修改的内容 |
| --- | --- |
| 词条、伙伴技能、技能 | 被动效果、手术台价格、伙伴冷却和消耗、技能参数 |
| 帕鲁、NPC、配种 | 种族值、名称、掉落、技能习得、配种组合 |
| 怪物分布 | 生成器、刷新权重、出现时间、等级和数量 |
| 基地、建筑 | 终端等级、最大帕鲁数量、建造需求和材料 |
| 帕鲁商店、物品商店、物品 | 商品、价格、库存、抽选和物品属性 |
| 亲密度、科技、竞技场 | 等级阈值、解锁条件、点数成本和 NPC 队伍 |

### 先了解资源从哪里来

随源码提供 **16 对启动资源** 和匹配的 `Mappings.usmap`。词条、技能和帕鲁三页可以离线使用。物品名称、物品 ID、伙伴被动绑定等共享表也包含在这 16 对里。伙伴主动技能页会另外读取数据库。

首次进入其他模块时，PalEditor 从本机游戏主包按需提取所需文件。如果没打开过某一页，批量导出选中它也会触发初始化。怪物分布先显示数据表里的列表，选择具体生成器才读取对应蓝图。读取过的文件保存在本地，再次访问时优先使用已有副本。

## 语言与本地化

当前界面和内置游戏文本为简体中文。游戏资源路径使用 `zh-Hans`。程序目录中的 `Asset/zh` 存放编辑副本，`Asset/en` 存放本机提取的原版，两者都可能包含中文。请勿通过改名切换语言。

[中英双语本地化指南](docs/Localization.md) 说明如何翻译 WPF 界面、制作其他语言的游戏文本版本，以及如何核对导出 Pak 的语言路径。当前没有运行时语言切换功能。

## 快速开始

1. 在 Windows 64 位系统安装 [.NET 8 桌面运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/8.0)。拿到编译好的程序后，请完整解压到可写的新目录并运行 `PalEditor.exe`。如果下载的是 GitHub 源码，先按下文构建。
2. 在「设置」中选择「自动识别」，或填写 Steam 版游戏的 `…\steamapps\common\Palworld\Pal\Content\Paks` 目录。请选包含 `Pal-Windows.pak` 的目录。
3. 第一次尝试可在「帕鲁编辑」里选择一条记录，记下 ID 和生命种族值，修改一个数值，移开输入焦点再保存。重新打开编辑器，按 ID 检查数值。
4. 保持「直接导出到该路径」关闭，先导出到单独的测试目录。核对文件后，在已备份存档的测试环境中加载。多人环境请按模组影响范围核对服务端和客户端的配置。

**保存和导出是两个操作。** 保存更新本地编辑副本，导出才会生成游戏可以加载的 Pak。批量导出支持分别打包和合并打包，怪物分布只能单独打包。多个 Pak 覆盖同一张表时，请先排查冲突。

> 开启直接导出后，生成的文件会写入游戏目录。「删除已安装Mod」会删除该目录下所有带 `kzy_` 前缀的 Pak，包括以前导出的文件。需要撤回一次改动时，先移走对应文件并保留备份。

## 从源码构建

需要 Windows、Git 和支持 `net8.0-windows` 的 .NET SDK。项目使用 C# 和 WPF。可用 Visual Studio 打开 [PalEditor.sln](PalEditor.sln)，也可在 PowerShell 中执行以下命令。

```powershell
git clone https://github.com/KirachiZY/PalEditor.git
Set-Location PalEditor
dotnet restore .\PalEditor.sln
dotnet test .\PalEditor.sln -c Release --no-restore
dotnet build .\PalEditor\PalEditor.csproj -c Release --no-restore
& .\PalEditor\bin\Release\net8.0-windows\PalEditor.exe
```

### 完整功能所需的本地文件

基础构建、自动测试和三个内置页面都不需要完整游戏或 Unreal Engine 源码。下列工具由使用者从自己有权使用的安装中提供，仓库里没有这两个文件。

| 文件 | 用途 | 构建前放置位置 |
| --- | --- | --- |
| `oo2core_9_win64.dll` | 解压本机游戏主包，供动态模块和版本同步使用 | `PalEditor\Util\oo2core_9_win64.dll` |
| `UnrealPak.exe` 及运行所需依赖 | 导出模组，打包环境以 Unreal Engine 5.1.1 为基准 | `PalEditor\Tools\UnrealPak.exe` |

构建会把上表中的两个文件复制到程序目录。也可以在构建后直接放到 `PalEditor.exe` 旁。如果使用的 UnrealPak 依赖其他 DLL，请一并提供其运行环境。切勿把本地工具或完整主包提交到仓库。

## 更新游戏后

1. 退出编辑器，备份存档和已导出的 Pak，并复制程序目录里的 `Asset` 和 `setting.config`。初次使用时这些文件可能尚未生成。
2. 检查编辑器的映射和游戏版本是否匹配。点击「从游戏同步版本」会覆盖内置表的本地副本和已缓存配表，**不会自动更新 USMAP**。主包结构有变化时需要先做[版本适配](Agent.md#跟进游戏更新)。
3. 有历史快照时再点击「同步历史更改」。该操作从原版恢复工作区并尝试重放已有 JSON。并非每个字段都有独立快照，特别要复核伙伴技能和自定义记录。
4. 核对修改，重新导出，再用测试存档验证。

| 现象 | 先检查 |
| --- | --- |
| 能打开三页，其他页提示资源缺失 | 主包目录、Oodle 文件、游戏版本，然后重新进入目标页 |
| 表为空、字段不对或提示资源不成对 | 备份后核对映射和同名 `.uasset` / `.uexp`。旧目录根部的 `Mappings.usmap` 会优先于 `Seed` 中的映射 |
| 找不到打包工具 | 检查 `PalEditor.exe` 旁的 `UnrealPak.exe`、相关运行库和输出目录权限 |
| 修改后游戏未生效 | 检查最终导出的 Pak、安装目录和其他覆盖同一资源的模组 |

## 依赖与来源

| 上游项目 | 本项目的使用方式 |
| --- | --- |
| [CUE4Parse](https://github.com/FabianFG/CUE4Parse) | NuGet 1.2.2，读取 Pak 索引和文件。上游采用 Apache-2.0 |
| [UAssetAPI](https://github.com/atenfyr/UAssetAPI) | 解析、修改、写回 Unreal 资产及读取 USMAP。仓库沿用已验证的本地构建 `PalUasset.dll`，程序集文件版本 1.0.2.0。[MIT 许可](licenses/UAssetAPI.txt) |
| [Unreal Engine 5.1.1](https://github.com/EpicGames/UnrealEngine/tree/5.1.1-release) | 对应的引擎源码与 UnrealPak。访问 GitHub 仓库需要按 [Epic 官方说明](https://www.unrealengine.com/en-US/ue-on-github) 关联账户并接受邀请。[5.1.1 版本公告](https://forums.unrealengine.com/t/5-1-1-hotfix-released/765638) |
| [Newtonsoft.Json](https://github.com/JamesNK/Newtonsoft.Json) · [ZstdSharp](https://github.com/oleg-st/ZstdSharp) | JSON 快照、设置及压缩数据支持 |
| [Costura.Fody](https://github.com/Fody/Costura) · [XAML Behaviors for WPF](https://github.com/microsoft/XamlBehaviorsWpf) | 依赖打包与 WPF 交互 |
| [xUnit](https://github.com/xunit/xunit) | 回归测试 |

准确的包版本见 [主项目](PalEditor/PalEditor.csproj) 和 [测试项目](PalEditor.Tests/PalEditor.Tests.csproj)。本仓库保留原项目的 [CC0 1.0](LICENSE)。第三方库、游戏数据、图像、映射与引擎工具各自的权利和许可独立于项目代码。PalEditor 是社区项目，与游戏及引擎官方无隶属关系。

## 参与维护

从 [Agent.md](Agent.md) 开始，里面有目录索引、模块接入步骤、版本升级与验证流程。反馈问题时请提供游戏版本、模块、记录 ID、操作步骤、预期结果和实际结果。请勿附带个人配置、账户信息、完整游戏文件或私人存档。
