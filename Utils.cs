using Microsoft.Xna.Framework;
using TShockAPI;
using Terraria;
using static SwitchCommands.SwitchCommands;

namespace SwitchCommands;

internal static class Utils
{
    #region 自动偏移计算
    public static bool UpdateSwitchPositions()
    {
        if (!Config.EnableOffset || Config.RefSpawn == Point.Zero) return false;

        Point Spawn = new Point(Main.spawnTileX, Main.spawnTileY);

        // 相同世界不计算  
        if (Main.worldID == Config.RefWorldID && Config.RefSpawn == Spawn) return false;

        // 计算偏移量
        int offsetX = Spawn.X - Config.RefSpawn.X;
        int offsetY = Spawn.Y - Config.RefSpawn.Y;

        if (offsetX == 0 && offsetY == 0 && Main.worldID == Config.RefWorldID) return false;

        // 更新开关坐标
        var newSwitches = new Dictionary<string, CommandInfo>();

        bool flag = false;

        foreach (var kg in Config.Switches)
        {
            var pos = ParsePos(kg.Key);
            if (pos.HasValue)
            {
                var newX = pos.Value.X + offsetX;
                var newY = pos.Value.Y + offsetY;
                newSwitches[$"X: {newX}, Y: {newY}"] = kg.Value;
                flag = true;
            }
            else
            {
                newSwitches[kg.Key] = kg.Value;
            }
        }

        if (flag)
        {
            Config.Switches = newSwitches;
            Config.RefSpawn = Spawn;
            Config.RefWorldID = Main.worldID;
            return true;
        }

        return false;
    }

    private static Point? ParsePos(string posStr)
    {
        var parts = posStr.Split(new[] { ':', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 4 && parts[0] == "X" && parts[2] == "Y")
        {
            return new Point(int.Parse(parts[1]), int.Parse(parts[3]));
        }

        return null;
    }
    #endregion

    public static string ReplaceTags(this string s, TSPlayer player)
    {
        List<string> response = s.Split(' ').ToList();

        for (int x = response.Count - 1; x >= 0; x--)
            if (response[x] == "$name")
                response[x] = "\"" + player.Name + "\"";
        return string.Join(" ", response);
    }
}
