using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Core.Capabilities;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Menu;
using MenuManager;
using MySqlConnector;

namespace PMM_Emotes;

[MinimumApiVersion(300)]
public class PmmEmotesPlugin : BasePlugin
{
    public override string ModuleName => "PMM_Emotes";
    public override string ModuleVersion => "17.0.0";
    public override string ModuleAuthor => "NXProject";

    private const string ConnStr = "Server=mysql.4ebecce1efc.hosting.myjino.ru;Port=3306;Database=j35872801_cs2mg;Uid=j35872801_cs2mg;Pwd=201922lol;";
    private const int ServerId = 1;

    private IMenuApi? _menuApi;
    private readonly PluginCapability<IMenuApi> _menuCapability = new("menu:nfcore");
    private List<EmoteItemConfig> _emotes = new();
    private MethodInfo? _getHudMethod;
    private MethodInfo? _setDialogVarMethod;

    private static readonly Dictionary<string, string> RussianTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DanceMoves"] = "Базовый танец",
        ["ElectroShuffle"] = "Электро Шаффл",
        ["Emote_AerobicChamp"] = "Чемпион аэробики",
        ["Emote_BandOfTheFort"] = "Лучшие друзья",
        ["Emote_Bendy"] = "Гибкость",
        ["Emote_BlowKiss"] = "Воздушный поцелуй",
        ["Emote_Bring_It_On"] = "Давай, нападай!",
        ["Emote_Calculated"] = "Всё просчитано",
        ["Emote_Capoeira"] = "Капоэйра",
        ["Emote_Celebration"] = "Празднование",
        ["Emote_Charleston"] = "Чарльстон",
        ["Emote_Chicken"] = "Танец цыплёнка",
        ["Emote_Chug"] = "Залпом",
        ["Emote_Confused"] = "Растерянность",
        ["Emote_Cry"] = "Плач",
        ["Emote_Dab"] = "Дэб",
        ["Emote_Dance_Breakdance"] = "Брейк-данс",
        ["Emote_Dance_Disco_T3"] = "Диско-лихорадка",
        ["Emote_Dance_Loser"] = "Лузер (Take The L)",
        ["Emote_Dance_NoBones"] = "Без костей",
        ["Emote_Dance_Pump"] = "Качаем (Pump)",
        ["Emote_Dance_RideThePony"] = "На коне",
        ["Emote_Dance_Shoot"] = "Хайп (Shoot)",
        ["Emote_Dance_SwipeIt"] = "Свайп",
        ["Emote_Dance_Worm"] = "Червяк",
        ["Emote_DG_Disco"] = "Ночное диско",
        ["Emote_DustingOffHands"] = "Отряхнуть руки",
        ["Emote_DustOffShoulders"] = "Отряхнуть плечи",
        ["Emote_EasternBloc"] = "Восточный блок",
        ["Emote_Facepalm"] = "Фейспалм",
        ["Emote_FancyFeet"] = "Ловкие ноги",
        ["Emote_Fishing"] = "Рыбалка",
        ["Emote_Flex"] = "Показать бицепс",
        ["Emote_FlippnSexy"] = "Сальто назад",
        ["Emote_FlossDance"] = "Флосс",
        ["Emote_Fonzie_Pistol"] = "Пистолетики",
        ["Emote_Fresh"] = "Фреш",
        ["Emote_golfclap"] = "Вежливые хлопки",
        ["Emote_GrooveJam"] = "Грув Джем",
        ["Emote_guitar"] = "Рок-гитара",
        ["Emote_HandSignals"] = "Жесты руками",
        ["Emote_Hillbilly_Shuffle"] = "Деревенский шаффл",
        ["Emote_Hip_Hop"] = "Хип-хоп",
        ["Emote_Hotstuff"] = "Горячая штучка",
        ["Emote_Hula"] = "Хула-хуп",
        ["Emote_IBreakYou"] = "Я тебя сломаю",
        ["Emote_IHeartYou"] = "Сердечко руками",
        ["Emote_InfiniDab"] = "Бесконечный Дэб",
        ["Emote_Intensity"] = "Техно-викинг",
        ["Emote_IrishJig"] = "Ирландская джига",
        ["Emote_KoreanEagle"] = "Корейский орёл",
        ["Emote_Kpop"] = "K-Pop",
        ["Emote_Laugh"] = "Злорадный смех",
        ["Emote_LivingLarge"] = "На широкую ногу",
        ["Emote_Luchador"] = "Лучадор",
        ["Emote_Make_It_Rain"] = "Денежный дождь",
        ["Emote_Maracas"] = "Маракасы",
        ["Emote_Mask_Off"] = "Оранжевое правосудие",
        ["Emote_NotToday"] = "Не сегодня",
        ["Emote_PopLock"] = "Поп-лок",
        ["Emote_PopRock"] = "Поп-рок",
        ["Emote_RobotDance"] = "Танец робота",
        ["Emote_RockPaperScissor_Rock"] = "КНБ: Камень",
        ["Emote_RockPaperScissor_Paper"] = "КНБ: Бумага",
        ["Emote_RockPaperScissor_Scissor"] = "КНБ: Ножницы",
        ["Emote_Salt"] = "Посолить",
        ["Emote_Salute"] = "Воинское приветствие",
        ["Emote_SmoothDrive"] = "Плавный драйв",
        ["Emote_Snap"] = "Щелчок Таноса",
        ["Emote_StageBow"] = "Поклон на сцене",
        ["Emote_TechnoZombie"] = "Техно-зомби",
        ["Emote_ThumbsDown"] = "Палец вниз",
        ["Emote_ThumbsUp"] = "Палец вверх",
        ["Emote_Twist"] = "Твист",
        ["Emote_WarehouseDance"] = "Танец на складе",
        ["Emote_Wave"] = "Помахать рукой",
        ["Emote_Wiggle"] = "Волна",
        ["Emote_Yeet"] = "Бросок (Yeet)",
        ["Emote_Youre_Awesome"] = "Ты супер!",
        ["Emote_Zippy_Dance"] = "Энергичный танец"
    };

    public override void OnAllPluginsLoaded(bool hotReload)
    {
        _menuApi = _menuCapability.Get();
        LoadEmotesConfig();
        InitHudReflection();
    }

    private void InitHudReflection()
    {
        try
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var extType = asm.GetType("CounterStrikeSharp.API.Core.CCSCustomHudLayoutExtensions");
                if (extType != null)
                {
                    _getHudMethod = extType.GetMethod("GetCustomHudLayout", BindingFlags.Public | BindingFlags.Static);
                    break;
                }
            }
        }
        catch { }
    }

    private void PatchHeaderOnce(CCSPlayerController player, int count)
    {
        if (player == null || !player.IsValid || player.IsBot || _getHudMethod == null) return;
        try
        {
            var hud = _getHudMethod.Invoke(null, new object[] { player });
            if (hud == null) return;

            _setDialogVarMethod ??= hud.GetType().GetMethod("SetDialogVariableStringForPlayer", BindingFlags.Public | BindingFlags.Instance);
            if (_setDialogVarMethod != null)
            {
                _setDialogVarMethod.Invoke(hud, new object[] { player, "vip_brand", "ANIM" });
                _setDialogVarMethod.Invoke(hud, new object[] { player, "vip_group", "МЕНЮ АНИМАЦИЙ" });
                _setDialogVarMethod.Invoke(hud, new object[] { player, "vip_exp_pre", "доступно:" });
                _setDialogVarMethod.Invoke(hud, new object[] { player, "vip_exp_date", $"{count} шт." });
                _setDialogVarMethod.Invoke(hud, new object[] { player, "vip_exp_left", "" });
            }
        }
        catch { }
    }

    private void LoadEmotesConfig()
    {
        try
        {
            string path = Path.Combine(Server.GameDirectory, "csgo", "addons", "counterstrikesharp", "configs", "plugins", "FortniteEmotesNDances", "FortniteEmotesNDances.json");
            if (!File.Exists(path)) return;

            var lines = File.ReadAllLines(path).Where(l => !l.TrimStart().StartsWith("//"));
            string json = string.Join("\n", lines);

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var cfg = JsonSerializer.Deserialize<FortniteRootConfig>(json, options);
            if (cfg?.EmoteDances != null)
            {
                _emotes = cfg.EmoteDances;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PMM_Emotes] Config load error: {ex.Message}");
        }
    }

    [ConsoleCommand("css_emotes", "Открыть меню эмоций и танцев")]
    [ConsoleCommand("css_emote", "Открыть меню эмоций и танцев")]
    [CommandHelper(whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnEmotesCommand(CCSPlayerController? player, CommandInfo info)
    {
        if (player == null || !player.IsValid) return;
        AddTimer(0.2f, () =>
        {
            if (player.IsValid) OpenMainMenu(player);
        });
    }

    [ConsoleCommand("css_dances", "Открыть меню танцев")]
    [ConsoleCommand("css_dance", "Открыть меню танцев")]
    [CommandHelper(whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDancesCommand(CCSPlayerController? player, CommandInfo info)
    {
        if (player == null || !player.IsValid) return;
        AddTimer(0.2f, () =>
        {
            if (player.IsValid) OpenCategoryMenu(player, "Танцы", e => !e.IsEmote);
        });
    }

    private HashSet<string> FetchPlayerDbPerms(ulong steamId64)
    {
        var perms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var conn = new MySqlConnection(ConnStr);
            conn.Open();
            using var cmd = new MySqlCommand(@"
                SELECT s.flags, s.expires
                FROM as_admins_servers s
                INNER JOIN as_admins a ON a.id = s.admin_id
                WHERE a.steamid = @sid64 AND s.server_id = @srvid", conn);
            cmd.Parameters.AddWithValue("@sid64", steamId64.ToString());
            cmd.Parameters.AddWithValue("@srvid", ServerId);

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                long exp = reader.IsDBNull(1) ? 0 : reader.GetInt64(1);
                if (exp == 0 || exp > now)
                {
                    string flags = reader.IsDBNull(0) ? "" : reader.GetString(0);
                    foreach (var part in flags.Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        perms.Add(part.Trim());
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PMM_Emotes] DB error: {ex.Message}");
        }
        return perms;
    }

    private void OpenMainMenu(CCSPlayerController player)
    {
        if (_emotes.Count == 0) LoadEmotesConfig();

        var available = GetAvailableEmotes(player);
        if (available.Count == 0)
        {
            player.PrintToChat(" \x04[NXProject]\x01 У вас пока нет купленных эмоций. Приобрести их можно на сайте \x06nxproject.ru/skins/");
            return;
        }

        int dancesCount = available.Count(e => !e.IsEmote);
        int emotesCount = available.Count(e => e.IsEmote);

        var menu = new ChatMenu("Эмоции и Танцы");
        menu.AddMenuOption($"Танцы ({dancesCount})", (p, _) => OpenCategoryMenu(p, "Танцы", e => !e.IsEmote));
        menu.AddMenuOption($"Эмоции ({emotesCount})", (p, _) => OpenCategoryMenu(p, "Эмоции", e => e.IsEmote));
        menu.AddMenuOption($"Все доступные ({available.Count})", (p, _) => OpenCategoryMenu(p, "Все эмоции и танцы", _ => true));
        CounterStrikeSharp.API.Modules.Menu.MenuManager.OpenChatMenu(player, menu);

        int count = available.Count;
        AddTimer(0.45f, () => PatchHeaderOnce(player, count));
    }

    private void OpenCategoryMenu(CCSPlayerController player, string title, Func<EmoteItemConfig, bool> filter)
    {
        var allAvailable = GetAvailableEmotes(player);
        var list = allAvailable.Where(filter).ToList();
        if (list.Count == 0)
        {
            player.PrintToChat($" \x04[NXProject]\x01 В категории «{title}» пока нет купленных позиций.");
            return;
        }

        var menu = new ChatMenu(title);
        foreach (var item in list)
        {
            string ruName = RussianTitles.TryGetValue(item.Name, out var mapped) ? mapped : item.Name;
            menu.AddMenuOption(ruName, (p, _) =>
            {
                PlayEmoteForPlayer(p, item);
            });
        }

        CounterStrikeSharp.API.Modules.Menu.MenuManager.OpenChatMenu(player, menu);

        int count = allAvailable.Count;
        AddTimer(0.45f, () => PatchHeaderOnce(player, count));
    }

    private void PlayEmoteForPlayer(CCSPlayerController player, EmoteItemConfig item)
    {
        if (player == null || !player.IsValid || !player.PlayerPawn.IsValid) return;

        int slot = player.Slot;
        string emoteName = item.Name;
        bool isEmote = item.IsEmote;

        AddTimer(0.35f, () =>
        {
            var p = Utilities.GetPlayerFromSlot(slot);
            if (p == null || !p.IsValid || !p.PlayerPawn.IsValid) return;

            var flags = p.PlayerPawn.Value?.Flags ?? 0;
            bool onGround = (flags & (uint)PlayerFlags.FL_ONGROUND) != 0;
            if (!onGround)
            {
                p.PrintToChat(" \x02[NXProject]\x01 Встаньте на землю, чтобы запустить анимацию!");
                return;
            }

            if (p.PlayerPawn.Value != null)
            {
                p.PlayerPawn.Value.AbsVelocity.X = 0;
                p.PlayerPawn.Value.AbsVelocity.Y = 0;
                p.PlayerPawn.Value.AbsVelocity.Z = 0;
            }

            string safeName = p.PlayerName.Replace("\"", "");
            string cmd = isEmote ? $"css_setemote \"{safeName}\" {emoteName}" : $"css_setdance \"{safeName}\" {emoteName}";
            Server.ExecuteCommand(cmd);
        });
    }

    private List<EmoteItemConfig> GetAvailableEmotes(CCSPlayerController player)
    {
        var dbPerms = FetchPlayerDbPerms(player.SteamID);
        foreach (var p in dbPerms)
        {
            if (p.StartsWith("@emote/", StringComparison.OrdinalIgnoreCase))
            {
                AdminManager.AddPlayerPermissions(player, p);
            }
        }

        var result = new List<EmoteItemConfig>();
        foreach (var item in _emotes)
        {
            var perms = item.Permission.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
            if (perms.Count == 0 || perms.Any(perm => dbPerms.Contains(perm)))
            {
                result.Add(item);
            }
        }
        return result;
    }

    private class FortniteRootConfig
    {
        [JsonPropertyName("EmoteDances")]
        public List<EmoteItemConfig> EmoteDances { get; set; } = new();
    }

    private class EmoteItemConfig
    {
        [JsonPropertyName("Name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("IsEmote")]
        public bool IsEmote { get; set; }

        [JsonPropertyName("Permission")]
        public List<string> Permission { get; set; } = new();

        [JsonPropertyName("Trigger")]
        public List<string> Trigger { get; set; } = new();
    }
}
