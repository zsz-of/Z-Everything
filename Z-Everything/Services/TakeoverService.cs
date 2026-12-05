using ZEverything.Config;
using ZEverything.Models;
using ZEverything.Repos;

namespace ZEverything.Services;

/// <summary>接管开关 + Windows 索引开关的互斥状态机。</summary>
public sealed class TakeoverService
{
    private readonly ConfigStore _configStore;
    private readonly SearchProtocolStore _protocolStore;
    private readonly IndexServiceManager _indexManager;

    public TakeoverService(
        ConfigStore configStore,
        SearchProtocolStore protocolStore,
        IndexServiceManager indexManager)
    {
        _configStore = configStore;
        _protocolStore = protocolStore;
        _indexManager = indexManager;
    }

    public bool IsTakenOver => _protocolStore.IsTakenOver();

    public bool CanEnableIndex => !IsTakenOver;

    public IndexStateSnapshot IndexState => _indexManager.GetState();

    public (bool CanEnable, string Reason) CheckCanTakeOver()
    {
        var state = _indexManager.GetState();
        if (!state.IsFullyDisabled)
        {
            return (false, "请先关闭 Windows 索引（WSearch 已禁用且已停止），再启用接管。");
        }

        return (true, string.Empty);
    }

    public bool Enable(out string message)
    {
        var (canEnable, reason) = CheckCanTakeOver();
        if (!canEnable)
        {
            message = reason;
            return false;
        }

        try
        {
            _protocolStore.TakeOver();
            var config = _configStore.Load();
            config.TakeoverEnabled = true;
            _configStore.Save(config);
            message = "已接管 search: 与 search-ms: 搜索协议。";
            return true;
        }
        catch (Exception ex)
        {
            message = $"接管失败：{ex.Message}";
            return false;
        }
    }

    public bool Disable(out string message)
    {
        try
        {
            _protocolStore.Restore();
            var config = _configStore.Load();
            config.TakeoverEnabled = false;
            _configStore.Save(config);
            message = "已取消接管，搜索协议已还原。";
            return true;
        }
        catch (Exception ex)
        {
            message = $"取消接管失败：{ex.Message}";
            return false;
        }
    }

    public bool SetIndex(bool enable, out string message)
    {
        if (enable && !CanEnableIndex)
        {
            message = "请先取消接管，再启用 Windows 索引。";
            return false;
        }

        var success = _indexManager.SetIndex(enable);
        message = success
            ? (enable ? "Windows 索引已启用。" : "Windows 索引已禁用。")
            : "操作失败：需要管理员权限或服务控制被拒绝。";
        return success;
    }
}
