namespace PalEditor.Util
{
    /// <summary>启动阶段 Asset 迁移结果，供 MainViewModel 决定是否自动同步 vm。</summary>
    public static class AssetStartupState
    {
        /// <summary>
        /// 仅当「更新包投放了明文 Editor/Origin 资源」且「存在 vm JSON」时为 true。
        /// 消费一次即清除，保证单次进程内只自动同步一次。
        /// </summary>
        public static bool PendingAutoSync { get; set; }

        public static bool ConsumePendingAutoSync()
        {
            if (!PendingAutoSync) return false;
            PendingAutoSync = false;
            return true;
        }
    }
}
