using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
using CounterStrikeSharp.API.Modules.Timers;
using MenuManager;
using MySqlConnector;

namespace PMM_Emotes;

public class EmoteItemConfig
{
    [JsonPropertyName("Name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("IsEmote")]
    public bool IsEmote { get; set; }

    [JsonPropertyName("Permission")]
    public List<string> Permission { get; set; } = new();

    [JsonPropertyName("Trigger")]
    public List<string> Trigger { get; set; } = new();
}

public class FortniteRootConfig
{
    [JsonPropertyName("EmoteDances")]
    public List<EmoteItemConfig> EmoteDances { get; set; } = new();
}

[MinimumApiVersion(80)]
public class PmmEmotesPlugin : BasePlugin
{
    public override string ModuleName => "PMM_Emotes";
    public override string ModuleVersion => "34.5.0";
    public override string ModuleAuthor => "NXProject";

    private string _connectionString = string.Empty;
    private const string DatabaseConfigRelativePath = "csgo/addons/counterstrikesharp/configs/plugins/PMM_Emotes/PMM_Emotes.json";
    private const int ServerId = 1;
    private const string VipLayoutPath = "panorama/layout/custom_game/pmm_vip.xml";

    private IMenuApi? _menuApi;
    private readonly PluginCapability<IMenuApi> _menuCapability = new("menu:nfcore");
    private List<EmoteItemConfig> _emotes = new();
    private readonly Dictionary<int, EmoteMenuState> _activeMenus = new();

    private static Type? _hudType;
    private static PropertyInfo? _piStrLayout;
    private static MethodInfo? _miCreateEntity;
    private static MethodInfo? _miSetInputCapture;
    private static MethodInfo? _miSetHasClass;
    private static MethodInfo? _miSetDialogVar;
    private static bool _reflectionInitialized;

    private sealed class EmoteMenuState
    {
        public string Title { get; set; } = string.Empty;
        public List<EmoteItemConfig> Items { get; set; } = new();
        public int Page { get; set; }
        public CBaseEntity? Layout { get; set; }
    }

    private static readonly Dictionary<string, string> RussianTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DanceMoves"] = "Базовый танец",
        ["ElectroShuffle"] = "Электро шаффл",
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
        ["Emote_GrooveJam"] = "Грув джем",
        ["Emote_guitar"] = "Рок-гитара",
        ["Emote_HandSignals"] = "Жесты руками",
        ["Emote_Hillbilly_Shuffle"] = "Деревенский шаффл",
        ["Emote_Hip_Hop"] = "Хип-хоп",
        ["Emote_Hotstuff"] = "Горячая штучка",
        ["Emote_Hula"] = "Хула-хуп",
        ["Emote_IBreakYou"] = "Я тебя сломаю",
        ["Emote_IHeartYou"] = "Сердечко руками",
        ["Emote_InfiniDab"] = "Бесконечный дэб",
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
        ["Emote_RockPaperScissors_Rock"] = "КНБ: Камень",
        ["Emote_RockPaperScissors_Paper"] = "КНБ: Бумага",
        ["Emote_RockPaperScissors_Scissor"] = "КНБ: Ножницы",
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

    public override void Load(bool hotReload)
    {
        LoadEmotesConfig();
        LoadDatabaseConfig();
        RegisterHudClickListener();
        RegisterListener<Listeners.OnClientDisconnect>(slot => CloseEmoteHud(slot));
        RegisterListener<Listeners.OnMapStart>(_ => _activeMenus.Clear());
    }

    public override void OnAllPluginsLoaded(bool hotReload)
    {
        _menuApi = _menuCapability.Get();
    }

    private void RegisterHudClickListener()
    {
        try
        {
            var listenerType = typeof(Listeners).GetNestedType("OnCustomHudClicked", BindingFlags.Public);
            if (listenerType == null) return;

            var invokeMethod = listenerType.GetMethod("Invoke");
            if (invokeMethod == null) return;

            var parameters = invokeMethod.GetParameters();
            MethodInfo? handler = null;

            if (parameters.Length == 2)
                handler = typeof(PmmEmotesPlugin).GetMethod(nameof(HandleHudClick2), BindingFlags.NonPublic | BindingFlags.Instance);
            else if (parameters.Length == 3)
                handler = typeof(PmmEmotesPlugin).GetMethod(nameof(HandleHudClick3), BindingFlags.NonPublic | BindingFlags.Instance);

            if (handler != null)
            {
                var del = Delegate.CreateDelegate(listenerType, this, handler);
                var regMethod = typeof(BasePlugin).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(m => m.Name == nameof(RegisterListener) && m.IsGenericMethodDefinition);
                regMethod?.MakeGenericMethod(listenerType).Invoke(this, new object[] { del });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PMM_Emotes] Listener bind warning: {ex.Message}");
        }
    }

    private void HandleHudClick2(CCSPlayerController player, string buttonId)
    {
        ProcessHudClick(player, buttonId);
    }

    private void HandleHudClick3(CCSPlayerController player, CBaseEntity layout, string buttonId)
    {
        if (_activeMenus.TryGetValue(player.Slot, out var st) && st.Layout != null && st.Layout.Handle != layout.Handle)
            return;
        ProcessHudClick(player, buttonId);
    }

    private static bool EnsureHudReflection()
    {
        if (_reflectionInitialized)
            return _hudType != null && _miCreateEntity != null && _piStrLayout != null && _miSetHasClass != null && _miSetDialogVar != null;

        _reflectionInitialized = true;
        try
        {
            var cssAsm = typeof(BasePlugin).Assembly;
            _hudType = cssAsm.GetType("CounterStrikeSharp.API.Core.CCSCustomHudLayout");

            if (_hudType != null)
            {
                _piStrLayout = _hudType.GetProperty("StrLayout", BindingFlags.Public | BindingFlags.Instance);
                var genCreate = typeof(Utilities).GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == nameof(Utilities.CreateEntityByName) && m.IsGenericMethodDefinition);
                if (genCreate != null)
                    _miCreateEntity = genCreate.MakeGenericMethod(_hudType);
            }

            var extType = cssAsm.GetType("CounterStrikeSharp.API.Core.CCSCustomHudLayoutExtensions");
            if (extType != null)
            {
                _miSetInputCapture = extType.GetMethod("SetInputCaptureEnabled", BindingFlags.Public | BindingFlags.Static);
                _miSetHasClass = extType.GetMethod("SetHasClassForPlayer", BindingFlags.Public | BindingFlags.Static);
                _miSetDialogVar = extType.GetMethod("SetDialogVariableStringForPlayer", BindingFlags.Public | BindingFlags.Static);
            }

            if (_hudType != null && (_miSetHasClass == null || _miSetDialogVar == null))
            {
                _miSetInputCapture ??= _hudType.GetMethod("SetInputCaptureEnabled", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
                _miSetHasClass ??= _hudType.GetMethod("SetHasClassForPlayer", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
                _miSetDialogVar ??= _hudType.GetMethod("SetDialogVariableStringForPlayer", BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static);
            }

            Console.WriteLine($"[PMM_Emotes] HUD Reflection: hud={_hudType != null}, ext={extType != null}, class={_miSetHasClass != null}, var={_miSetDialogVar != null}, cap={_miSetInputCapture != null}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PMM_Emotes] Hud reflection error: {ex.Message}");
        }

        return _hudType != null && _miCreateEntity != null && _piStrLayout != null && _miSetHasClass != null && _miSetDialogVar != null;
    }

    private static void SetCapture(CBaseEntity layout, CCSPlayerController player, bool enabled)
    {
        if (_miSetInputCapture == null) return;
        if (_miSetInputCapture.IsStatic)
            _miSetInputCapture.Invoke(null, new object[] { layout, player, enabled });
        else
            _miSetInputCapture.Invoke(layout, new object[] { player, enabled });
    }

    private static void SetClass(CBaseEntity layout, CCSPlayerController player, string panel, string cls, bool state)
    {
        if (_miSetHasClass == null) return;
        if (_miSetHasClass.IsStatic)
            _miSetHasClass.Invoke(null, new object[] { layout, player, panel, cls, state });
        else
            _miSetHasClass.Invoke(layout, new object[] { player, panel, cls, state });
    }

    private static void SetVar(CBaseEntity layout, CCSPlayerController player, string name, string val)
    {
        if (_miSetDialogVar == null) return;
        if (_miSetDialogVar.IsStatic)
            _miSetDialogVar.Invoke(null, new object[] { layout, player, name, val });
        else
            _miSetDialogVar.Invoke(layout, new object[] { player, name, val });
    }

    private sealed class DatabaseConfig
    {
        [JsonPropertyName("ConnectionString")]
        public string ConnectionString { get; set; } = string.Empty;
    }

    private void LoadDatabaseConfig()
    {
        try
        {
            var path = Path.Combine(Server.GameDirectory, DatabaseConfigRelativePath);
            if (!File.Exists(path))
            {
                Console.WriteLine($"[PMM_Emotes] Database config not found: {path}");
                return;
            }

            var config = JsonSerializer.Deserialize<DatabaseConfig>(File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            _connectionString = config?.ConnectionString?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(_connectionString))
                Console.WriteLine("[PMM_Emotes] Database ConnectionString is empty; database permissions are disabled.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PMM_Emotes] Database config error: {ex.Message}");
        }
    }

    private void LoadEmotesConfig()
    {
        try
        {
            string cfgPath = Path.Combine(
                Server.GameDirectory,
                "csgo",
                "addons",
                "counterstrikesharp",
                "configs",
                "plugins",
                "FortniteEmotesNDances",
                "FortniteEmotesNDances.json"
            );

            if (!File.Exists(cfgPath)) return;

            var lines = File.ReadAllLines(cfgPath)
                .Where(l => !l.TrimStart().StartsWith("//"));
            string cleanJson = string.Join("\n", lines);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };

            var root = JsonSerializer.Deserialize<FortniteRootConfig>(cleanJson, options);
            if (root?.EmoteDances != null)
            {
                _emotes = root.EmoteDances;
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

        AddTimer(0.25f, () =>
        {
            if (player == null || !player.IsValid) return;
            var available = GetAvailableEmotes(player, _ => true);
            if (available.Count == 0)
            {
                player.PrintToChat(" \x04[NXProject]\x01 У вас пока нет купленных эмоций. Приобрести их можно на сайте \x06nxproject.ru/skins/");
                return;
            }

            OpenEmoteHud(player, $"ЭМОЦИИ ({available.Count})", available);
        }, TimerFlags.STOP_ON_MAPCHANGE);
    }

    [ConsoleCommand("css_dances", "Открыть меню танцев")]
    [ConsoleCommand("css_dance", "Открыть меню танцев")]
    [CommandHelper(whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDancesCommand(CCSPlayerController? player, CommandInfo info)
    {
        if (player == null || !player.IsValid) return;

        AddTimer(0.25f, () =>
        {
            if (player == null || !player.IsValid) return;
            var available = GetAvailableEmotes(player, e => !e.IsEmote);
            if (available.Count == 0)
            {
                player.PrintToChat(" \x04[NXProject]\x01 У вас пока нет купленных танцев. Приобрести их можно на сайте \x06nxproject.ru/skins/");
                return;
            }

            OpenEmoteHud(player, $"ТАНЦЫ ({available.Count})", available);
        }, TimerFlags.STOP_ON_MAPCHANGE);
    }

    private List<EmoteItemConfig> GetAvailableEmotes(CCSPlayerController player, Func<EmoteItemConfig, bool> filter)
    {
        var dbPerms = FetchPlayerDbPerms(player.SteamID);
        if (dbPerms.Count > 0)
        {
            AdminManager.AddPlayerPermissions(player, dbPerms.ToArray());
        }

        var result = new List<EmoteItemConfig>();
        foreach (var item in _emotes)
        {
            if (!filter(item)) continue;

            var itemPerms = item.Permission?
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim())
                .ToList() ?? new List<string>();

            if (itemPerms.Count == 0)
            {
                result.Add(item);
                continue;
            }

            bool hasAccess = false;
            foreach (var rawPerm in itemPerms)
            {
                string withPrefix = rawPerm.StartsWith("@emote/", StringComparison.OrdinalIgnoreCase)
                    ? rawPerm
                    : $"@emote/{rawPerm}";
                string withoutPrefix = rawPerm.StartsWith("@emote/", StringComparison.OrdinalIgnoreCase)
                    ? rawPerm.Substring(7)
                    : rawPerm;

                if (dbPerms.Contains(rawPerm) ||
                    dbPerms.Contains(withPrefix) ||
                    dbPerms.Contains(withoutPrefix) ||
                    AdminManager.PlayerHasPermissions(player, rawPerm) ||
                    AdminManager.PlayerHasPermissions(player, withPrefix))
                {
                    hasAccess = true;
                    break;
                }
            }

            if (hasAccess)
            {
                result.Add(item);
            }
        }

        return result;
    }

    private HashSet<string> FetchPlayerDbPerms(ulong steamId64)
    {
        var perms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        long diff = (long)(steamId64 - 76561197960265728UL);
        long authServer = diff & 1L;
        long authId = diff >> 1;

        string sid64Str = steamId64.ToString();
        string steam1 = $"STEAM_1:{authServer}:{authId}";
        string steam0 = $"STEAM_0:{authServer}:{authId}";
        string steam3 = $"[U:1:{diff}]";
        string accId = diff.ToString();

        try
        {
            if (string.IsNullOrWhiteSpace(_connectionString))
                return perms;

            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            const string sql = @"
                SELECT s.flags, s.expires
                FROM as_admins_servers s
                INNER JOIN as_admins a ON a.id = s.admin_id
                WHERE TRIM(a.steamid) IN (@sid64, @steam1, @steam0, @steam3, @accid)
                  AND (s.server_id = @srvid OR s.server_id = 0 OR s.server_id IS NULL)";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@sid64", sid64Str);
            cmd.Parameters.AddWithValue("@steam1", steam1);
            cmd.Parameters.AddWithValue("@steam0", steam0);
            cmd.Parameters.AddWithValue("@steam3", steam3);
            cmd.Parameters.AddWithValue("@accid", accId);
            cmd.Parameters.AddWithValue("@srvid", ServerId);

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                long expires = reader.IsDBNull(1) ? 0 : reader.GetInt64(1);
                if (expires != 0 && expires <= now) continue;

                string flags = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                var parts = flags.Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var p in parts)
                {
                    perms.Add(p.Trim());
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PMM_Emotes] DB error: {ex.Message}");
        }

        return perms;
    }

    private void OpenEmoteHud(CCSPlayerController player, string title, List<EmoteItemConfig> items)
    {
        try
        {
            if (!EnsureHudReflection())
            {
                OpenFallbackMenu(player, title, items);
                return;
            }

            CloseEmoteHud(player.Slot);

            var layout = _miCreateEntity!.Invoke(null, new object[] { "custom_hud_layout" }) as CBaseEntity;
            if (layout == null || !layout.IsValid)
            {
                OpenFallbackMenu(player, title, items);
                return;
            }

            _piStrLayout!.SetValue(layout, VipLayoutPath);
            layout.DispatchSpawn();

            var state = new EmoteMenuState
            {
                Title = title,
                Items = items,
                Page = 0,
                Layout = layout
            };
            _activeMenus[player.Slot] = state;

            RenderEmoteHud(player, state);

            AddTimer(0.15f, () =>
            {
                if (player == null || !player.IsValid) return;
                if (!_activeMenus.TryGetValue(player.Slot, out var st) || st.Layout == null || !st.Layout.IsValid) return;
                SetCapture(st.Layout, player, true);
            }, TimerFlags.STOP_ON_MAPCHANGE);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[PMM_Emotes] CustomHud error: {ex.Message}");
            OpenFallbackMenu(player, title, items);
        }
    }

    private void RenderEmoteHud(CCSPlayerController player, EmoteMenuState state)
    {
        if (state.Layout == null || !state.Layout.IsValid) return;

        var layout = state.Layout;
        const int perPage = 12;
        int totalPages = Math.Max(1, (int)Math.Ceiling(state.Items.Count / (double)perPage));
        state.Page = Math.Clamp(state.Page, 0, totalPages - 1);

        SetClass(layout, player, "vip-root", "grp-platinum", true);
        SetClass(layout, player, "vip-root", "menu-glow", true);
        SetClass(layout, player, "vip-root", "pos-center", true);
        SetClass(layout, player, "vip-root", "view-main", true);
        SetClass(layout, player, "vip-root", "view-list", false);
        SetClass(layout, player, "vip-root", "view-pick", false);
        SetClass(layout, player, "vip-root", "has-pages", totalPages > 1);
        SetClass(layout, player, "vip-root", "has-gear", false);
        SetClass(layout, player, "vip-root", "has-back", false);

        SetVar(layout, player, "vip_brand", "NX");
        SetVar(layout, player, "vip_nick", player.PlayerName);
        SetVar(layout, player, "vip_group", state.Title);
        SetVar(layout, player, "vip_exp_pre", "");
        SetVar(layout, player, "vip_exp_date", "nxproject.ru");
        SetVar(layout, player, "vip_exp_left", "");
        SetVar(layout, player, "vip_use", "▶ ИСП.");
        SetVar(layout, player, "vip_page", $"{state.Page + 1} / {totalPages}");

        int start = state.Page * perPage;
        for (int i = 0; i < perPage; i++)
        {
            string tileId = $"vt-{i}";
            int idx = start + i;
            if (idx < state.Items.Count)
            {
                var item = state.Items[idx];
                string displayTitle = RussianTitles.TryGetValue(item.Name, out var ru) ? ru : item.Name;
                string subDesc = item.IsEmote ? "Эмоция" : "Танец";

                SetClass(layout, player, tileId, "vip-hidden", false);
                SetClass(layout, player, tileId, "k-action", true);
                SetClass(layout, player, tileId, "k-toggle", false);
                SetClass(layout, player, tileId, "k-select", false);
                SetClass(layout, player, tileId, "on", true);

                SetVar(layout, player, $"vtn{i}", displayTitle);
                SetVar(layout, player, $"vts{i}", subDesc);
            }
            else
            {
                SetClass(layout, player, tileId, "vip-hidden", true);
            }
        }
    }

    private void ProcessHudClick(CCSPlayerController player, string buttonId)
    {
        if (player == null || !player.IsValid) return;
        if (!_activeMenus.TryGetValue(player.Slot, out var state)) return;

        if (buttonId == "vip-close")
        {
            CloseEmoteHud(player.Slot, player);
            return;
        }

        if (buttonId == "vip-prev")
        {
            state.Page--;
            RenderEmoteHud(player, state);
            return;
        }

        if (buttonId == "vip-next")
        {
            state.Page++;
            RenderEmoteHud(player, state);
            return;
        }

        if (buttonId.StartsWith("vt-", StringComparison.Ordinal))
        {
            if (int.TryParse(buttonId.Substring(3), out int localIdx))
            {
                int globalIdx = (state.Page * 12) + localIdx;
                if (globalIdx >= 0 && globalIdx < state.Items.Count)
                {
                    var selected = state.Items[globalIdx];
                    CloseEmoteHud(player.Slot, player);
                    PlayEmoteForPlayer(player, selected);
                }
            }
        }
    }

    private void CloseEmoteHud(int slot, CCSPlayerController? player = null)
    {
        if (_activeMenus.TryGetValue(slot, out var state))
        {
            _activeMenus.Remove(slot);
            if (state.Layout != null && state.Layout.IsValid)
            {
                if (player != null && player.IsValid)
                {
                    SetCapture(state.Layout, player, false);
                }
                state.Layout.Remove();
            }
        }
    }

    private void OpenFallbackMenu(CCSPlayerController player, string title, List<EmoteItemConfig> items)
    {
        if (_menuApi == null)
        {
            _menuApi = _menuCapability.Get();
            if (_menuApi == null) return;
        }

        IMenu menu = _menuApi.GetMenu(title);
        menu.ExitButton = true;

        foreach (var item in items)
        {
            string displayTitle = RussianTitles.TryGetValue(item.Name, out var ru) ? ru : item.Name;
            string prefix = item.IsEmote ? "★" : "♫";
            var capturedItem = item;
            menu.AddMenuOption($"{prefix} {displayTitle}", (ply, opt) =>
            {
                PlayEmoteForPlayer(ply, capturedItem);
            });
        }

        menu.Open(player);
    }

    private void PlayEmoteForPlayer(CCSPlayerController player, EmoteItemConfig item)
    {
        if (player == null || !player.IsValid) return;

        // The plugin's command argument is the configured internal emote/dance name.
        // Trigger[] contains chat aliases and must not be used as the command argument.
        string name = item.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name)) return;

        // Names come from the server-owned FortniteEmotesNDances.json config.
        // Strip quotes to prevent malformed client-command arguments.
        name = name.Replace("\"", string.Empty);
        string command = item.IsEmote ? "css_emote_old" : "css_dance_old";
        player.ExecuteClientCommandFromServer($"{command} \"{name}\"");
    }
}
