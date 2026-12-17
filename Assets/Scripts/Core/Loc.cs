using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

// English / Chinese switch. The English text is the key: Loc.T("Resume")
// returns it unchanged in English and the entry below in Chinese, so a string
// with no entry simply stays English. The choice is remembered between runs.
public static class Loc
{
    const string Key = "Catastrophe.Language";

    public static bool Chinese { get; private set; }
    // Bumped on every switch so cached labels know to refresh.
    public static int Version { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Load()
    {
        bool system = Application.systemLanguage is SystemLanguage.Chinese or SystemLanguage.ChineseSimplified
            or SystemLanguage.ChineseTraditional;
        Chinese = PlayerPrefs.GetInt(Key, system ? 1 : 0) == 1;
        Version++;
    }

    public static void Toggle() => Set(!Chinese);

    public static void Set(bool chinese)
    {
        Chinese = chinese;
        Version++;
        PlayerPrefs.SetInt(Key, chinese ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static string T(string english) =>
        Chinese && english != null && Zh.TryGetValue(english, out string chinese) ? chinese : english;

    public static string F(string english, params object[] values) => string.Format(T(english), values);

    /// <summary>Display name of a breakable item or hiding place; scene names like "GoldTrophy" are spaced first.</summary>
    public static string Item(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return T("Item");
        string pretty = Regex.Replace(name, "([a-z])([A-Z])", "$1 $2");
        if (!Chinese) return pretty;
        if (Zh.TryGetValue(pretty, out string chinese) || Zh.TryGetValue(name, out chinese)) return chinese;
        // "Book_02", "Mug 3": translate the stem and keep the number.
        Match numbered = Regex.Match(pretty, @"^(.*?)[\s_]*(\d+)$");
        if (numbered.Success && Zh.TryGetValue(numbered.Groups[1].Value, out chinese))
            return chinese + " " + numbered.Groups[2].Value.TrimStart('0');
        return pretty;
    }

    static readonly Dictionary<string, string> Zh = new()
    {
        // HUD
        ["TOTAL DAMAGE"] = "总损失", ["NOISE"] = "噪音", ["Searching..."] = "搜寻中…",
        ["FIND THIS RUN"] = "本局目标", ["ALL TREASURES FOUND!"] = "宝物全部找到！", ["Hidden treasure"] = "神秘宝物",
        ["[FOUND]  "] = "[已找到]  ", ["OUT"] = "出来", ["HIDE"] = "躲藏",
        // Main menu and naming
        ["New Game"] = "新游戏", ["Resume"] = "继续游戏", ["Game Records"] = "游戏记录", ["Game Rules"] = "游戏规则",
        ["Tap the tag to name your cat"] = "点击名牌给猫咪取名", ["Let's Play"] = "开始游戏", ["‹  Back"] = "‹  返回",
        ["Start a New Game?"] = "开始新游戏？",
        ["Your current save will be replaced.\nCompleted games will stay in Game Records."] = "当前存档将被覆盖。\n已完成的对局仍保留在游戏记录中。",
        ["Start New Game"] = "开始新游戏", ["Cancel"] = "取消",
        // Pause
        ["PAWS & RELAX"] = "喵～休息一下", ["{0} is taking a little break."] = "{0}正在小憩。", ["Restart"] = "重新开始",
        ["Main Menu"] = "主菜单", ["Your mischief can wait."] = "捣蛋的事，待会儿再说。",
        // Caught and results
        ["Caught you, {0}!"] = "抓到你了，{0}！", ["ITEMS BROKEN"] = "打碎物品", ["Play Again"] = "再玩一次", ["Home"] = "主页",
        ["PLAY AGAIN"] = "再玩一次", ["HOME"] = "主页", ["DAMAGE RECEIPT"] = "损失清单",
        ["TODAY'S LITTLE CATASTROPHE"] = "今日小小灾难", ["+ {0} more"] = "+ 另有 {0} 件",
        // Records
        ["Up to 10 saved finishes, newest first."] = "最多保存 10 条完成记录，最新的在前。",
        ["BIGGEST DAMAGE"] = "最高损失", ["MOST ITEMS BROKEN"] = "最多打碎",
        ["Damage is the estimated cost of everything knocked to the floor in one game."] = "损失是一局中被推落物品的估算总价。",
        ["Recent Games"] = "最近对局", ["RUN"] = "对局", ["TIME"] = "用时",
        ["Your first adventure starts here!"] = "你的第一次冒险从这里开始！",
        ["Finish a game to leave your paw print."] = "完成一局，留下你的爪印。",
        ["Previous"] = "上一页", ["Next"] = "下一页", ["No finished games yet"] = "还没有完成的对局",
        ["{0} saved games"] = "已保存 {0} 局", ["Back to Menu"] = "返回菜单",
        ["Treasure win"] = "寻宝成功", ["Complete"] = "完成", ["Caught"] = "被抓", ["Finished"] = "结束",
        ["Caught by owner"] = "被主人发现", ["Challenge complete"] = "完成挑战", ["Restarted"] = "重新开始",
        ["Unfinished"] = "未完成", ["Test record"] = "测试记录", ["Game finished"] = "游戏结束",
        // Rules
        ["A little treasure hunt. A lot of mischief."] = "一点点寻宝，一大堆捣蛋。",
        ["Find the treasures"] = "找到宝物",
        ["Check this run’s list. Three valuable things are hidden around the room."] = "看看本局清单：房间里藏着三件贵重物品。",
        ["Explore the room"] = "探索房间",
        ["Move around and jump onto furniture to reach new places."] = "四处走动，跳上家具，去到新的地方。",
        ["Push them down"] = "把它们推下去",
        ["Tap the action button near an item. Each drop adds to your damage total."] = "靠近物品时点击动作键。每摔一件，损失就多一笔。",
        ["Stay sneaky"] = "保持隐蔽",
        ["Noise brings the owner. Find a hiding spot and tap HIDE when you are close."] = "噪音会引来主人。找到藏身处，靠近后点击“躲藏”。",
        ["Push down all three treasures to win. If the owner catches you, the run ends."] = "把三件宝物都推下去就获胜；被主人抓到则本局结束。",
        // Tutorial
        ["Nice! +${0} Damage"] = "漂亮！损失 +${0}", ["Keep causing chaos!"] = "继续捣乱吧！",
        ["Find a hiding spot!"] = "快找地方躲起来！", ["HIDE HERE"] = "躲在这里", ["Move Around"] = "四处走走",
        ["Use the glowing paw control to explore."] = "用发光的爪印摇杆四处探索。", ["Jump Up!"] = "跳上去！",
        ["Tap the glowing Jump button."] = "点击发光的跳跃键。", ["Find the Computer"] = "找到电脑",
        ["Push it off the table."] = "把它推下桌子。", ["Tap the glowing HIDE button."] = "点击发光的躲藏键。",
        ["Find a Hiding Spot"] = "找个藏身处", ["The noise is getting high!"] = "噪音越来越大了！", ["PUSH IT DOWN!"] = "推下去！",
        // Overhead map
        ["HIDE: "] = "藏身：", ["FIND: "] = "寻找：", ["MAP  -  {0}  -  PAUSED"] = "地图  -  {0}  -  已暂停",
        ["Gold = items to find"] = "金色 = 要找的物品",
        ["{0} treasure(s) left - no item hints here"] = "还剩 {0} 件宝物 - 本关不提示位置",
        ["Green = hiding places   |   {0}   |   TAB / tap to return"] = "绿色 = 藏身处   |   {0}   |   按 TAB / 点击返回",
        ["MAP  [Tab]"] = "地图 [Tab]", ["Living Room"] = "客厅", ["Meowseum"] = "喵物馆",
        ["Pyramid of Purr-amses"] = "喵法老金字塔", ["Forbidden Kitty"] = "紫禁喵城",
        // Levels and the world tour
        ["LEVEL {0}: {1}"] = "第 {0} 关：{1}", ["NEXT {0}  >"] = "前往 {0}  >", ["BACK TO {0}"] = "回到 {0}",
        ["LIVING ROOM"] = "客厅", ["MUSEUM"] = "博物馆", ["FORBIDDEN CITY"] = "紫禁城", ["PYRAMID"] = "金字塔",
        ["THE GREAT CAT-ASTROPHE WORLD TOUR"] = "猫咪捣蛋环球之旅",
        ["Travelling to {0}..."] = "正在前往{0}…",
        ["A map was hidden in the broken treasure! The first paw mark: a museum in Europe."] = "打碎的宝物里藏着一张地图！第一个爪印：欧洲的一座博物馆。",
        ["Behind the old masters, a jade paw points east: to the Forbidden City."] = "名画背后，一只玉爪指向东方——紫禁城。",
        ["The imperial seal names the source of the power: a pyramid in Egypt."] = "玉玺揭示了力量的源头：埃及的一座金字塔。",
        ["The world belongs to the cats now. Time to go home."] = "世界已经属于猫咪了。该回家啦。",
        // Story reel
        ["STORY"] = "剧情", ["NEXT  >"] = "继续  >", ["LET'S PLAY  >"] = "开始捣蛋  >", ["THE END  >"] = "回家  >",
        ["THE FINALE  >"] = "大结局  >", ["THE END"] = "全剧终", ["Thanks for playing!"] = "感谢游玩！",
        ["LEVEL {0}: {1}  -  {2}"] = "第 {0} 关：{1}  -  {2}", ["LET'S GO  >"] = "出发  >", ["SKIP  >>"] = "跳过  >>",
        // Hiding places
        ["Under the Table"] = "桌子底下", ["Cardboard Box"] = "纸箱", ["Behind Curtain"] = "窗帘后面",
        ["Cat Tree Cubby"] = "猫爬架小窝", ["Behind the Velvet Curtain"] = "天鹅绒帘子后面", ["Cedar Chest"] = "雪松木箱",
        ["Open Sarcophagus"] = "打开的石棺", ["Restoration Crate"] = "修复木箱", ["Shipping Crate"] = "运输木箱",
        ["Tomb Doorway"] = "墓室门洞", ["Under the Display Table"] = "展示桌底下", ["Under the Offering Table"] = "供桌底下",
        ["Hide spot"] = "藏身处", ["Lacquer Chest"] = "朱漆箱", ["Sedan Chair"] = "轿子",
        ["Behind the Folding Screen"] = "屏风后面", ["Under the Altar Table"] = "供案底下",
        // Museum exhibits
        ["Souvenir Mug"] = "纪念马克杯", ["Guide Book Stack"] = "导览手册", ["Ammonite Fossil"] = "菊石化石",
        ["Terracotta Urn"] = "赤陶瓮", ["Stained Glass Lamp"] = "彩色玻璃灯", ["Miniature Portrait"] = "微型肖像画",
        ["Ming Vase"] = "明代花瓶", ["Blue Glazed Urn"] = "蓝釉瓮", ["Pharaoh Mask"] = "法老面具",
        ["Old Master Study"] = "大师习作", ["Jade Cat Figurine"] = "玉猫摆件", ["Amethyst Geode"] = "紫水晶洞",
        ["Venus Statuette"] = "维纳斯小像", ["Ruby Necklace"] = "红宝石项链", ["Royal Diamond"] = "皇家钻石",
        ["Marble Bust"] = "大理石胸像", ["Jade Urn"] = "玉瓮", ["Golden Pocket Watch"] = "金怀表",
        ["Dinosaur Egg"] = "恐龙蛋", ["Antique Globe"] = "古董地球仪", ["Royal Crown"] = "王冠",
        ["Golden Chalice"] = "黄金圣杯", ["Golden Cat Idol"] = "黄金猫神像", ["Bronze Moses"] = "青铜摩西像",
        ["Bronze Horse"] = "青铜马",
        // Pyramid relics
        ["Canopic Jar"] = "卡诺匹斯罐", ["Mini Obelisk"] = "迷你方尖碑", ["Clay Pot"] = "陶罐",
        ["Ushabti Figurine"] = "沙布提俑", ["Papyrus Scroll"] = "莎草纸卷", ["Alabaster Urn"] = "雪花石瓮",
        ["Senet Board"] = "塞尼特棋盘", ["Pharaoh's Broad Collar"] = "法老宽项圈", ["Golden Scarab"] = "黄金圣甲虫",
        ["Golden Pharaoh Mask"] = "黄金法老面具", ["Golden Ankh"] = "黄金安卡", ["Eye of Horus Amulet"] = "荷鲁斯之眼护符",
        ["Cat Mummy"] = "猫木乃伊", ["Sandstone Cat Figurine"] = "砂岩猫像", ["Lapis Heart Scarab"] = "青金石圣甲虫",
        ["Golden Capstone"] = "黄金塔尖", ["Faience Cup"] = "蓝釉陶杯", ["Bastet Idol"] = "巴斯特神像",
        ["Alabaster Oil Lamp"] = "雪花石油灯", ["Item"] = "物品",
        // Forbidden City treasures
        ["Imperial Jade Seal"] = "传国玉玺", ["Blue-and-White Dragon Vase"] = "青花龙纹瓶", ["Jade Ruyi Scepter"] = "玉如意",
        ["Court Pearl Necklace"] = "东珠朝珠", ["Cloisonne Incense Burner"] = "景泰蓝香炉", ["Gold Ingot"] = "金元宝",
        ["Jade Bi Disc"] = "玉璧", ["Bronze Ding"] = "青铜鼎", ["Terracotta Cat Warrior"] = "陶猫俑",
        ["Famille Rose Vase"] = "粉彩瓶", ["Palace Lantern"] = "宫灯", ["Calligraphy Scroll"] = "书法卷轴",
        ["Snuff Bottle"] = "鼻烟壶", ["Inkstone and Brush"] = "砚台与毛笔", ["Celadon Bowl"] = "青瓷碗",
        ["Clay Teapot"] = "紫砂壶", ["Weiqi Board"] = "围棋盘", ["Gaiwan Teacup"] = "盖碗茶杯",
        // Living room
        ["Blue Ceramic Water Bowl"] = "蓝色陶瓷水碗", ["Book Stack"] = "一摞书", ["Cat Food Bag"] = "猫粮袋",
        ["Ceramic Cat Food Bowl"] = "陶瓷猫食碗", ["Cup"] = "杯子", ["Flower Vase"] = "花瓶",
        ["Glass Cat Treat Jar"] = "玻璃零食罐", ["Laptop"] = "笔记本电脑", ["Mug"] = "马克杯", ["Pothos Plant"] = "绿萝",
        ["Sage Tissue Box"] = "纸巾盒", ["Soft Toy Mouse"] = "玩具老鼠", ["Table Lamp"] = "台灯", ["Tablet"] = "平板电脑",
        ["Television"] = "电视机", ["Window book stack - lower"] = "窗边的书（下）", ["Window book stack - top"] = "窗边的书（上）",
        ["Window coffee cup"] = "窗边咖啡杯", ["Wood Cat Photo Frame"] = "猫咪木相框", ["Blue Gold Vase"] = "蓝金花瓶",
        ["Book"] = "书", ["Bronze Bird"] = "青铜小鸟", ["Gold Trophy"] = "金奖杯", ["Headphones Stand"] = "耳机架",
        ["Mantel Clock"] = "座钟", ["Piggy Bank"] = "小猪存钱罐", ["Pocket Clock"] = "怀表", ["Silver Music Box"] = "银音乐盒",
        ["Snow Globe"] = "雪花水晶球", ["Desktop Globe"] = "桌面地球仪", ["Diamond Ring"] = "钻戒",
        ["Gold Watch"] = "金表", ["Lucky Cat"] = "招财猫", ["Sofa Pillow"] = "沙发靠垫", ["Vintage Camera"] = "老式相机", ["Treasure"] = "宝物",
    };
}
