using Microsoft.Xna.Framework;
using TShockAPI;
using static SwitchCommands.SwitchCommands;

namespace SwitchCommands;

public class Commands
{
    public static string switchParameters = "/开关 <添加/列表/删除/冷却/说明/权限忽略/取消/重绑/完成> (支持拼音)";

    public static void SwitchCmd(CommandArgs args)
    {
        var plr = args.Player;

        switch (plr.GetData<PlayerState>("PlayerState"))
        {
            case PlayerState.None:
                plr.SendSuccessMessage("激活一个开关以将其绑定,之后可输入/开关 ，查看子命令");
                plr.SetData("PlayerState", PlayerState.SelectingSwitch);
                return;

            case PlayerState.AddingCommands:
                if (args.Parameters.Count == 0)
                {
                    plr.SendErrorMessage("正确指令：");
                    plr.SendErrorMessage(switchParameters);
                    return;
                }

                if (plr.GetData<CommandInfo>("CommandInfo") == null)
                    plr.SetData("CommandInfo", new CommandInfo());

                var cmdInfo = plr.GetData<CommandInfo>("CommandInfo");

                switch (args.Parameters[0].ToLower())
                {
                    case "add":
                    case "添加":
                    case "tj":
                        var command = $"/" + string.Join(" ", args.Parameters.Skip(1));
                        cmdInfo.commandList.Add(command);
                        plr.SendSuccessMessage("成功添加: {0}".SFormat(command));
                        Config.Write();
                        break;

                    case "ls":
                    case "list":
                    case "列表":
                    case "lb":
                        plr.SendMessage("当前开关绑定的指令:", Color.Green);
                        for (int x = 0; x < cmdInfo.commandList.Count; x++)
                        {
                            plr.SendMessage("({0}) ".SFormat(x) + cmdInfo.commandList[x], Color.Yellow);
                            Config.Write();
                        }
                        break;

                    case "del":
                    case "删除":
                    case "sc":
                        int commandIndex = 0;

                        if (args.Parameters.Count < 2 || !int.TryParse(args.Parameters[1], out commandIndex))
                        {
                            plr.SendErrorMessage("语法错误：/开关 del <指令>");
                            Config.Write();
                            return;
                        }

                        var cmdDeleted = cmdInfo.commandList[commandIndex];
                        cmdInfo.commandList.RemoveAt(commandIndex);

                        plr.SendSuccessMessage("成功删除了第{1}条指令：{0}。".SFormat(cmdDeleted, commandIndex));
                        Config.Write();
                        break;

                    case "冷却":
                    case "cooldown":
                    case "lq":
                        float 冷却 = 0;

                        if (args.Parameters.Count < 2 || !float.TryParse(args.Parameters[1], out 冷却))
                        {
                            plr.SendErrorMessage("语法错误：/开关 冷却 <秒>");
                            Config.Write();
                            return;
                        }

                        cmdInfo.cooldown = 冷却;

                        plr.SendSuccessMessage("冷却时间已设置为 {0} 秒".SFormat(冷却));
                        Config.Write(   );
                        break;

                    case "说明":
                    case "sm":
                        if (args.Parameters.Count < 2)
                        {
                            plr.SendErrorMessage("语法错误：/开关 说明 <内容>");
                            Config.Write();
                            return;
                        }
                        string 说明 = args.Parameters[1];

                        cmdInfo.show = 说明;

                        plr.SendSuccessMessage($"开关说明已设置为：{说明}");
                        Config.Write();
                        break;

                    case "权限忽略":
                    case "ignoreperms":
                    case "qxhl":
                    case "hl":
                        var ignoreperms = false;
                        if (!args.Player.HasPermission("switch.ignoreperms"))//权限控制
                        {
                            plr.SendErrorMessage("你没有权限使用此命令");
                            return;
                        }
                        if (args.Parameters.Count < 2)
                        {
                            // 如果没有提供第二个参数，默认设置为true
                            ignoreperms = true;
                        }
                        else if (!bool.TryParse(args.Parameters[1], out ignoreperms))
                        {
                            plr.SendErrorMessage("语法错误：/开关 权限忽略 <true/false>");
                            Config.Write();
                            return;
                        }

                        cmdInfo.ignorePerms = ignoreperms;

                        var statusMessage = ignoreperms ? "是" : "否";
                        plr.SendSuccessMessage("是否忽略玩家权限设置为: {0}.".SFormat(statusMessage));
                        Config.Write();
                        break;

                    case "取消":
                    case "cancel":
                    case "qx":
                        plr.SetData("PlayerState", PlayerState.None);
                        plr.SetData("CommandInfo", new CommandInfo());
                        plr.SendSuccessMessage("已取消添加要添加的命令");
                        Config.Write();
                        return;

                    case "重绑":
                    case "rebind":
                    case "zb":
                    case "cb":
                        plr.SendSuccessMessage("重新激活开关后可以重新绑定");
                        plr.SetData("PlayerState", PlayerState.SelectingSwitch);
                        Config.Write();
                        return;

                    case "完成":
                    case "done":
                    case "wc":
                        var switchPos = plr.GetData<SwitchPos>("SwitchPos");

                        plr.SendSuccessMessage("设置成功的开关位于 X： {0}， Y： {1}".SFormat(switchPos.X, switchPos.Y));
                        foreach (string cmd in cmdInfo.commandList)
                        {
                            plr.SendMessage(cmd, Color.Yellow);
                            Config.Write();
                        }
                        SwitchCommands.Config.Switches[plr.GetData<SwitchPos>("SwitchPos").ToString()] = cmdInfo;
                        plr.SetData("PlayerState", PlayerState.None);
                        plr.SetData("SwitchPos", new Vector2());
                        plr.SetData("CommandInfo", new CommandInfo());
                        Config.Write();
                        return;

                    default:
                        plr.SendErrorMessage("语法无效. " + switchParameters);
                        return;
                }

                plr.SetData("CommandInfo", cmdInfo);

                return;
        }
    }

    public enum PlayerState
    {
        None,
        AddingCommands,
        SelectingSwitch
    }
}
