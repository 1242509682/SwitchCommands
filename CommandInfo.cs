using Microsoft.Xna.Framework;
using Newtonsoft.Json;

namespace SwitchCommands;

public class CommandInfo
{
    [JsonProperty("指令")]
    public List<string> commandList = new List<string>();
    [JsonProperty("冷却时间")]
    public float cooldown = 0;
    [JsonProperty("忽略权限")]
    public bool ignorePerms = false;
    [JsonProperty("开关说明")]
    public string show = "";
}

public class SwitchPos
{
    public int X = 0;
    public int Y = 0;

    public SwitchPos(){ X = 0;Y = 0; }
    public SwitchPos(int x, int y) { X = x; Y = y; }
    public SwitchPos(Point p) { X = p.X; Y = p.Y; }
    public override string ToString() => $"X: {X}, Y: {Y}";
    public override bool Equals(object obj) => obj is SwitchPos pos && pos.X == X && pos.Y == Y;
    public override int GetHashCode()
    {
        return base.GetHashCode();
    }
}
