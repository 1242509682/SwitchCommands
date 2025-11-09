using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using TShockAPI;
using Terraria;

namespace SwitchCommands
{
    public class Configuration
    {
        [JsonProperty("启用出生点偏移", Order = -10)]
        public bool EnableOffset { get; set; } = true;
        [JsonProperty("参考出生点坐标", Order = -9)]
        public Point RefSpawn { get; set; } = new Point();
        [JsonProperty("参考世界ID", Order = -7)]
        public int RefWorldID { get; set; } = 0;

        [JsonProperty("是否开启开关保护", Order = 0)]
        public bool SwitchProtect = true;
        [JsonProperty("试图破坏开关警告", Order = 1)]
        public string SwitchText = "你没有权限破坏指令开关！";
        [JsonProperty("开关指令表", Order = 2)]
        public Dictionary<string, CommandInfo> Switches = new Dictionary<string, CommandInfo>();

        #region 读取配置文件方法
        public static string FilePath = Path.Combine(TShock.SavePath, "开关配置表.json");
        public void Write()
        {
            string json = JsonConvert.SerializeObject(this, Formatting.Indented);
            File.WriteAllText(FilePath, json);
        }

        public static Configuration Read()
        {
            if (!File.Exists(FilePath))
            {
                var NewConfig = new Configuration();
                NewConfig.SetDefault();
                NewConfig.Write();
                return NewConfig;
            }
            else
            {
                string jsonContent = File.ReadAllText(FilePath);
                return JsonConvert.DeserializeObject<Configuration>(jsonContent)!;
            }
        }
        #endregion

        #region 预设参数方法
        public void SetDefault()
        {
            EnableOffset = true;
            RefSpawn = new Point(4200, 462);
            RefWorldID = 393370275;
            SwitchProtect = true;
            SwitchText = "你没有权限破坏指令开关！";
            Switches = new Dictionary<string, CommandInfo>()
            {
                { "X: 4197, Y: 461", new CommandInfo() { 
                    commandList = new List<string>() {".rank",".buff 9 1200",".礼包 领取全部",".i 74 1"},
                    cooldown = 3600, ignorePerms = true, show = "\n签到福利：1个铂金币，20分钟寻宝buff\n冷却时间：1小时\n快速领取进度礼包与职业升级" }},

                { "X: 4220, Y: 454", new CommandInfo() {
                    commandList = new List<string>() {".time 7:30"},
                    cooldown = 60, ignorePerms = true, show = "\n调白天，冷却时间为：1分钟" }},

                { "X: 4225, Y: 454", new CommandInfo() {
                    commandList = new List<string>() {".worldevent fullmoon"},
                    cooldown = 60, ignorePerms = true, show = "\n调晚上满月，冷却时间为：1分钟" }},

                { "X: 4216, Y: 450", new CommandInfo() {
                    commandList = new List<string>() {".worldevent rain"},
                    cooldown = 60, ignorePerms = true, show = "\n调下雨天，冷却时间为：1分钟" }},

                { "X: 4181, Y: 465", new CommandInfo() {
                    commandList = new List<string>() {".maxspawns 200",".spawnrate 1"},
                    cooldown = 60, ignorePerms = true, show = "\n调200倍刷怪率，冷却时间为：1分钟" }},

                { "X: 4186, Y: 465", new CommandInfo() {
                    commandList = new List<string>() {".maxspawns 5",".spawnrate 600"},
                    cooldown = 60, ignorePerms = true, show = "\n恢复刷怪率，冷却时间为：1分钟" }},

            };
        }
        #endregion
    }
}
