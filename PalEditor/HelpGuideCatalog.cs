using System.Collections.ObjectModel;

namespace PalEditor
{
    /// <summary>使用说明各模块文案目录（富文本段落）。</summary>
    public static class HelpGuideCatalog
    {
        public static ObservableCollection<HelpModuleItem> CreateAll()
        {
            var list = new ObservableCollection<HelpModuleItem>
            {
                Module("overview", "主要说明", "加载、保存与还原", "#FF6B6B", "/photo/疑惑.png",
                    HelpParagraph.Body("PalEditor 自带词条、技能和帕鲁所需的配表。其他模块首次访问时读取本机游戏，怪物分布在选中生成器后才提取相应蓝图。"),
                    HelpParagraph.Body("首次使用时，在设置中自动识别或填写游戏的 Paks 目录。已有缓存时，切换页面不会覆盖你的修改。"),
                    HelpParagraph.Body("保存会更新本地编辑副本。导出后先在独立目录检查 Pak，再用测试存档验证。"),
                    HelpParagraph.Warn("还原会放弃对应修改。更新游戏、同步配表或测试自定义内容前，请备份工作区和存档。")),

                Module("passive", "词条编辑", "帕鲁词条被动和伙伴技能被动编辑", "#FF6B6B", "/photo/基拉祈期待.png",
                    HelpParagraph.Tip("加入帕鲁手术台：勾选后该词条会出现在手术台；手术台价格是改造消耗的点数，即使为 0 只要勾选也会出现。不勾选则不会出现，与价格无关。"),
                    HelpParagraph.Strong("动态描述渲染方法"),
                    HelpParagraph.Body("效果值占位符：{EffectValue1}/{EffectValue2}/{EffectValue3}"),
                    HelpParagraph.Of(
                        HelpRun.Body("自动染色规则：正值"),
                        HelpRun.Tip("蓝色"),
                        HelpRun.Body("/负值"),
                        HelpRun.Warn("红色")),
                    HelpParagraph.Body("手动染色标签：<NumBlue_13>蓝色文本</NumBlue_13>  <NumRed_13>红色文本</NumRed_13>"),
                    HelpParagraph.Body("对于攻击/防御/工作速度，无描述默认按效果值描述，例如卓绝技艺"),
                    HelpParagraph.Blank(),
                    HelpParagraph.Of(
                        HelpRun.Warn("伙伴被动和词条被动的模板不一样；"),
                        HelpRun.Body("效果类型是生效之后可以作用的对象，而触发类型是什么情况下能触发效果")),
                    HelpParagraph.Body("词条的获取方式有随机化、帕鲁天生拥有、手术台，共 3 种修改方式"),
                    HelpParagraph.Blank(),
                    HelpParagraph.Warn("移除包含自定义词条的模组后，存档中可能留下只有名称的词条。请先保留存档和原来的 Pak，在副本中处理。")),

                // —— 伙伴技能：按文档完全替换 ——
                Module("partner", "伙伴技能", "主动触发的帕鲁伙伴技能效果", "#FF6B6B", "/photo/基拉祈期待.png",
                    HelpParagraph.Warn("附魔与附加效果状态表现是不一样的：游戏伤害边上的图标是效果附加的体现，击中效果是武器附魔的体现"),
                    HelpParagraph.Body("技能效果值、威力的单位与技能一致；所有技能都有一个基础冷却，如果编辑了覆盖，则按覆盖的冷却来，效果时长同理"),
                    HelpParagraph.Body("伙伴技能描述依然符合占位符替换"),
                    HelpParagraph.Tip("Boss 个体和普通个体可以编辑出不同的效果")),

                // —— 帕鲁编辑：还原原文，去掉「编辑帕鲁基础参数…」行，按文档补充 ——
                Module("pal", "帕鲁编辑", "种族值、掉落、掌握技能与介绍", "#4EA1FF", "/photo/开心.png",
                    HelpParagraph.Body("帕鲁掉落物品中,世界树遗物无法通过肢解手段获取"),
                    HelpParagraph.Of(
                        HelpRun.Warn("一定要注意帕鲁的品类，有 Boss 和捕食者，他们不是一样的参数；"),
                        HelpRun.Body("每只帕鲁有不同类型，Boss，捕食者，普通的是不一样的，要注意")),
                    HelpParagraph.Tip("尺寸不是体型，影响踩踏等级"),
                    HelpParagraph.Body("有些帕鲁没名字，且参数都是-1的，那些是未实装的"),
                    HelpParagraph.Of(
                        HelpRun.Body("帕鲁的默认被动如果加了自己新加的词条，那一定要和词条导出的pak一起使用才会生效，总之"),
                        HelpRun.Strong("编辑过啥导出啥"),
                        HelpRun.Body("就不会出错"))),

                // —— 配种编辑：第一行保留，第二行按文档改，第三行去掉「不区分…」后文 ——
                Module("combi", "配种编辑", "配种覆盖", "#26DE81", "/photo/基拉祈震惊.png",
                    HelpParagraph.Of(
                        HelpRun.Body("这里的配种编辑记录会"),
                        HelpRun.Strong("覆盖默认的配种结果"),
                        HelpRun.Body("，例如自带的配种计算值出来的结果是A，但是这里有一个表格的配种结果计算出来的是B，则游戏中配种结果是B")),
                    HelpParagraph.Warn("配种规则最好不要有重复的父母代，位置互换也不行，不然随机生效"),
                    HelpParagraph.Body("父母与子代请用下拉框搜索选择（支持中文名/内部名）"),
                    HelpParagraph.Body("父母顺序无影响，爸爸为A妈妈为B生出C，在游戏中用A妈妈B爸爸也能生出C")),

                // —— 怪物分布：按文档只说明权重 ——
                Module("spawner", "怪物分布", "野外刷新与权重", "#26DE81", "/photo/疑惑.png",
                    HelpParagraph.Warn("怪物分布改版需要单独导出；与其他编辑导出先后无要求，会自动在导出时拼接"),
                    HelpParagraph.Body("分布列表里的权重决定生成器出现概率，权重越高，越容易出现对应生成器"),
                    HelpParagraph.Warn("不可重复出现的消失之后再也不会出现；如果游戏原本初始不出现，则永不出现")),

                // —— 商店编辑 ——
                Module("shop", "商店编辑", "随机商店说明", "#4EA1FF", "/photo/平淡.png",
                    HelpParagraph.Body("商店编辑主要用于调整随机商店：货架上会出现哪些商品、抽到的权重与价格等"),
                    HelpParagraph.Tip("商店抽选指的是一个商店目标随机到的商店，一般是 1 对 1"),
                    HelpParagraph.Of(
                        HelpRun.Body("帕鲁商店可以卖 NPC"),
                        HelpRun.Body("；"),
                        HelpRun.Warn("物品商店价格单位和物品有关，请了解游戏之后修改"))),

                Module("export", "设置与导出", "路径、同步与打包", "#B388FF", "/photo/猫猫大头.png",
                    HelpParagraph.Of(
                        HelpRun.Body("游戏路径应指向 "),
                        HelpRun.Path(@"...\steamapps\common\Palworld\Pal\Content\Paks"),
                        HelpRun.Body("。首次提取需要本机的 Oodle 组件，导出使用内置打包器，也可使用本机 UnrealPak.exe。")),
                    HelpParagraph.Body("批量导出可以分别打包，也可将多个模块合并。怪物分布只支持单独打包。不同模组修改相同的数据表时，请检查是否冲突。"),
                    HelpParagraph.Warn("勾选直接导出后，Pak 会写入你指定的游戏目录。删除已安装 Mod 会删除该目录里所有以 kzy_ 开头的 Pak 文件。"),
                    HelpParagraph.Strong("游戏更新后"),
                    HelpParagraph.Body("先确认映射和游戏版本匹配，再备份 Asset 目录和 setting.config。从游戏同步版本会覆盖启动表和本机已使用的资源，不会生成新的映射文件。"),
                    HelpParagraph.Body("同步历史更改会尝试把以前保存的快照写回当前配表。部分字段没有独立快照，请逐项核对并重新导出。")),
            };

            return list;
        }

        private static HelpModuleItem Module(
            string id, string title, string tagline, string accent, string image,
            params HelpParagraph[] paragraphs)
        {
            var item = new HelpModuleItem
            {
                Id = id,
                Title = title,
                Tagline = tagline,
                AccentHex = accent,
                ImagePath = image,
            };
            foreach (var p in paragraphs)
                item.Paragraphs.Add(p);
            return item;
        }
    }
}
