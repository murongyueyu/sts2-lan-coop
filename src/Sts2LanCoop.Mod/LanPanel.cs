using Godot;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Connection;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using Sts2LanCoop.Core;

namespace Sts2LanCoop.Mod;

// Native Godot controls/signals; session and transport work is delegated to LanSession.
internal enum LanPage { Create, Join, Settings }

internal sealed class LanPanel
{
    private readonly NMultiplayerSubmenu _menu;
    private readonly NativePage _layer;
    private VBoxContainer _target = null!;
    private readonly VBoxContainer _body;
    private readonly Label _status;
    private readonly LineEdit _name;
    private readonly LineEdit _port;
    private readonly LineEdit _address;
    private readonly LineEdit _runName;
    private readonly OptionButton _roomMode;
    private readonly Label _modeHint;
    private readonly string? _dreadBlock;
    private readonly LineEdit _reloadKey;
    private readonly CheckButton _shareMods;
    private readonly VBoxContainer _slots;
    private AdmissionMessage? _inspected;
    private Endpoint? _inspectedEndpoint;
    private CancellationTokenSource? _requestCancel;
    private readonly UiAction _host;
    private readonly UiAction _join;
    private readonly UiAction _sync;
    private readonly UiAction _restore;
    private readonly UiAction? _organizeWorkshop;
    private readonly UiAction? _restoreWorkshop;
    private readonly UiAction _unlock;
    private readonly UiAction _close;
    private readonly string? _hostBlock;
    private readonly string? _joinBlock;
    private CancellationTokenSource? _joinCancellation;
    private bool _busy;
    private bool _disposed;

    public static void Open(NMultiplayerSubmenu menu, LanPage page = LanPage.Create)
    {
        if (menu.HasNode("LanCoopPanel")) return;
        try { _ = new LanPanel(menu, page); }
        catch (Exception ex)
        {
            GD.PushError($"[STS2 LAN Co-op] 无法打开面板：{ex}");
            menu.GetNodeOrNull<NativePage>("LanCoopPanel")?.QueueFree();
            var dialog = new AcceptDialog { Title = "LAN 面板无法打开", DialogText = ex.Message };
            menu.AddChild(dialog);
            dialog.Confirmed += dialog.QueueFree;
            dialog.Canceled += dialog.QueueFree;
            dialog.PopupCentered();
        }
    }

    private LanPanel(NMultiplayerSubmenu menu, LanPage page)
    {
        var settings = LanSession.Settings;
        _menu = menu;
        _hostBlock = LanSession.GetHostBlockReason(); _joinBlock = LanSession.GetJoinBlockReason();
        _layer = new NativePage { Name = "LanCoopPanel", Heading = page switch
        { LanPage.Create => "创建房间", LanPage.Join => "加入房间", _ => "联机设置" } };
        menu.AddChild(_layer); _body = _layer.Body;
        _layer.CloseRequested = CloseOrCancel;
        _target = _body;
        _name = Input("玩家昵称", settings.PlayerName);
        VBoxContainer Section(LanPage kind)
        {
            var group = new VBoxContainer { Visible = page == kind };
            group.AddThemeConstantOverride("separation", 12); _body.AddChild(group); _target = group; return group;
        }
        Section(LanPage.Create);
        Text("创建含房主最多4人的联机房间。", 24);
        Text("游戏模式", 22);
        _roomMode = new OptionButton { Name = "LanRoomMode", CustomMinimumSize = new Vector2(0, 54) };
        _roomMode.AddItem("普通合作（Standard）", 0);
        _dreadBlock = GameBuild.GetDreadHostBlockReason();
        if (GameBuild.SupportsDread)
        {
            _roomMode.AddItem("恐惧模式（Dread · 试验）", 1);
            if (_dreadBlock != null) _roomMode.SetItemDisabled(1, true);
        }
        _target.AddChild(_roomMode);
        _modeHint = Text("", 20); _modeHint.Name = "RoomModeHint";
        _runName = Input("对局名称", $"多人冒险 {DateTime.Now:MM-dd HH:mm}");
        _port = Input("UDP 监听端口", settings.HostPort.ToString());
        _shareMods = new CheckButton { Text = "允许分享本房间所需模组", ButtonPressed = settings.ShareMods };
        _shareMods.AddThemeFontSizeOverride("font_size", 24);
        _shareMods.AddThemeColorOverride("font_color", new Color("382410"));
        _target.AddChild(_shareMods);
        if (LanCapability.Android)
        {
            _shareMods.ButtonPressed = false; _shareMods.Disabled = true;
            Text("手机房主（试验功能）：不分发模组，朋友需自行装好相同模组。开房、对局和快速SL时请让游戏保持在前台。", 20);
        }
        Text("创建后，在大厅选择角色并等待朋友加入。", 22);
        _host = Button("创建房间", Host); _host.Disabled = _hostBlock != null;
        Reason(_hostBlock, "HostBlockReason");
        _roomMode.Disabled = _hostBlock != null;
        _roomMode.ItemSelected += _ => UpdateRoomModeUi();
        UpdateRoomModeUi();
        Section(LanPage.Join);
        _address = Input("房主 IP / 域名:端口", settings.RecentConnections.FirstOrDefault() ?? "");
        _address.PlaceholderText = "192.168.1.8:33771";
        Button("查看房间", () => _ = Inspect());
        _sync = Button(LanCapability.Android ? "下载主机模组" : "检查 / 同步模组", () => _ = SyncMods());
        _sync.Disabled = !LanCapability.CanInspectMods;
        Reason(LanCapability.ModInspectBlockReason, "ModSyncBlockReason");
        _slots = new VBoxContainer(); _target.AddChild(_slots);
        _join = Button("连接房间", () => _ = Join()); _join.Disabled = _joinBlock != null;
        // Say why the button is disabled right next to it, as the create page does for its own button.
        Reason(_joinBlock, "JoinBlockReason");
        _address.TextSubmitted += text => { if (!_busy && _joinBlock == null) _ = Join(); };
        foreach (var recent in settings.RecentConnections)
            Button(recent, () => { if (!_busy) { _address.Text = recent; _inspected = null; } });
        if (LanCapability.Android) Text("下载后须退出游戏，通过启动器手动导入兼容包并重启。", 20);
        Text("仅要求玩法模组及其依赖一致，美化模组可保留各自配置。", 20);
        Section(LanPage.Settings);
        _restore = Button("恢复同步前的模组配置", () => _ = RestoreMods());
        _restore.Disabled = LanCapability.ModSyncBlockReason != null;
        Reason(LanCapability.ModSyncBlockReason, "RestoreBlockReason");
        if (LanCapability.Windows)
        {
            _organizeWorkshop = Button("整理 Steam 工坊原目录", () => _ = OrganizeWorkshop());
            _restoreWorkshop = Button("恢复工坊目录整理", () => _ = OrganizeWorkshop(true));
        }
        _unlock = Button("共用原版 / 模组解锁", () => { if (!_busy) SharedUnlocks.Configure(_menu, text => { if (!_disposed) _status!.Text = text; }); });
        _unlock.Disabled = LanCapability.SharedUnlockBlockReason != null;
        Reason(LanCapability.SharedUnlockBlockReason, "UnlockBlockReason");
        _reloadKey = Input("快速SL快捷键（off关闭）", settings.QuickReloadHotkey);
        Button("保存设置", () => { try { ApplySettings(); _status!.Text = "设置已保存。"; } catch (Exception ex) { _status!.Text = ex.Message; } });
        _target = _body;
        _status = _layer.AddStatus(page == LanPage.Join ? "填写局域网、虚拟组网地址或外部UDP隧道地址。" : "");
        _close = new UiAction(_layer.Footer, "返回", CloseOrCancel);
        _layer.TreeExiting += () => { _disposed = true; _joinCancellation?.Cancel(); _requestCancel?.Cancel(); };
        ModSyncWorkflow.ShowPending(_menu, value => _address.Text = value, value => { if (!_disposed) _status!.Text = value; });
        WorkshopOrganizationWorkflow.ShowLastResult(value => { if (!_disposed) _status!.Text = value; });
        NativeUi.FocusLoop(_layer); _name.GrabFocus();
    }

    private Label Text(string text, int size = 24) => NativeUi.Label(_target, text, size);
    // A button that is disabled for good gets its reason right below it, so tapping it is never silent.
    private void Reason(string? reason, string name) { if (reason != null) Text(reason, 20).Name = name; }
    private LineEdit Input(string label, string value)
    {
        Text(label, 22);
        return NativeUi.Input(_target, value);
    }

    private UiAction Button(string text, Action action) => new(_target, text, action);

    private void ApplySettings()
    {
        if (!ushort.TryParse(_port.Text.Trim(), out var port) || port == 0)
            throw new InvalidDataException("监听端口应为 1–65535 的整数。");
        var name = _name.Text.Trim();
        if (name.Length is 0 or > 24 || name.Any(char.IsControl))
            throw new InvalidDataException("昵称应为 1–24 个字符，不能包含控制字符。");
        LanSession.Settings.PlayerName = name;
        LanSession.Settings.HostPort = port;
        // 手机上该开关固定关闭，不覆盖玩家原有设置。
        if (!LanCapability.Android) LanSession.Settings.ShareMods = _shareMods.ButtonPressed;
        _ = ReloadShortcut.Parse(_reloadKey.Text);
        LanSession.Settings.QuickReloadHotkey = _reloadKey.Text.Trim();
        LanSession.Save();
    }

    private LanRoomMode SelectedRoomMode => _roomMode.GetSelectedId() == 1 ? LanRoomMode.Dread : LanRoomMode.Standard;

    private void UpdateRoomModeUi()
    {
        var isDread = SelectedRoomMode == LanRoomMode.Dread;
        _runName.Editable = !_busy;
        if (isDread && _runName.Text.StartsWith("多人冒险 ", StringComparison.Ordinal))
            _runName.Text = "恐惧模式 " + _runName.Text["多人冒险 ".Length..];
        else if (!isDread && _runName.Text.StartsWith("恐惧模式 ", StringComparison.Ordinal))
            _runName.Text = "多人冒险 " + _runName.Text["恐惧模式 ".Length..];
        if (isDread)
            _modeHint.Text = "恐惧模式（Dread）：支持本Mod多存档库、角色接管续局、全员快速SL、失败三选一与工作槽保护；需全员已解锁恐惧模式。";
        else if (_dreadBlock != null)
            _modeHint.Text = $"普通合作支持本Mod存档库、角色接管与快速SL。恐惧模式暂不可用：{_dreadBlock}";
        else
            _modeHint.Text = "普通合作与恐惧模式（Dread）均支持本Mod多存档库、角色接管续局、全员快速SL与失败三选一。";
    }

    private void Host()
    {
        if (_busy) return;
        try
        {
            ApplySettings();
            var mode = SelectedRoomMode;
            var service = LanSession.Host(_menu, _runName.Text, mode: mode);
            _layer.QueueFree();

        }
        catch (Exception ex) { _status!.Text = ex.Message; GD.PushWarning($"[STS2 LAN Co-op] {ex}"); }
    }

    private async Task Join()
    {
        if (_busy) return;
        try
        {
            ApplySettings();
            if (!Endpoint.TryParse(_address.Text, out var endpoint, out var error))
            { _status!.Text = error; return; }
            SetBusy(true);
            _requestCancel = new();
            // Platform-specific file checks precede the unchanged native admission.
            if (LanCapability.Windows &&
                !await ModSyncWorkflow.Check(_menu, endpoint!, text => {if(!_disposed)_status.Text=text;}, _requestCancel.Token)) return;
            if (LanCapability.Android &&
                !await MobileModSync.Check(_menu, endpoint!, text => {if(!_disposed)_status.Text=text;}, _requestCancel.Token, offerDownload: false)) return;
            _status!.Text = "正在连接并检查兼容性……";
            if (_inspectedEndpoint != endpoint) { _inspected = null; }
            if (_inspected == null)
            {
                _inspected = await AdmissionTransport.Request(_menu.GetTree(), endpoint!, new(), _requestCancel.Token);
                _inspectedEndpoint = endpoint;
            }
            ulong? selectedSlot = null;
            if (_inspected.Resume)
            {
                _status.Text = "请选择要接管的存档角色。";
                var choice = await SavedRolePicker.Choose(_menu, endpoint!, _inspected, _requestCancel.Token);
                if (choice == null) { _status.Text = "已返回房间，尚未认领角色。"; return; }
                _inspected = choice.Room; selectedSlot = choice.Slot;
            }
            await LanSession.Join(_menu, endpoint!, cancellation => _joinCancellation = cancellation, selectedSlot, _inspected);
            _joinCancellation = null;
            _requestCancel?.Dispose(); _requestCancel = null;
            if (!_disposed) _layer.QueueFree();
        }
        catch (OperationCanceledException) { if (!_disposed) _status!.Text = "连接已取消或超时，请检查地址、组网和 UDP 隧道。"; }
        catch (ClientConnectionFailedException ex)
        {
            var dreadHint = ex.info.ToString().Contains("DreadNotUnlocked", StringComparison.OrdinalIgnoreCase)
                ? "本机尚未解锁恐惧模式（需先在时间线揭示恐惧模式节点）。" : "";
            if (!_disposed) _status!.Text = $"连接失败：{dreadHint}{ex.info}。本机游戏 {GameBuild.Version}；请核对双方游戏版本与 Mod 版本是否一致，以及 UDP 隧道。";
            GD.PushWarning($"[STS2 LAN Co-op] {ex}");
        }
        catch (Exception ex)
        {
            if (!_disposed) _status!.Text = ex.Message;
            GD.PushWarning($"[STS2 LAN Co-op] {ex}");
        }
        finally
        {
            _joinCancellation = null;
            _requestCancel?.Dispose(); _requestCancel=null;
            if (!_disposed) SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy; _layer.Busy = busy;
        _host.Disabled = busy || _hostBlock != null;
        _join.Disabled = busy || _joinBlock != null;
        _sync.Disabled = busy || !LanCapability.CanInspectMods;
        _restore.Disabled = busy || LanCapability.ModSyncBlockReason != null;
        if (_organizeWorkshop != null) _organizeWorkshop.Disabled = busy;
        if (_restoreWorkshop != null) _restoreWorkshop.Disabled = busy;
        _unlock.Disabled = busy || LanCapability.SharedUnlockBlockReason != null;
        _name.Editable = _port.Editable = _address.Editable = !busy;
        _roomMode.Disabled = busy || _hostBlock != null;
        _runName.Editable = !busy;
        _reloadKey.Editable = !busy;
        _shareMods.Disabled = busy || _hostBlock != null || LanCapability.Android;
        _close.Text = busy ? "取消连接" : "返回";
    }

    private void CloseOrCancel()
    {
        if (_busy) { _joinCancellation?.Cancel(); _requestCancel?.Cancel(); }
        else _layer.QueueFree();
    }

    private async Task SyncMods()
    {
        if(_busy)return;
        try
        {
            ApplySettings();
            if(!Endpoint.TryParse(_address.Text,out var endpoint,out var error))throw new InvalidDataException(error);
            SetBusy(true);_requestCancel=new();
            if (LanCapability.Android)
                await MobileModSync.Check(_menu,endpoint!,text=>{if(!_disposed)_status.Text=text;},_requestCancel.Token, offerDownload: true);
            else await ModSyncWorkflow.Check(_menu,endpoint!,text=>{if(!_disposed)_status.Text=text;},_requestCancel.Token);
        }
        catch(OperationCanceledException){if(!_disposed)_status.Text="同步已取消，下载缓存保留。";}
        catch(Exception ex){if(!_disposed)_status.Text=ex.Message;GD.PushWarning(ex.ToString());}
        finally{_requestCancel?.Dispose();_requestCancel=null;if(!_disposed)SetBusy(false);}
    }
    private async Task RestoreMods()
    {
        if(_busy)return;
        try{SetBusy(true);_requestCancel=new();await ModSyncWorkflow.RestoreLatest(_menu,_requestCancel.Token);}
        catch(Exception ex){if(!_disposed)_status.Text=ex.Message;}
        finally{_requestCancel?.Dispose();_requestCancel=null;if(!_disposed)SetBusy(false);}
    }
    private async Task OrganizeWorkshop(bool restore = false)
    {
        if (_busy) return;
        try
        {
            SetBusy(true); _requestCancel = new();
            await WorkshopOrganizationWorkflow.Organize(_menu, text => { if (!_disposed) _status!.Text = text; }, _requestCancel.Token, restore);
        }
        catch (OperationCanceledException) { if (!_disposed) _status!.Text = "工坊整理已取消，目录未改动。"; }
        catch (Exception ex) { if (!_disposed) _status!.Text = ex.Message; GD.PushWarning(ex.ToString()); }
        finally { _requestCancel?.Dispose(); _requestCancel = null; if (!_disposed) SetBusy(false); }
    }

    private async Task Inspect()
    {
        if (_busy) return;
        try
        {
            ApplySettings();
            if (!Endpoint.TryParse(_address.Text, out var endpoint, out var error)) throw new InvalidDataException(error);
            SetBusy(true); _requestCancel = new(); _status!.Text = "正在获取房间和角色资料……";
            var info = await AdmissionTransport.Request(_menu.GetTree(), endpoint!, new(), _requestCancel.Token);
            if (_disposed) return;
            _inspectedEndpoint = endpoint; _inspected = info; ShowSlots(info);
            _status!.Text = info.Running ? "对局正在进行，请等待主机保存退出后重新组队。" :
                info.Resume ? $"{info.Name}：需要{info.Count}人，点击连接房间选择接管角色。" : "新房间，可以直接连接。";
        }
        catch (Exception ex) { if (!_disposed) _status!.Text = ex.Message; }
        finally { _requestCancel?.Dispose(); _requestCancel = null; if (!_disposed) SetBusy(false); }
    }

    private void ShowSlots(AdmissionMessage info)
    {
        foreach (var child in _slots.GetChildren()) { _slots.RemoveChild(child); child.QueueFree(); }
        var title = info.Resume ? $"{info.Name} · {info.Count}人存档" : string.IsNullOrWhiteSpace(info.Name) ? "新的多人冒险" : info.Name;
        var isDread = !info.Resume && title.Contains("Dread", StringComparison.OrdinalIgnoreCase);
        NativeUi.Label(_slots, title, 28, true);
        NativeUi.Label(_slots, info.Running ? "对局正在进行。" : info.Resume ? "连接时选择已有角色，保留原来的完整进度。" :
            isDread ? "连接后进入原版恐惧模式大厅（需已解锁恐惧模式；支持多存档、角色接管与快速SL）。" : "连接后进入原版选角大厅。");
    }
}
