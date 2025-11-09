using System.IO.Streams;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using TerrariaApi.Server;
using TShockAPI;
using TShockAPI.Hooks;
using static SwitchCommands.Commands;

namespace SwitchCommands;

[ApiVersion(2, 1)]
public class SwitchCommands : TerrariaPlugin
{
    #region 插件信息
    public override string Name => "SwitchCommands";
    public override string Author => "Johuan Cjx 羽学";
    public override string Description => "触发开关可以执行指令";
    public override Version Version => new Version(1, 2, 3);
    #endregion

    #region 静态实例变量
    public static Configuration Config = new();
    public static SwitchPos switchPos = new();
    #endregion

    #region 注册与卸载
    public SwitchCommands(Main game) : base(game) { }
    public override void Initialize()
    {
        LoadConfig();
        GeneralHooks.ReloadEvent += ReloadConfig;
        GetDataHandlers.TileEdit.Register(OnEdit);
        TShockAPI.Commands.ChatCommands.Add(new Command("switch.admin", SwitchCmd, "开关", "kg", "switch"));
        ServerApi.Hooks.NetGetData.Register(this, GetData);
        ServerApi.Hooks.GamePostInitialize.Register(this, OnWorldload,9999);
    }

    protected override void Dispose(bool disposing)
    {
        GeneralHooks.ReloadEvent -= ReloadConfig;
        GetDataHandlers.TileEdit.UnRegister(OnEdit);
        ServerApi.Hooks.NetGetData.Deregister(this, GetData);
        ServerApi.Hooks.GamePostInitialize.Deregister(this, OnWorldload);
        TShockAPI.Commands.ChatCommands.RemoveAll(x => x.CommandDelegate == SwitchCmd);
        base.Dispose(disposing);
    }
    #endregion

    #region 开服事件
    private static void OnWorldload(EventArgs args)
    {
        if (Config.EnableOffset)
        {
            if (Utils.UpdateSwitchPositions())
            {
                Config.Write();
                TShock.Log.ConsoleInfo($"[开关指令] 已更新 {Config.Switches.Count} 个开关位置，新出生点: ({Main.spawnTileX}, {Main.spawnTileY})");
            }
            else
            {
                TShock.Log.ConsoleInfo($"[开关指令] 开关位置无需更新，当前世界ID: {Main.worldID}，出生点: ({Main.spawnTileX}, {Main.spawnTileY})");
            }
        }
    }
    #endregion

    #region 配置文件创建与重读加载方法
    private static void ReloadConfig(ReloadEventArgs args = null!)
    {
        LoadConfig();
        args.Player.SendSuccessMessage("[开关指令插件]重新加载配置完毕。");
    }
    private static void LoadConfig()
    {
        Config = Configuration.Read();
        Config.Write();
    }
    #endregion

    #region 阻止没有权限的人破坏开关
    private static void OnEdit(object? sender, GetDataHandlers.TileEditEventArgs e)
    {
        if (!Config.SwitchProtect || e.Player.HasPermission("switch.admin")) return;

        var pos = new SwitchPos(e.X, e.Y);
        var actualPos = GetActualPos(pos);

        if (Config.Switches.ContainsKey(actualPos.ToString()) &&
            Main.tile[e.X, e.Y].type == 136 && e.Player.Active)
        {
            e.Player.SendMessage($"{Config.SwitchText}", Color.Yellow);
            e.Player.SendTileSquareCentered(e.X, e.Y, 1);
            e.Handled = true;
        }
    }
    #endregion

    #region 工具方法
    private static SwitchPos GetActualPos(SwitchPos pos)
    {
        if (Config.EnableOffset && Config.RefSpawn != Point.Zero)
        {
            if (Main.worldID != Config.RefWorldID)
            {
                int x = Main.spawnTileX - Config.RefSpawn.X;
                int y = Main.spawnTileY - Config.RefSpawn.Y;
                return new SwitchPos(pos.X + x, pos.Y + y);
            }
        }
        return pos;
    }
    #endregion

    #region 开关触发
    private void GetData(GetDataEventArgs args)
    {
        if (args.MsgID != PacketTypes.HitSwitch) return;

        using (var data = new MemoryStream(args.Msg.readBuffer, args.Index, args.Length))
        {
            var plr = TShock.Players[args.Msg.whoAmI];
            var pos = new SwitchPos(data.ReadInt16(), data.ReadInt16());
            var tile = Main.tile[pos.X, pos.Y];

            // 调整拉杆坐标
            if (tile.type == TileID.Lever)
            {
                if (tile.frameX % 36 == 0) pos.X++;
                if (tile.frameY == 0) pos.Y++;
            }

            var actualPos = GetActualPos(pos);

            // 显示开关说明
            if (Config.Switches.TryGetValue(actualPos.ToString(), out var cmdInfo) &&
                !string.IsNullOrEmpty(cmdInfo.show))
            {
                plr.SendMessage($"开关说明：{cmdInfo.show}", Color.Yellow);
            }

            // 处理玩家状态
            var plrState = plr.GetData<PlayerState>("PlayerState");
            if (plrState == PlayerState.SelectingSwitch)
            {
                plr.SetData("SwitchPos", pos);
                plr.SendSuccessMessage($"成功绑定开关：{actualPos}");
                plr.SetData("PlayerState", PlayerState.AddingCommands);

                if (Config.Switches.ContainsKey(actualPos.ToString()))
                {
                    plr.SetData("CommandInfo", Config.Switches[actualPos.ToString()]);
                }
                return;
            }

            // 执行开关指令
            if (plrState == PlayerState.None &&
                Config.Switches.TryGetValue(actualPos.ToString(), out var info))
            {
                // 冷却检查
                var cooldown = plr.GetData<Dictionary<string, DateTime>>("冷却");
                if (cooldown?.ContainsKey(actualPos.ToString()) == true)
                {
                    var seconds = (DateTime.Now - cooldown[actualPos.ToString()]).TotalSeconds;
                    if (seconds < info.cooldown)
                    {
                        // 显示冷却剩余时间
                        var remaining = info.cooldown - seconds;
                        if (remaining > 60)
                        {
                            plr.SendErrorMessage($"开关冷却中，剩余时间: {Math.Floor(remaining / 60)}分{Math.Floor(remaining % 60)}秒");
                        }
                        else
                        {
                            plr.SendErrorMessage($"开关冷却中，剩余时间: {Math.Floor(remaining)}秒");
                        }
                        return;
                    }
                }

                // 执行指令
                foreach (var cmd in info.commandList)
                {
                    if (info.ignorePerms)
                    {
                        var oldGroup = plr.Group;
                        plr.Group = new SuperAdminGroup();
                        TShockAPI.Commands.HandleCommand(plr, cmd.ReplaceTags(plr));
                        plr.Group = oldGroup;
                    }
                    else
                    {
                        TShockAPI.Commands.HandleCommand(plr, cmd.ReplaceTags(plr));
                    }
                }

                // 更新冷却
                if (cooldown == null)
                {
                    plr.SetData("冷却", new Dictionary<string, DateTime> { { actualPos.ToString(), DateTime.Now } });
                }
                else
                {
                    cooldown[actualPos.ToString()] = DateTime.Now;
                }

                // 执行成功后显示冷却时间信息
                if (info.cooldown > 0)
                {
                    if (info.cooldown > 60)
                    {
                        plr.SendInfoMessage($"开关已触发，冷却时间: {Math.Floor(info.cooldown / 60)}分{Math.Floor(info.cooldown % 60)}秒");
                    }
                    else
                    {
                        plr.SendInfoMessage($"开关已触发，冷却时间: {info.cooldown}秒");
                    }
                }
            }
        }
    }
    #endregion
}