using System.Text.Json.Serialization;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Core.Capabilities;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Commands;
using CounterStrikeSharp.API.Modules.Menu;
using MenuManager;

namespace PMM_Emotes;

public class PMM_Emotes : BasePlugin, IPluginConfig<EmotesMenuConfig>
{
    public override string ModuleName => "PMM_Emotes";
    public override string ModuleVersion => "1.0.1";
    public override string ModuleAuthor => "NXProject";
    public override string ModuleDescription => "Panorama MenuManager UI for FortniteEmotesNDances";

    public EmotesMenuConfig Config { get; set; } = new();

    private IMenuApi? _menuApi;
    private static readonly PluginCapability<IMenuApi?> MenuCapability = new("menu:nfcore");

    public void OnConfigParsed(EmotesMenuConfig config)
    {
        Config = config;
    }

    public override void OnAllPluginsLoaded(bool hotReload)
    {
        _menuApi = MenuCapability.Get();
        if (_menuApi == null)
        {
            Console.WriteLine("[PMM_Emotes] MenuManagerCore (menu:nfcore) не найден!");
        }
    }

    [ConsoleCommand("css_emotes", "Открыть панорамное меню эмоций и танцев")]
    [ConsoleCommand("css_emote", "Открыть панорамное меню эмоций и танцев")]
    [CommandHelper(whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnEmotesCommand(CCSPlayerController? player, CommandInfo command)
    {
        if (player == null || !player.IsValid || player.IsBot) return;
        OpenMainMenu(player);
    }

    [ConsoleCommand("css_dances", "Открыть панорамное меню танцев")]
    [ConsoleCommand("css_dance", "Открыть панорамное меню танцев")]
    [CommandHelper(whoCanExecute: CommandUsage.CLIENT_ONLY)]
    public void OnDancesCommand(CCSPlayerController? player, CommandInfo command)
    {
        if (player == null || !player.IsValid || player.IsBot) return;
        OpenCategoryMenu(player, isDanceCategory: true);
    }

    private void OpenMainMenu(CCSPlayerController player)
    {
        if (_menuApi == null)
        {
            player.PrintToChat(" [NX] Ошибка: MenuManagerCore не загружен.");
            return;
        }

        var ownedDances = GetAvailableItems(player, isDance: true);
        var ownedEmotes = GetAvailableItems(player, isDance: false);

        // Принудительно открываем в стиле Panorama (MenuType.PanoramaMenu)
        var menu = _menuApi.NewMenuForcetype("ЭМОЦИИ И ТАНЦЫ", MenuType.PanoramaMenu);
        menu.PostSelectAction = PostSelectAction.Nothing;

        menu.AddMenuOption($"🕺 Танцы ({ownedDances.Count} шт.)", (p, opt) =>
        {
            OpenCategoryMenu(p, isDanceCategory: true);
        });

        menu.AddMenuOption($"🎭 Эмоции ({ownedEmotes.Count} шт.)", (p, opt) =>
        {
            OpenCategoryMenu(p, isDanceCategory: false);
        });

        menu.AddMenuOption($"⭐ Все доступные ({ownedDances.Count + ownedEmotes.Count} шт.)", (p, opt) =>
        {
            OpenAllOwnedMenu(p);
        });

        menu.Open(player);
    }

    private void OpenCategoryMenu(CCSPlayerController player, bool isDanceCategory)
    {
        if (_menuApi == null) return;

        string title = isDanceCategory ? "ТАНЦЫ" : "ЭМОЦИИ";
        var items = GetAvailableItems(player, isDanceCategory);

        var menu = _menuApi.NewMenuForcetype(title, MenuType.PanoramaMenu, backAction: p => OpenMainMenu(p));
        menu.PostSelectAction = PostSelectAction.Close;

        if (items.Count == 0)
        {
            menu.AddMenuOption("Нет купленных позиций (nxproject.ru/skins)", (p, opt) => { }, disabled: true);
            menu.Open(player);
            return;
        }

        foreach (var item in items)
        {
            var currentItem = item;
            menu.AddMenuOption($"{currentItem.TitleRu}  [!{currentItem.Trigger}]", (p, opt) =>
            {
                TriggerEmote(p, currentItem);
            });
        }

        menu.Open(player);
    }

    private void OpenAllOwnedMenu(CCSPlayerController player)
    {
        if (_menuApi == null) return;

        var items = new List<EmoteItemConfig>();
        items.AddRange(GetAvailableItems(player, isDance: true));
        items.AddRange(GetAvailableItems(player, isDance: false));

        var menu = _menuApi.NewMenuForcetype("МОИ ЭМОЦИИ И ТАНЦЫ", MenuType.PanoramaMenu, backAction: p => OpenMainMenu(p));
        menu.PostSelectAction = PostSelectAction.Close;

        if (items.Count == 0)
        {
            menu.AddMenuOption("Нет купленных эмоций (nxproject.ru/skins)", (p, opt) => { }, disabled: true);
            menu.Open(player);
            return;
        }

        foreach (var item in items)
        {
            var currentItem = item;
            menu.AddMenuOption($"{currentItem.TitleRu}  [!{currentItem.Trigger}]", (p, opt) =>
            {
                TriggerEmote(p, currentItem);
            });
        }

        menu.Open(player);
    }

    private List<EmoteItemConfig> GetAvailableItems(CCSPlayerController player, bool isDance)
    {
        var result = new List<EmoteItemConfig>();
        bool isRoot = AdminManager.PlayerHasPermissions(player, "@css/root");

        foreach (var item in Config.Items)
        {
            if (item.IsDance != isDance) continue;

            if (isRoot || string.IsNullOrWhiteSpace(item.Permission) || AdminManager.PlayerHasPermissions(player, item.Permission))
            {
                result.Add(item);
            }
        }

        return result;
    }

    private static void TriggerEmote(CCSPlayerController player, EmoteItemConfig item)
    {
        if (player == null || !player.IsValid) return;

        if (!player.PawnIsAlive)
        {
            player.PrintToChat(" [NX] Эмоции можно использовать только живым!");
            return;
        }

        player.ExecuteClientCommandFromServer($"say !{item.Trigger}");
    }
}

public class EmotesMenuConfig : BasePluginConfig
{
    [JsonPropertyName("Items")]
    public List<EmoteItemConfig> Items { get; set; } = new()
    {
        new EmoteItemConfig { Id = "DanceMoves", TitleRu = "Базовый танец (Dance Moves)", Trigger = "dance", Permission = "@emote/DanceMoves", IsDance = true },
        new EmoteItemConfig { Id = "ElectroShuffle", TitleRu = "Электро-шаффл", Trigger = "electro", Permission = "@emote/ElectroShuffle", IsDance = true },
        new EmoteItemConfig { Id = "Emote_AerobicChamp", TitleRu = "Чемпион аэробики", Trigger = "aerobic", Permission = "@emote/Emote_AerobicChamp", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Capoeira", TitleRu = "Капоэйра", Trigger = "capoeira", Permission = "@emote/Emote_Capoeira", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Charleston", TitleRu = "Чарльстон", Trigger = "charleston", Permission = "@emote/Emote_Charleston", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Dance_Breakdance", TitleRu = "Брейк-данс", Trigger = "breakdance", Permission = "@emote/Emote_Dance_Breakdance", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Dance_Disco_T3", TitleRu = "Диско-лихорадка", Trigger = "discodance", Permission = "@emote/Emote_Dance_Disco_T3", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Dance_Loser", TitleRu = "Take The L (Лузер)", Trigger = "loser", Permission = "@emote/Emote_Dance_Loser", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Dance_NoBones", TitleRu = "Без костей (Boneless)", Trigger = "boneless", Permission = "@emote/Emote_Dance_NoBones", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Dance_Pump", TitleRu = "Качай (Pump It Up)", Trigger = "pump", Permission = "@emote/Emote_Dance_Pump", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Dance_RideThePony", TitleRu = "На пони (Ride The Pony)", Trigger = "pony", Permission = "@emote/Emote_Dance_RideThePony", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Dance_Shoot", TitleRu = "Хайп (Shoot)", Trigger = "shoot", Permission = "@emote/Emote_Dance_Shoot", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Dance_SwipeIt", TitleRu = "Свайп (Swipe It)", Trigger = "swipe", Permission = "@emote/Emote_Dance_SwipeIt", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Dance_Worm", TitleRu = "Червяк (The Worm)", Trigger = "worm", Permission = "@emote/Emote_Dance_Worm", IsDance = true },
        new EmoteItemConfig { Id = "Emote_DG_Disco", TitleRu = "Диско DG", Trigger = "dgdisco", Permission = "@emote/Emote_DG_Disco", IsDance = true },
        new EmoteItemConfig { Id = "Emote_EasternBloc", TitleRu = "Присядка (Казачок)", Trigger = "eastern", Permission = "@emote/Emote_EasternBloc", IsDance = true },
        new EmoteItemConfig { Id = "Emote_FancyFeet", TitleRu = "Ловкие ноги (Dream Feet)", Trigger = "fancyfeet", Permission = "@emote/Emote_FancyFeet", IsDance = true },
        new EmoteItemConfig { Id = "Emote_FlossDance", TitleRu = "Флосс (Floss)", Trigger = "floss", Permission = "@emote/Emote_FlossDance", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Fresh", TitleRu = "Фреш (Fresh)", Trigger = "fresh", Permission = "@emote/Emote_Fresh", IsDance = true },
        new EmoteItemConfig { Id = "Emote_GrooveJam", TitleRu = "Грув-джем", Trigger = "jam", Permission = "@emote/Emote_GrooveJam", IsDance = true },
        new EmoteItemConfig { Id = "Emote_guitar", TitleRu = "Воздушная гитара", Trigger = "guitar", Permission = "@emote/Emote_guitar", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Hillbilly_Shuffle", TitleRu = "Кантри-шаффл", Trigger = "hillbilly", Permission = "@emote/Emote_Hillbilly_Shuffle", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Hip_Hop", TitleRu = "Хип-хоп", Trigger = "hiphop", Permission = "@emote/Emote_Hip_Hop", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Hula", TitleRu = "Хула (Гавайи)", Trigger = "hula", Permission = "@emote/Emote_Hula", IsDance = true },
        new EmoteItemConfig { Id = "Emote_InfiniDab", TitleRu = "Бесконечный дэб", Trigger = "infdab", Permission = "@emote/Emote_InfiniDab", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Intensity", TitleRu = "Техно-викинг (Intensity)", Trigger = "intensity", Permission = "@emote/Emote_Intensity", IsDance = true },
        new EmoteItemConfig { Id = "Emote_IrishJig", TitleRu = "Ирландская джига", Trigger = "irishjig", Permission = "@emote/Emote_IrishJig", IsDance = true },
        new EmoteItemConfig { Id = "Emote_KoreanEagle", TitleRu = "Корейский орёл", Trigger = "eagle", Permission = "@emote/Emote_KoreanEagle", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Kpop", TitleRu = "K-Pop (True Heart)", Trigger = "kpop", Permission = "@emote/Emote_Kpop", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Laugh", TitleRu = "Злорадный смех", Trigger = "laugh", Permission = "@emote/Emote_Laugh", IsDance = true },
        new EmoteItemConfig { Id = "Emote_LivingLarge", TitleRu = "На широкую ногу", Trigger = "livinglarge", Permission = "@emote/Emote_LivingLarge", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Maracas", TitleRu = "Маракасы", Trigger = "maracas", Permission = "@emote/Emote_Maracas", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Mask_Off", TitleRu = "Orange Justice", Trigger = "orangejustice", Permission = "@emote/Emote_Mask_Off", IsDance = true },
        new EmoteItemConfig { Id = "Emote_PopLock", TitleRu = "Поп-лок", Trigger = "poplock", Permission = "@emote/Emote_PopLock", IsDance = true },
        new EmoteItemConfig { Id = "Emote_PopRock", TitleRu = "Поп-рок", Trigger = "poprock", Permission = "@emote/Emote_PopRock", IsDance = true },
        new EmoteItemConfig { Id = "Emote_RobotDance", TitleRu = "Танец робота", Trigger = "robot", Permission = "@emote/Emote_RobotDance", IsDance = true },
        new EmoteItemConfig { Id = "Emote_SmoothDrive", TitleRu = "Плавный драйв", Trigger = "drive", Permission = "@emote/Emote_SmoothDrive", IsDance = true },
        new EmoteItemConfig { Id = "Emote_TechnoZombie", TitleRu = "Техно-зомби", Trigger = "zombie", Permission = "@emote/Emote_TechnoZombie", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Twist", TitleRu = "Твист", Trigger = "twist", Permission = "@emote/Emote_Twist", IsDance = true },
        new EmoteItemConfig { Id = "Emote_WarehouseDance", TitleRu = "Танец на складе", Trigger = "warehouse", Permission = "@emote/Emote_WarehouseDance", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Wiggle", TitleRu = "Волна (Wiggle)", Trigger = "wiggle", Permission = "@emote/Emote_Wiggle", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Youre_Awesome", TitleRu = "Ты супер!", Trigger = "awesome", Permission = "@emote/Emote_Youre_Awesome", IsDance = true },
        new EmoteItemConfig { Id = "Emote_Zippy_Dance", TitleRu = "Шустрый танец", Trigger = "zippy", Permission = "@emote/Emote_Zippy_Dance", IsDance = true },

        new EmoteItemConfig { Id = "Emote_BandOfTheFort", TitleRu = "Лучшие друзья (Best Mates)", Trigger = "bestmate", Permission = "@emote/Emote_BandOfTheFort", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Bendy", TitleRu = "Гибкость (Bendy)", Trigger = "bendy", Permission = "@emote/Emote_Bendy", IsDance = false },
        new EmoteItemConfig { Id = "Emote_BlowKiss", TitleRu = "Воздушный поцелуй", Trigger = "kiss", Permission = "@emote/Emote_BlowKiss", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Bring_It_On", TitleRu = "Ну давай! (Bring It On)", Trigger = "bringiton", Permission = "@emote/Emote_Bring_It_On", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Calculated", TitleRu = "Всё просчитано", Trigger = "calculated", Permission = "@emote/Emote_Calculated", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Celebration", TitleRu = "Празднование", Trigger = "celebration", Permission = "@emote/Emote_Celebration", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Chicken", TitleRu = "Цыплёнок", Trigger = "chicken", Permission = "@emote/Emote_Chicken", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Chug", TitleRu = "Залпом!", Trigger = "chug", Permission = "@emote/Emote_Chug", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Confused", TitleRu = "Растерянность", Trigger = "confused", Permission = "@emote/Emote_Confused", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Cry", TitleRu = "Плач (Waterworks)", Trigger = "cry", Permission = "@emote/Emote_Cry", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Dab", TitleRu = "Дэб (Dab)", Trigger = "dab", Permission = "@emote/Emote_Dab", IsDance = false },
        new EmoteItemConfig { Id = "Emote_DustingOffHands", TitleRu = "Отряхнуть руки", Trigger = "dusthands", Permission = "@emote/Emote_DustingOffHands", IsDance = false },
        new EmoteItemConfig { Id = "Emote_DustOffShoulders", TitleRu = "Отряхнуть плечи", Trigger = "dustshoulders", Permission = "@emote/Emote_DustOffShoulders", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Facepalm", TitleRu = "Фейспалм", Trigger = "facepalm", Permission = "@emote/Emote_Facepalm", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Fishing", TitleRu = "На крючке (Рыбалка)", Trigger = "fish", Permission = "@emote/Emote_Fishing", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Flex", TitleRu = "Показать бицепс", Trigger = "flex", Permission = "@emote/Emote_Flex", IsDance = false },
        new EmoteItemConfig { Id = "Emote_FlippnSexy", TitleRu = "Сальто на бок", Trigger = "flipsexy", Permission = "@emote/Emote_FlippnSexy", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Fonzie_Pistol", TitleRu = "Пистолеты из пальцев", Trigger = "pow", Permission = "@emote/Emote_Fonzie_Pistol", IsDance = false },
        new EmoteItemConfig { Id = "Emote_golfclap", TitleRu = "Хлопки в ладоши", Trigger = "clap", Permission = "@emote/Emote_golfclap", IsDance = false },
        new EmoteItemConfig { Id = "Emote_HandSignals", TitleRu = "Жесты руками", Trigger = "handsignals", Permission = "@emote/Emote_HandSignals", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Hotstuff", TitleRu = "Горячая штучка", Trigger = "hotstuff", Permission = "@emote/Emote_Hotstuff", IsDance = false },
        new EmoteItemConfig { Id = "Emote_IBreakYou", TitleRu = "Я тебя сломаю", Trigger = "ibreakyou", Permission = "@emote/Emote_IBreakYou", IsDance = false },
        new EmoteItemConfig { Id = "Emote_IHeartYou", TitleRu = "Сердечко руками", Trigger = "iheartyou", Permission = "@emote/Emote_IHeartYou", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Luchador", TitleRu = "Лучадор", Trigger = "luchador", Permission = "@emote/Emote_Luchador", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Make_It_Rain", TitleRu = "Денежный дождь", Trigger = "makeitrain", Permission = "@emote/Emote_Make_It_Rain", IsDance = false },
        new EmoteItemConfig { Id = "Emote_NotToday", TitleRu = "Не сегодня", Trigger = "nottoday", Permission = "@emote/Emote_NotToday", IsDance = false },
        new EmoteItemConfig { Id = "Emote_RockPaperScissor_Rock", TitleRu = "КНБ: Камень", Trigger = "rock", Permission = "@emote/Emote_RockPaperScissor_Rock", IsDance = false },
        new EmoteItemConfig { Id = "Emote_RockPaperScissor_Paper", TitleRu = "КНБ: Бумага", Trigger = "paper", Permission = "@emote/Emote_RockPaperScissor_Paper", IsDance = false },
        new EmoteItemConfig { Id = "Emote_RockPaperScissor_Scissor", TitleRu = "КНБ: Ножницы", Trigger = "scissor", Permission = "@emote/Emote_RockPaperScissor_Scissor", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Salt", TitleRu = "Посолить (Pure Salt)", Trigger = "salt", Permission = "@emote/Emote_Salt", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Salute", TitleRu = "Воинское приветствие", Trigger = "salute", Permission = "@emote/Emote_Salute", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Snap", TitleRu = "Щелчок пальцами", Trigger = "snap", Permission = "@emote/Emote_Snap", IsDance = false },
        new EmoteItemConfig { Id = "Emote_StageBow", TitleRu = "Поклон со сцены", Trigger = "bow", Permission = "@emote/Emote_StageBow", IsDance = false },
        new EmoteItemConfig { Id = "Emote_ThumbsDown", TitleRu = "Палец вниз", Trigger = "thumbsdown", Permission = "@emote/Emote_ThumbsDown", IsDance = false },
        new EmoteItemConfig { Id = "Emote_ThumbsUp", TitleRu = "Палец вверх", Trigger = "thumbsup", Permission = "@emote/Emote_ThumbsUp", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Wave", TitleRu = "Помахать рукой", Trigger = "wave", Permission = "@emote/Emote_Wave", IsDance = false },
        new EmoteItemConfig { Id = "Emote_Yeet", TitleRu = "Бросок (Yeet)", Trigger = "yeet", Permission = "@emote/Emote_Yeet", IsDance = false }
    };
}
