using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace FarmClear;

/// <summary>
/// Dashboard visual (IClickableMenu nativo) dividido em setores (abas):
///   Fazenda  — arar, limpar, plantação, drops
///   Area     — controle fino da area (tamanho, posicao, passo)
///   Repor    — repoe pedras, grama, arvores, ervas e galhos
///   Tempo    — parar o tempo, hora e data
///   Jogador  — energia infinita, invencibilidade, velocidade, dinheiro e total arrecadado
///   Pesca    — captura instantanea e peixe escolhido
///   Teleporte— vai para locais principais do mapa
/// Tamanho: botoes A- / A+ (ou UiScalePercent no config.json). Padrao: ajusta a tela.
/// Abrir/fechar com a tecla configurada (padrão F8).
/// </summary>
internal sealed class FarmClearMenu : IClickableMenu
{
    private enum Tab { Farm = 0, Area = 1, Restore = 2, Time = 3, Player = 4, Fish = 5, Teleport = 6 }

    // -----------------------------------------------------------------------
    // Dimensões e posições (relativas ao canto do painel)
    // -----------------------------------------------------------------------
    private const int PanelW = 760;
    private const int PanelH = 680;
    private const int Pad    = 24;
    private const int BtnH   = 44;
    private const int CbH    = 30;
    private const int CbBox  = 20;

    private const int ColW      = 340;
    private const int RightColX = Pad + 372;

    private const int TitleRelY    = 16;
    private const int TabRelY      = 62;
    private const int TabW         = 98;
    private const int TabSepRelY   = 112;
    private const int HeadRelY     = 124;   // primeiro título de seção em cada aba

    private const int FooterSepRelY = 556;
    private const int StatusRelY    = 566;

    // ── Aba Fazenda ────────────────────────────────────────────────────────
    private const int RadiusRelY    = 146;
    private const int AreaLblRelY   = 198;
    private const int FarmSep1RelY  = 226;
    private const int ColHeadRelY   = 236;
    private const int ColFirstRelY  = 256;
    private const int BehHeadRelY   = 386;
    private const int BehCbRelY     = 406;
    private const int FarmSep2RelY  = 446;
    private const int ProtHeadRelY  = 454;
    private const int ProtRow0RelY  = 474;

    // ── Aba Tempo ──────────────────────────────────────────────────────────
    private const int DateLineRelY   = 146;
    private const int TimeLineRelY   = 172;
    private const int FreezeRelY     = 206;
    private const int TimeSep1RelY   = 244;
    private const int HourHeadRelY   = 254;
    private const int ShiftRowRelY   = 276;
    private const int PresetRowRelY  = 328;
    private const int TimeSep2RelY   = 382;
    private const int DateHeadRelY   = 392;
    private static readonly int[] DateRowRelY = { 416, 462, 508 };

    // ── Aba Area ───────────────────────────────────────────────────────────
    private const int AreaHintRelY   = 172;
    private const int AreaSep1RelY   = 204;
    private const int PresetHeadRelY = 214;
    private const int AreaPresetRowRelY = 236;
    private const int AreaSep2RelY   = 290;
    private const int FineHeadRelY   = 300;
    private const int StepRowRelY    = 322;
    private const int WidthRowRelY   = 364;
    private const int HeightRowRelY  = 406;
    private const int MoveRowRelY    = 448;
    private const int AreaActRelY    = 500;

    private static readonly int[] Steps = { 1, 2, 5, 10 };

    // ── Aba Jogador ────────────────────────────────────────────────────────
    private const int PlayerEnergyRelY = 146;
    private const int PlayerInvRelY    = 176;
    private const int MoveHeadRelY     = 226;
    private const int SpeedCbRelY      = 248;
    private const int SpeedRowRelY     = 290;
    private const int MoneyHeadRelY    = 346;
    private const int MoneyStepRelY    = 368;
    private const int MoneyRowRelY     = 412;
    private const int TotalRowRelY     = 456;

    // ── Aba Teleporte ──────────────────────────────────────────────────────
    private const int TpFirstRelY = 146;
    private const int TpRowH      = 52;

    // ── Aba Pesca ──────────────────────────────────────────────────────────
    private const int FishCbRelY   = 146;
    private const int FishHeadRelY = 200;
    private const int FishRowRelY  = 224;
    private const int FishOffRelY  = 274;

    // -----------------------------------------------------------------------
    // Estado compartilhado e callbacks
    // -----------------------------------------------------------------------
    private readonly ClearOptions _options;
    private readonly TimeOptions  _time;

    private readonly Action<int> _onNearby;
    private readonly Action      _onScan;
    private readonly Action      _onClear;
    private readonly Action      _onCancel;

    private readonly Func<int, string>      _onShiftTime;
    private readonly Func<int, string>      _onSetTime;
    private readonly Func<int, int, int, string> _onApplyDate;   // (dia, estacao 0-3, ano)

    private readonly Func<Rectangle?>                  _getArea;
    private readonly Func<int, int, int, int, string> _onAreaChange;   // (dx, dy, dw, dh) -> rotulo da area
    private readonly Func<string>                      _onAreaCenter;
    private readonly Func<string>                      _onCountFree;
    private readonly Func<string>                      _onRestore;

    // -----------------------------------------------------------------------
    // Estado exibido
    // -----------------------------------------------------------------------
    private Tab         _tab        = Tab.Farm;

    private string      _areaLabel  = "Nenhuma area selecionada.";
    private ScanResult? _scan       = null;
    private string      _status     = "Escolha um raio para definir a area.";
    private bool        _canClear   = false;

    private string      _timeStatus   = "Ajuste a hora ou a data com os botoes.";
    private string      _playerStatus = "";
    private string      _fishStatus   = "";
    private string      _restoreStatus = "";
    private string      _tpStatus     = "";
    private int         _moneyStepIdx = 1;   // 10.000
    private int         _stepIdx      = 0;

    // Data escolhida nos seletores (aplicada só ao clicar em "Aplicar data")
    private int _selDay;
    private int _selSeason;
    private int _selYear;

    // -----------------------------------------------------------------------
    // Widgets
    // -----------------------------------------------------------------------
    private readonly ClickableComponent[] _tabs = new ClickableComponent[7];
    private List<ClickableComponent> _global = new();   // botoes A- / A+ (todas as abas)
    private float _scale = 1f;
    private readonly Action<int> _onScaleChanged;
    private readonly Dictionary<Tab, List<ClickableComponent>> _widgets = new();

    private static readonly string[] TabLabels = { "Fazenda", "Area", "Repor", "Tempo", "Jogador", "Pesca", "Teleporte" };

    public FarmClearMenu(
        ClearOptions options,
        TimeOptions timeOptions,
        Action<int> onNearby,
        Action onScan,
        Action onClear,
        Action onCancel,
        Func<int, string> onShiftTime,
        Func<int, string> onSetTime,
        Func<int, int, int, string> onApplyDate,
        Func<Rectangle?> getArea,
        Func<int, int, int, int, string> onAreaChange,
        Func<string> onAreaCenter,
        Func<string> onCountFree,
        Func<string> onRestore,
        Action<int> onScaleChanged)
        : base(
            Math.Max(0, (int)((Game1.uiViewport.Width  / PickScale(options) - PanelW) / 2)),
            Math.Max(0, (int)((Game1.uiViewport.Height / PickScale(options) - PanelH) / 2)),
            PanelW, PanelH,
            showUpperRightCloseButton: true)
    {
        _options     = options;
        _time        = timeOptions;
        _onNearby    = onNearby;
        _onScan      = onScan;
        _onClear     = onClear;
        _onCancel    = onCancel;
        _onShiftTime = onShiftTime;
        _onSetTime   = onSetTime;
        _onApplyDate = onApplyDate;
        _getArea      = getArea;
        _onAreaChange = onAreaChange;
        _onAreaCenter = onAreaCenter;
        _onCountFree  = onCountFree;
        _onRestore    = onRestore;
        _onScaleChanged = onScaleChanged;
        _scale        = PickScale(options);

        ReloadSelectedDate();
        BuildLayout();
    }

    // -----------------------------------------------------------------------
    // Escala da interface
    // -----------------------------------------------------------------------

    /// <summary>
    /// Escala do painel: o valor do config/botoes A- A+ ou, no automatico, a maior que cabe na tela.
    /// </summary>
    private static float PickScale(ClearOptions o)
    {
        if (o.UiScalePercent > 0)
            return Math.Clamp(o.UiScalePercent, 60, 250) / 100f;

        float fit = Math.Min(Game1.uiViewport.Width * 0.96f / PanelW, Game1.uiViewport.Height * 0.94f / PanelH);
        return Math.Clamp(fit, 0.7f, 2f);
    }

    private void ApplyScale(int percent)
    {
        percent = Math.Clamp(percent, 60, 250);
        _options.UiScalePercent = percent;
        _scale = percent / 100f;

        // Reposiciona o painel no centro da tela (em coordenadas "virtuais", ja divididas pela escala)
        xPositionOnScreen = Math.Max(0, (int)((Game1.uiViewport.Width  / _scale - PanelW) / 2));
        yPositionOnScreen = Math.Max(0, (int)((Game1.uiViewport.Height / _scale - PanelH) / 2));

        if (upperRightCloseButton is not null)
            upperRightCloseButton.bounds = new Rectangle(xPositionOnScreen + width - 36, yPositionOnScreen - 8, 48, 48);

        BuildLayout();
        _onScaleChanged(percent);
    }

    private void ReloadSelectedDate()
    {
        _selDay    = Math.Clamp(Game1.dayOfMonth, 1, TimeEngine.DaysPerSeason);
        _selSeason = TimeEngine.CurrentSeasonIndex;
        _selYear   = Math.Clamp(Game1.year, 1, TimeEngine.MaxYear);
    }

    // -----------------------------------------------------------------------
    // Layout
    // -----------------------------------------------------------------------

    private void Add(Tab tab, string name, string label, int relX, int relY, int w, int h)
    {
        if (!_widgets.TryGetValue(tab, out var list))
            _widgets[tab] = list = new List<ClickableComponent>();

        list.Add(new ClickableComponent(
            new Rectangle(xPositionOnScreen + relX, yPositionOnScreen + relY, w, h),
            name, label));
    }

    private void BuildLayout()
    {
        foreach (Tab t in Enum.GetValues(typeof(Tab)))
            _widgets[t] = new List<ClickableComponent>();

        // Botoes de tamanho (A- / A+), presentes em todas as abas
        _global = new List<ClickableComponent>
        {
            new(new Rectangle(xPositionOnScreen + Pad,      yPositionOnScreen + TitleRelY + 4, 52, 38), "btn:ui-", "A-"),
            new(new Rectangle(xPositionOnScreen + Pad + 58, yPositionOnScreen + TitleRelY + 4, 52, 38), "btn:ui+", "A+"),
        };

        // Abas
        for (int i = 0; i < _tabs.Length; i++)
        {
            _tabs[i] = new ClickableComponent(
                new Rectangle(xPositionOnScreen + Pad + i * (TabW + 4), yPositionOnScreen + TabRelY, TabW, BtnH),
                "tab" + i, TabLabels[i]);
        }

        // ── FAZENDA ──────────────────────────────────────────────────────
        const int bw = 150;
        Add(Tab.Farm, "btn:r5",  "Raio 5",  Pad,                RadiusRelY, bw, BtnH);
        Add(Tab.Farm, "btn:r8",  "Raio 8",  Pad + (bw + 8),     RadiusRelY, bw, BtnH);
        Add(Tab.Farm, "btn:r15", "Raio 15", Pad + (bw + 8) * 2, RadiusRelY, bw, BtnH);

        string[] removeNames  = { "cb:trees", "cb:stones", "cb:weeds", "cb:twigs", "cb:grass" };
        string[] removeLabels = { "Arvores (e troncos)", "Pedras (e pedregulhos)", "Ervas daninhas", "Galhos", "Grama" };
        for (int i = 0; i < removeNames.Length; i++)
            Add(Tab.Farm, removeNames[i], removeLabels[i], Pad, ColFirstRelY + i * CbH, ColW, CbH);

        Add(Tab.Farm, "cb:till",    "Arar terra livre",            RightColX, ColFirstRelY,           ColW, CbH);
        Add(Tab.Farm, "cb:clay",    "Coletar argila ao arar",      RightColX, ColFirstRelY + CbH,     ColW, CbH);
        Add(Tab.Farm, "cb:grow",    "Crescer plantacao (instant.)", RightColX, ColFirstRelY + CbH * 2, ColW, CbH);
        Add(Tab.Farm, "cb:harvest", "Colher plantacao pronta",     RightColX, ColFirstRelY + CbH * 3, ColW, CbH);
        Add(Tab.Farm, "cb:water",   "Regar plantacao",             RightColX, ColFirstRelY + CbH * 4, ColW, CbH);
        Add(Tab.Farm, "cb:collect", "Coletar drops no inventario", Pad,       ColFirstRelY + CbH * 5, ColW, CbH);
        Add(Tab.Farm, "cb:dropmode", "Drops: chance do jogo",       RightColX, ColFirstRelY + CbH * 5, ColW, CbH);

        int fw = (PanelW - Pad * 2 - 16) / 3;
        int fy = PanelH - 72;
        Add(Tab.Farm, "btn:scan",   "Analisar",           Pad,                fy, fw, BtnH);
        Add(Tab.Farm, "btn:cancel", "Cancelar",           Pad + (fw + 8),     fy, fw, BtnH);
        Add(Tab.Farm, "btn:clear",  "Executar operacoes", Pad + (fw + 8) * 2, fy, fw, BtnH);

        // ── AREA ─────────────────────────────────────────────────────────
        const int pb = 150;
        Add(Tab.Area, "btn:r5",  "Raio 5",  Pad,                AreaPresetRowRelY, pb, BtnH);
        Add(Tab.Area, "btn:r8",  "Raio 8",  Pad + (pb + 8),     AreaPresetRowRelY, pb, BtnH);
        Add(Tab.Area, "btn:r15", "Raio 15", Pad + (pb + 8) * 2, AreaPresetRowRelY, pb, BtnH);

        Add(Tab.Area, "btn:step-", "-", Pad + 140, StepRowRelY,   56, 40);
        Add(Tab.Area, "btn:step+", "+", Pad + 372, StepRowRelY,   56, 40);
        Add(Tab.Area, "btn:w-",    "-", Pad + 140, WidthRowRelY,  56, 40);
        Add(Tab.Area, "btn:w+",    "+", Pad + 372, WidthRowRelY,  56, 40);
        Add(Tab.Area, "btn:h-",    "-", Pad + 140, HeightRowRelY, 56, 40);
        Add(Tab.Area, "btn:h+",    "+", Pad + 372, HeightRowRelY, 56, 40);

        Add(Tab.Area, "btn:mleft",  "<", Pad + 140, MoveRowRelY, 56, 40);
        Add(Tab.Area, "btn:mright", ">", Pad + 204, MoveRowRelY, 56, 40);
        Add(Tab.Area, "btn:mup",    "^", Pad + 268, MoveRowRelY, 56, 40);
        Add(Tab.Area, "btn:mdown",  "v", Pad + 332, MoveRowRelY, 56, 40);

        Add(Tab.Area, "btn:acenter", "Centralizar em mim", Pad,       AreaActRelY, 240, BtnH);
        Add(Tab.Area, "btn:cancel",  "Limpar area",        Pad + 248, AreaActRelY, 240, BtnH);

        // ── REPOR ────────────────────────────────────────────────────────
        Add(Tab.Restore, "btn:r5",  "Raio 5",  Pad,                RadiusRelY, pb, BtnH);
        Add(Tab.Restore, "btn:r8",  "Raio 8",  Pad + (pb + 8),     RadiusRelY, pb, BtnH);
        Add(Tab.Restore, "btn:r15", "Raio 15", Pad + (pb + 8) * 2, RadiusRelY, pb, BtnH);

        string[] restoreNames  = { "cb:rstone", "cb:rgrass", "cb:rtree", "cb:rweed", "cb:rtwig" };
        string[] restoreLabels = { "Pedras", "Grama", "Arvores", "Ervas daninhas", "Galhos" };
        for (int i = 0; i < restoreNames.Length; i++)
            Add(Tab.Restore, restoreNames[i], restoreLabels[i], Pad, ColFirstRelY + i * CbH, ColW, CbH);

        Add(Tab.Restore, "btn:dens-", "-", RightColX,       ColFirstRelY + 2, 56, 40);
        Add(Tab.Restore, "btn:dens+", "+", RightColX + 232, ColFirstRelY + 2, 56, 40);

        int rw = (PanelW - Pad * 2 - 8) / 2;
        Add(Tab.Restore, "btn:rcount",   "Contar tiles livres", Pad,           PanelH - 72, rw, BtnH);
        Add(Tab.Restore, "btn:rrestore", "Repor agora",         Pad + rw + 8,  PanelH - 72, rw, BtnH);

        // ── TEMPO ────────────────────────────────────────────────────────
        Add(Tab.Time, "cb:freeze", "Parar o tempo", Pad, FreezeRelY, ColW, CbH);

        string[] shiftNames  = { "btn:shift:-60", "btn:shift:-10", "btn:shift:10", "btn:shift:60" };
        string[] shiftLabels = { "-1h", "-10min", "+10min", "+1h" };
        for (int i = 0; i < 4; i++)
            Add(Tab.Time, shiftNames[i], shiftLabels[i], Pad + i * 128, ShiftRowRelY, 120, BtnH);

        string[] presetNames  = { "btn:set:600", "btn:set:1200", "btn:set:1800", "btn:set:2200" };
        string[] presetLabels = { "06:00", "12:00", "18:00", "22:00" };
        for (int i = 0; i < 4; i++)
            Add(Tab.Time, presetNames[i], presetLabels[i], Pad + i * 128, PresetRowRelY, 120, BtnH);

        string[] dateKeys   = { "day", "season", "year" };
        string[] minusLabel = { "-", "<", "-" };
        string[] plusLabel  = { "+", ">", "+" };
        for (int i = 0; i < 3; i++)
        {
            Add(Tab.Time, "btn:" + dateKeys[i] + "-", minusLabel[i], Pad + 140, DateRowRelY[i], 56, 40);
            Add(Tab.Time, "btn:" + dateKeys[i] + "+", plusLabel[i],  Pad + 372, DateRowRelY[i], 56, 40);
        }
        Add(Tab.Time, "btn:dapply", "Aplicar data",   Pad + 470, DateRowRelY[0],      242, BtnH);
        Add(Tab.Time, "btn:dreset", "Usar data atual", Pad + 470, DateRowRelY[0] + 54, 242, BtnH);

        // ── JOGADOR ──────────────────────────────────────────────────────
        Add(Tab.Player, "cb:energy",     "Energia Infinita",          Pad, PlayerEnergyRelY, ColW, CbH);
        Add(Tab.Player, "cb:invincible", "Invencibilidade",           Pad, PlayerInvRelY,    ColW, CbH);
        Add(Tab.Player, "cb:speed",      "Velocidade aumentada",      Pad, SpeedCbRelY,      ColW, CbH);
        Add(Tab.Player, "btn:speed-", "-", Pad + 140, SpeedRowRelY, 56, 40);
        Add(Tab.Player, "btn:speed+", "+", Pad + 372, SpeedRowRelY, 56, 40);

        Add(Tab.Player, "btn:mstep-", "-", Pad + 140, MoneyStepRelY, 56, 40);
        Add(Tab.Player, "btn:mstep+", "+", Pad + 372, MoneyStepRelY, 56, 40);
        Add(Tab.Player, "btn:money-", "-", Pad + 140, MoneyRowRelY,  56, 40);
        Add(Tab.Player, "btn:money+", "+", Pad + 372, MoneyRowRelY,  56, 40);
        Add(Tab.Player, "btn:total-", "-", Pad + 140, TotalRowRelY,  56, 40);
        Add(Tab.Player, "btn:total+", "+", Pad + 372, TotalRowRelY,  56, 40);

        // ── TELEPORTE ────────────────────────────────────────────────────
        int tw = (PanelW - Pad * 2 - 16) / 3;
        for (int i = 0; i < TeleportControl.Destinations.Length; i++)
        {
            var dest = TeleportControl.Destinations[i];
            Add(Tab.Teleport, "btn:tp:" + dest.Location, dest.Label,
                Pad + (i % 3) * (tw + 8), TpFirstRelY + (i / 3) * TpRowH, tw, BtnH);
        }
        int tpRows = (TeleportControl.Destinations.Length + 2) / 3;
        Add(Tab.Teleport, "btn:tpback", "Voltar ao local anterior", Pad, TpFirstRelY + tpRows * TpRowH + 8, tw * 2 + 8, BtnH);

        // ── PESCA ────────────────────────────────────────────────────────
        Add(Tab.Fish, "cb:fishinstant", "Captura instantanea (minigame facil)", Pad, FishCbRelY, 500, CbH);
        Add(Tab.Fish, "btn:fish-", "<", Pad,       FishRowRelY, 56, 40);
        Add(Tab.Fish, "btn:fish+", ">", Pad + 432, FishRowRelY, 56, 40);
        Add(Tab.Fish, "btn:fishcat", "Bagre", Pad + 500, FishRowRelY, 212, BtnH);
        Add(Tab.Fish, "btn:fishoff", "Voltar ao normal", Pad, FishOffRelY, 240, BtnH);
    }

    // -----------------------------------------------------------------------
    // API pública — chamada pelo ModEntry (aba Fazenda)
    // -----------------------------------------------------------------------

    public void UpdateArea(string label)
    {
        _areaLabel = label;
        _scan      = null;
        _canClear  = false;
        _status    = "Clique em 'Analisar' para contar os elementos.";
    }

    public void UpdateScan(ScanResult r)
    {
        _scan = r;
        RefreshClearState();
    }

    public void UpdateAfterClear(ClearResult r)
    {
        _scan      = null;
        _canClear  = false;
        // A area continua marcada (da para repor ou analisar de novo no mesmo lugar).

        var parts = new List<string>();
        if (r.TreesRemoved   > 0) parts.Add($"{r.TreesRemoved} arvores");
        if (r.GrassRemoved   > 0) parts.Add($"{r.GrassRemoved} grama");
        if (r.ObjectsRemoved > 0) parts.Add($"{r.ObjectsRemoved} objetos");
        if (r.TilesTilled    > 0) parts.Add($"{r.TilesTilled} arados");
        if (r.ClayGiven      > 0) parts.Add($"{r.ClayGiven} argila");
        if (r.CropsGrown     > 0) parts.Add($"{r.CropsGrown} crescidos");
        if (r.CropsHarvested > 0) parts.Add($"{r.CropsHarvested} colhidos");
        if (r.CropsWatered   > 0) parts.Add($"{r.CropsWatered} regados");

        _status = parts.Count > 0
            ? "Concluido: " + string.Join(", ", parts) + "."
            : "Nada foi alterado.";
    }

    public void ResetState()
    {
        _scan      = null;
        _canClear  = false;
        _areaLabel = "Nenhuma area selecionada.";
        _status    = "Operacao cancelada.";
    }

    // -----------------------------------------------------------------------
    // Input
    // -----------------------------------------------------------------------

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        // O painel e desenhado com escala: converte o clique para as coordenadas do layout
        x = (int)(x / _scale);
        y = (int)(y / _scale);

        foreach (var g in _global)
        {
            if (g.containsPoint(x, y))
            {
                HandleClick(g.name);
                return;
            }
        }

        for (int i = 0; i < _tabs.Length; i++)
        {
            if (_tabs[i].containsPoint(x, y))
            {
                Game1.playSound("smallSelect");
                _tab = (Tab)i;
                if (_tab == Tab.Time) ReloadSelectedDate();
                return;
            }
        }

        foreach (var c in _widgets[_tab])
        {
            if (c.containsPoint(x, y))
            {
                HandleClick(c.name);
                return;
            }
        }

        base.receiveLeftClick(x, y, playSound);
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape) exitThisMenu();
        base.receiveKeyPress(key);
    }

    private void HandleClick(string name)
    {
        if (name.StartsWith("cb:"))
        {
            Game1.playSound("smallSelect");
            ToggleOption(name);
            return;
        }

        if (name.StartsWith("btn:tp:"))
        {
            Game1.playSound("wand");
            if (TeleportControl.Go(name.Substring("btn:tp:".Length), out string tpMsg)) exitThisMenu();
            else                                                                       _tpStatus = tpMsg;
            return;
        }

        if (name.StartsWith("btn:shift:"))
        {
            Game1.playSound("smallSelect");
            _timeStatus = _onShiftTime(int.Parse(name.Substring("btn:shift:".Length)));
            return;
        }

        if (name.StartsWith("btn:set:"))
        {
            Game1.playSound("smallSelect");
            _timeStatus = _onSetTime(int.Parse(name.Substring("btn:set:".Length)));
            return;
        }

        switch (name)
        {
            // Fazenda
            case "btn:r5":     Game1.playSound("smallSelect"); _onNearby(5);  return;
            case "btn:r8":     Game1.playSound("smallSelect"); _onNearby(8);  return;
            case "btn:r15":    Game1.playSound("smallSelect"); _onNearby(15); return;
            case "btn:scan":   Game1.playSound("coin");        _onScan();     return;
            case "btn:cancel": Game1.playSound("bigDeSelect"); _onCancel();   return;
            case "btn:clear":
                if (_canClear) { Game1.playSound("explosion"); _onClear(); }
                return;

            // Area
            case "btn:step-": Game1.playSound("smallSelect"); _stepIdx = Math.Clamp(_stepIdx - 1, 0, Steps.Length - 1); return;
            case "btn:step+": Game1.playSound("smallSelect"); _stepIdx = Math.Clamp(_stepIdx + 1, 0, Steps.Length - 1); return;
            case "btn:w-":     AreaDelta(0, 0, -Step, 0);  return;
            case "btn:w+":     AreaDelta(0, 0,  Step, 0);  return;
            case "btn:h-":     AreaDelta(0, 0, 0, -Step);  return;
            case "btn:h+":     AreaDelta(0, 0, 0,  Step);  return;
            case "btn:mleft":  AreaDelta(-Step, 0, 0, 0);  return;
            case "btn:mright": AreaDelta( Step, 0, 0, 0);  return;
            case "btn:mup":    AreaDelta(0, -Step, 0, 0);  return;
            case "btn:mdown":  AreaDelta(0,  Step, 0, 0);  return;
            case "btn:acenter":
                Game1.playSound("coin");
                UpdateArea(_onAreaCenter());
                return;

            // Repor
            case "btn:dens-":
                Game1.playSound("smallSelect");
                _options.RestoreDensityPercent = Math.Clamp(_options.RestoreDensityPercent - 5, 5, 100);
                _restoreStatus = $"Densidade: {_options.RestoreDensityPercent}%.";
                return;
            case "btn:dens+":
                Game1.playSound("smallSelect");
                _options.RestoreDensityPercent = Math.Clamp(_options.RestoreDensityPercent + 5, 5, 100);
                _restoreStatus = $"Densidade: {_options.RestoreDensityPercent}%.";
                return;
            case "btn:rcount":
                Game1.playSound("smallSelect");
                _restoreStatus = _onCountFree();
                return;
            case "btn:rrestore":
                Game1.playSound("axchop");
                _restoreStatus = _onRestore();
                return;

            // Tamanho da interface
            case "btn:ui-":
            case "btn:ui+":
            {
                Game1.playSound("smallSelect");
                int cur  = (int)Math.Round(_scale * 10) * 10;
                ApplyScale(cur + (name == "btn:ui+" ? 10 : -10));
                return;
            }

            // Dinheiro
            case "btn:mstep-": Game1.playSound("smallSelect"); _moneyStepIdx = Math.Clamp(_moneyStepIdx - 1, 0, MoneyControl.Steps.Length - 1); return;
            case "btn:mstep+": Game1.playSound("smallSelect"); _moneyStepIdx = Math.Clamp(_moneyStepIdx + 1, 0, MoneyControl.Steps.Length - 1); return;
            case "btn:money-": Game1.playSound("smallSelect"); _playerStatus = MoneyControl.AddMoney(-MoneyControl.Steps[_moneyStepIdx]); return;
            case "btn:money+": Game1.playSound("purchaseClick"); _playerStatus = MoneyControl.AddMoney( MoneyControl.Steps[_moneyStepIdx]); return;
            case "btn:total-": Game1.playSound("smallSelect"); _playerStatus = MoneyControl.AddTotalEarned(-MoneyControl.Steps[_moneyStepIdx]); return;
            case "btn:total+": Game1.playSound("smallSelect"); _playerStatus = MoneyControl.AddTotalEarned( MoneyControl.Steps[_moneyStepIdx]); return;

            // Teleporte
            case "btn:tpback":
                if (TeleportControl.GoBack(out string backMsg)) exitThisMenu();
                else                                            _tpStatus = backMsg;
                return;

            // Jogador
            case "btn:speed-":
                Game1.playSound("smallSelect");
                _options.SpeedBonus = Math.Clamp(_options.SpeedBonus - 1, 1, 10);
                _playerStatus = $"Bonus de velocidade: {_options.SpeedBonus}.";
                return;
            case "btn:speed+":
                Game1.playSound("smallSelect");
                _options.SpeedBonus = Math.Clamp(_options.SpeedBonus + 1, 1, 10);
                _playerStatus = $"Bonus de velocidade: {_options.SpeedBonus}.";
                return;

            // Pesca
            case "btn:fish-":
                Game1.playSound("smallSelect");
                _options.ForcedFishId = FishData.Cycle(_options.ForcedFishId, -1);
                _fishStatus = FishStatusText();
                return;
            case "btn:fish+":
                Game1.playSound("smallSelect");
                _options.ForcedFishId = FishData.Cycle(_options.ForcedFishId, +1);
                _fishStatus = FishStatusText();
                return;
            case "btn:fishcat":
                Game1.playSound("coin");
                _options.ForcedFishId = FishData.Catfish;
                _fishStatus = FishStatusText();
                return;
            case "btn:fishoff":
                Game1.playSound("bigDeSelect");
                _options.ForcedFishId = "";
                _fishStatus = FishStatusText();
                return;

            // Data
            case "btn:day-":    Game1.playSound("smallSelect"); _selDay    = Math.Clamp(_selDay - 1, 1, TimeEngine.DaysPerSeason); return;
            case "btn:day+":    Game1.playSound("smallSelect"); _selDay    = Math.Clamp(_selDay + 1, 1, TimeEngine.DaysPerSeason); return;
            case "btn:season-": Game1.playSound("smallSelect"); _selSeason = (_selSeason + 3) % 4; return;
            case "btn:season+": Game1.playSound("smallSelect"); _selSeason = (_selSeason + 1) % 4; return;
            case "btn:year-":   Game1.playSound("smallSelect"); _selYear   = Math.Clamp(_selYear - 1, 1, TimeEngine.MaxYear); return;
            case "btn:year+":   Game1.playSound("smallSelect"); _selYear   = Math.Clamp(_selYear + 1, 1, TimeEngine.MaxYear); return;
            case "btn:dreset":
                Game1.playSound("smallSelect");
                ReloadSelectedDate();
                _timeStatus = "Seletores ajustados para a data atual.";
                return;
            case "btn:dapply":
                Game1.playSound("coin");
                _timeStatus = _onApplyDate(_selDay, _selSeason, _selYear);
                return;
        }
    }

    private int Step => Steps[_stepIdx];

    private void AreaDelta(int dx, int dy, int dw, int dh)
    {
        Game1.playSound("smallSelect");
        UpdateArea(_onAreaChange(dx, dy, dw, dh));
    }

    private void ToggleOption(string name)
    {
        switch (name)
        {
            case "cb:trees":   _options.RemoveTrees    = !_options.RemoveTrees;    break;
            case "cb:stones":  _options.RemoveStones   = !_options.RemoveStones;   break;
            case "cb:weeds":   _options.RemoveWeeds    = !_options.RemoveWeeds;    break;
            case "cb:twigs":   _options.RemoveTwigs    = !_options.RemoveTwigs;    break;
            case "cb:grass":   _options.RemoveGrass    = !_options.RemoveGrass;    break;
            case "cb:till":    _options.TillGround     = !_options.TillGround;     break;
            case "cb:harvest": _options.HarvestCrops   = !_options.HarvestCrops;   break;
            case "cb:water":   _options.WaterCrops     = !_options.WaterCrops;     break;
            case "cb:collect": _options.CollectDrops   = !_options.CollectDrops;   break;
            case "cb:dropmode": _options.DropMode = (_options.DropMode + 1) % 3;   break;

            case "cb:energy":
                _options.InfiniteEnergy = !_options.InfiniteEnergy;
                _playerStatus = _options.InfiniteEnergy
                    ? "Energia infinita ativada."
                    : "Energia infinita desativada.";
                break;

            case "cb:clay":    _options.ClayOnTill     = !_options.ClayOnTill;     break;
            case "cb:grow":    _options.GrowCrops      = !_options.GrowCrops;      break;
            case "cb:rstone":  _options.RestoreStones  = !_options.RestoreStones;  break;
            case "cb:rgrass":  _options.RestoreGrass   = !_options.RestoreGrass;   break;
            case "cb:rtree":   _options.RestoreTrees   = !_options.RestoreTrees;   break;
            case "cb:rweed":   _options.RestoreWeeds   = !_options.RestoreWeeds;   break;
            case "cb:rtwig":   _options.RestoreTwigs   = !_options.RestoreTwigs;   break;

            case "cb:invincible":
                _options.Invincible = !_options.Invincible;
                _playerStatus = _options.Invincible ? "Invencibilidade ativada." : "Invencibilidade desativada.";
                break;

            case "cb:speed":
                _options.SpeedBoost = !_options.SpeedBoost;
                _playerStatus = _options.SpeedBoost
                    ? $"Velocidade aumentada (bonus {_options.SpeedBonus})."
                    : "Velocidade normal.";
                break;

            case "cb:fishinstant":
                _options.FishInstantCatch = !_options.FishInstantCatch;
                _fishStatus = _options.FishInstantCatch
                    ? "Captura instantanea ativada."
                    : "Captura instantanea desativada.";
                break;

            case "cb:freeze":
                _time.FreezeTime = !_time.FreezeTime;
                _timeStatus = _time.FreezeTime
                    ? "Tempo parado. O relogio so muda se voce ajustar."
                    : "Tempo voltou a correr.";
                break;
        }
        RefreshClearState();
    }

    private void RefreshClearState()
    {
        if (_scan is ScanResult r)
        {
            int count = r.CountSelected(_options);
            _canClear = count > 0;
            _status = count > 0
                ? $"Pronto: {count} operacao(oes) a executar."
                : "Nenhuma categoria selecionada ou sem elementos.";
        }
    }

    // -----------------------------------------------------------------------
    // Estado dos widgets
    // -----------------------------------------------------------------------

    private string DropModeLabel() => _options.DropMode switch
    {
        1 => $"Drops: chance x{_options.DropBoostMultiplier}",
        2 => "Drops: sempre dropa",
        _ => "Drops: chance do jogo"
    };

    private bool GetOption(string name) => name switch
    {
        "cb:trees"   => _options.RemoveTrees,
        "cb:stones"  => _options.RemoveStones,
        "cb:weeds"   => _options.RemoveWeeds,
        "cb:twigs"   => _options.RemoveTwigs,
        "cb:grass"   => _options.RemoveGrass,
        "cb:till"    => _options.TillGround,
        "cb:harvest" => _options.HarvestCrops,
        "cb:water"   => _options.WaterCrops,
        "cb:collect" => _options.CollectDrops,
        "cb:dropmode" => _options.DropMode != 0,
        "cb:energy"  => _options.InfiniteEnergy,
        "cb:clay"    => _options.ClayOnTill,
        "cb:grow"    => _options.GrowCrops,
        "cb:rstone"  => _options.RestoreStones,
        "cb:rgrass"  => _options.RestoreGrass,
        "cb:rtree"   => _options.RestoreTrees,
        "cb:rweed"   => _options.RestoreWeeds,
        "cb:rtwig"   => _options.RestoreTwigs,
        "cb:invincible" => _options.Invincible,
        "cb:speed"   => _options.SpeedBoost,
        "cb:fishinstant" => _options.FishInstantCatch,
        "cb:freeze"  => _time.FreezeTime,
        _            => false
    };

    /// <summary>Contagem do último scan para o checkbox; -1 = sem contagem.</summary>
    private int GetCount(string name) => _scan is null ? -1 : name switch
    {
        "cb:trees"   => _scan.NormalTrees,
        "cb:stones"  => _scan.Stones,
        "cb:weeds"   => _scan.Weeds,
        "cb:twigs"   => _scan.Twigs,
        "cb:grass"   => _scan.Grass,
        "cb:till"    => _scan.Tillable,
        "cb:grow"    => _scan.Growable,
        "cb:harvest" => _scan.ReadyCrops,
        "cb:water"   => _scan.DryCrops,
        _            => -1
    };

    private static Color? GetCheckColor(string name) => name switch
    {
        "cb:till" or "cb:clay" or "cb:grow" or "cb:harvest" or "cb:water" => new Color(30, 100, 170),   // azul
        "cb:collect" or "cb:energy" or "cb:invincible" or "cb:speed" or "cb:fishinstant" or "cb:freeze" => new Color(20, 110, 20), // verde
        _ => null
    };

    // -----------------------------------------------------------------------
    // Desenho
    // -----------------------------------------------------------------------

    public override void draw(SpriteBatch b)
    {
        // Fundo escurecido na tela inteira (sem escala)
        b.Draw(Game1.fadeToBlackRect,
            Game1.graphics.GraphicsDevice.Viewport.Bounds,
            Color.Black * 0.35f);

        // Painel e widgets: desenhados com a escala escolhida
        b.End();
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, Matrix.CreateScale(_scale));

        DrawPanel(b);

        // Volta ao estado normal e desenha o cursor
        b.End();
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, null);
        drawMouse(b);
    }

    private void DrawPanel(SpriteBatch b)
    {
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
            xPositionOnScreen, yPositionOnScreen,
            width, height, Color.White, 1f, drawShadow: true);

        int py = yPositionOnScreen;

        DrawCentered(b, "FarmClear 1.2.0", py + TitleRelY, Game1.dialogueFont, new Color(101, 55, 0));

        // Botoes de tamanho e porcentagem atual
        foreach (var g in _global) DrawBtn(b, g);
        DrawSmall(b, Math.Round(_scale * 100) + "%", py + TitleRelY + 12, Color.DimGray, Pad + 118);

        // Abas
        for (int i = 0; i < _tabs.Length; i++)
            DrawBtn(b, _tabs[i], highlight: i == (int)_tab, textScale: 0.85f);
        DrawLine(b, py + TabSepRelY);

        switch (_tab)
        {
            case Tab.Farm:     DrawFarmTab(b, py);     break;
            case Tab.Area:     DrawAreaTab(b, py);     break;
            case Tab.Restore:  DrawRestoreTab(b, py);  break;
            case Tab.Time:     DrawTimeTab(b, py);     break;
            case Tab.Player:   DrawPlayerTab(b, py);   break;
            case Tab.Fish:     DrawFishTab(b, py);     break;
            case Tab.Teleport: DrawTeleportTab(b, py); break;
        }

        // Widgets da aba ativa (botões e checkboxes)
        foreach (var c in _widgets[_tab])
        {
            if (c.name.StartsWith("cb:"))
                DrawCheckboxRow(b, c.bounds, c.name == "cb:dropmode" ? DropModeLabel() : c.label, GetOption(c.name), GetCount(c.name), GetCheckColor(c.name));
            else if (c.name == "btn:clear")
            {
                if (_canClear) DrawBtn(b, c, highlight: true);
                else           DrawBtnDisabled(b, c);
            }
            else
                DrawBtn(b, c);
        }

        base.draw(b);   // botao de fechar
    }

    private void DrawFarmTab(SpriteBatch b, int py)
    {
        DrawSectionHead(b, "AREA", py + HeadRelY);
        DrawSmall(b, _areaLabel, py + AreaLblRelY, Color.DimGray);
        DrawLine(b, py + FarmSep1RelY);

        DrawSectionHead(b, "O QUE REMOVER", py + ColHeadRelY, Pad);
        DrawSectionHead(b, "TERRA E PLANTACAO", py + ColHeadRelY, RightColX);

        DrawLine(b, py + FarmSep2RelY);
        DrawSectionHead(b, "PROTEGIDOS (nao serao alterados)", py + ProtHeadRelY);

        if (_scan is ScanResult r)
        {
            DrawProtectedRow(b, "Arvores frutiferas:",       r.FruitTrees,            py + ProtRow0RelY);
            DrawProtectedRow(b, "Terreno cultivado / piso:", r.OtherTerrainProtected, py + ProtRow0RelY + 26);
            DrawProtectedRow(b, "Objetos colocados:",        r.OtherObjectsProtected, py + ProtRow0RelY + 52);
        }
        else
        {
            DrawSmall(b, "Execute 'Analisar' para ver os protegidos.", py + ProtRow0RelY, Color.Gray);
        }

        DrawLine(b, py + FooterSepRelY);
        DrawSmall(b, _status, py + StatusRelY, Color.DimGray);
    }

    private void DrawTimeTab(SpriteBatch b, int py)
    {
        DrawSectionHead(b, "ESTADO ATUAL", py + HeadRelY);
        DrawSmall(b, TimeEngine.CurrentDateLabel(), py + DateLineRelY, new Color(101, 55, 0));
        DrawSmall(b, "Hora: " + TimeControl.FormatTime(Game1.timeOfDay)
                     + (_time.FreezeTime ? "  (tempo parado)" : ""),
                  py + TimeLineRelY, new Color(101, 55, 0));

        DrawLine(b, py + TimeSep1RelY);
        DrawSectionHead(b, "HORARIO  (ajustar / atalhos)", py + HourHeadRelY);

        DrawLine(b, py + TimeSep2RelY);
        DrawSectionHead(b, "DATA  (voltar ou avancar)", py + DateHeadRelY);

        string[] rowLabels = { "Dia", "Estacao", "Ano" };
        string[] rowValues =
        {
            _selDay.ToString(),
            TimeEngine.SeasonNames[_selSeason],
            _selYear.ToString()
        };
        for (int i = 0; i < 3; i++)
        {
            int y = py + DateRowRelY[i] + 6;
            DrawSmall(b, rowLabels[i], y, Game1.textColor);

            var sz = Game1.smallFont.MeasureString(rowValues[i]);
            Utility.drawTextWithShadow(b, rowValues[i], Game1.smallFont,
                new Vector2(xPositionOnScreen + Pad + 204 + (160 - sz.X) / 2f, y),
                new Color(101, 55, 0));
        }

        DrawLine(b, py + FooterSepRelY);
        DrawSmall(b, _timeStatus, py + StatusRelY, Color.DimGray);
        DrawSmall(b, "Mudar a data altera so o calendario: plantas nao crescem", py + StatusRelY + 30, Color.Gray);
        DrawSmall(b, "nem regridem. Salve o jogo antes de usar.",                py + StatusRelY + 52, Color.Gray);
    }

    private void DrawAreaTab(SpriteBatch b, int py)
    {
        DrawSectionHead(b, "AREA ATUAL", py + HeadRelY);
        DrawSmall(b, _areaLabel, py + AreaLblRelY - 52, new Color(101, 55, 0));
        DrawSmall(b, "Contorno no mapa: verde = definida, dourado = analisada.", py + AreaHintRelY, Color.Gray);
        DrawLine(b, py + AreaSep1RelY);

        DrawSectionHead(b, "PRESETS (centrados em voce)", py + PresetHeadRelY);
        DrawLine(b, py + AreaSep2RelY);

        DrawSectionHead(b, "AJUSTE FINO  (o passo vale para tamanho e movimento)", py + FineHeadRelY);

        var area = _getArea();
        DrawValueRow(b, py, StepRowRelY,   "Passo",   Step + " tile(s)");
        DrawValueRow(b, py, WidthRowRelY,  "Largura", area.HasValue ? area.Value.Width.ToString()  : "-");
        DrawValueRow(b, py, HeightRowRelY, "Altura",  area.HasValue ? area.Value.Height.ToString() : "-");

        DrawSmall(b, "Mover", py + MoveRowRelY + 6, Game1.textColor);
        if (area.HasValue)
            DrawSmall(b, $"Canto: X {area.Value.X}  Y {area.Value.Y}", py + MoveRowRelY + 6, Color.DimGray, Pad + 410);

        DrawLine(b, py + FooterSepRelY);
        DrawSmall(b, _status, py + StatusRelY, Color.DimGray);
    }

    private void DrawRestoreTab(SpriteBatch b, int py)
    {
        DrawSectionHead(b, "AREA", py + HeadRelY);
        DrawSmall(b, _areaLabel, py + AreaLblRelY, Color.DimGray);
        DrawLine(b, py + FarmSep1RelY);

        DrawSectionHead(b, "O QUE REPOR", py + ColHeadRelY, Pad);
        DrawSectionHead(b, "DENSIDADE", py + ColHeadRelY, RightColX);

        string val = _options.RestoreDensityPercent + "%";
        var sz = Game1.smallFont.MeasureString(val);
        Utility.drawTextWithShadow(b, val, Game1.smallFont,
            new Vector2(xPositionOnScreen + RightColX + 64 + (160 - sz.X) / 2f, py + ColFirstRelY + 8),
            new Color(101, 55, 0));

        DrawSmall(b, "% dos tiles livres que",    py + ColFirstRelY + 56,  Color.DimGray, RightColX);
        DrawSmall(b, "recebem um item.",          py + ColFirstRelY + 80,  Color.DimGray, RightColX);
        DrawSmall(b, "So usa terra livre, sem",   py + ColFirstRelY + 112, Color.Gray,    RightColX);
        DrawSmall(b, "nada em cima.",             py + ColFirstRelY + 136, Color.Gray,    RightColX);

        DrawSmall(b, "Repor nao remove nem troca nada que ja esta la.", py + 430, Color.Gray);

        DrawLine(b, py + FooterSepRelY);
        DrawSmall(b, _restoreStatus, py + StatusRelY, Color.DimGray);
    }

    private void DrawValueRow(SpriteBatch b, int py, int rowRelY, string label, string value)
    {
        int y = py + rowRelY + 6;
        DrawSmall(b, label, y, Game1.textColor);

        var sz = Game1.smallFont.MeasureString(value);
        Utility.drawTextWithShadow(b, value, Game1.smallFont,
            new Vector2(xPositionOnScreen + Pad + 204 + (160 - sz.X) / 2f, y),
            new Color(101, 55, 0));
    }

    private void DrawPlayerTab(SpriteBatch b, int py)
    {
        DrawSectionHead(b, "ENERGIA E VIDA", py + HeadRelY);
        DrawSectionHead(b, "MOVIMENTO", py + MoveHeadRelY);

        // Seletor do bônus de velocidade
        int y = py + SpeedRowRelY + 6;
        DrawSmall(b, "Bonus", y, Game1.textColor);
        string val = _options.SpeedBonus + "  (1 a 10)";
        var sz = Game1.smallFont.MeasureString(val);
        Utility.drawTextWithShadow(b, val, Game1.smallFont,
            new Vector2(xPositionOnScreen + Pad + 204 + (160 - sz.X) / 2f, y),
            new Color(101, 55, 0));

        DrawSectionHead(b, "DINHEIRO", py + MoneyHeadRelY);
        DrawValueRow(b, py, MoneyStepRelY, "Passo",   MoneyControl.Format(MoneyControl.Steps[_moneyStepIdx]));
        DrawValueRow(b, py, MoneyRowRelY,  "Dinheiro", Context.IsWorldReady ? MoneyControl.Format(MoneyControl.CurrentMoney) : "-");
        DrawValueRow(b, py, TotalRowRelY,  "Total", Context.IsWorldReady ? MoneyControl.Format(MoneyControl.CurrentTotal) : "-");
        DrawSmall(b, "Nao altera o total", py + MoneyRowRelY + 6, Color.Gray, Pad + 440);
        DrawSmall(b, "Nao altera o dinheiro", py + TotalRowRelY + 6, Color.Gray, Pad + 440);

        DrawLine(b, py + FooterSepRelY);
        DrawSmall(b, _playerStatus, py + StatusRelY, Color.DimGray);
    }

    private void DrawTeleportTab(SpriteBatch b, int py)
    {
        DrawSectionHead(b, "TELEPORTAR PARA", py + HeadRelY);

        int tpRows = (TeleportControl.Destinations.Length + 2) / 3;
        int hintY  = TpFirstRelY + tpRows * TpRowH + 8 + BtnH + 14;
        DrawSmall(b, "O painel fecha e voce chega no mesmo ponto em que chegaria andando.", py + hintY,      Color.DimGray);
        DrawSmall(b, "\"Voltar\" leva ao lugar de onde voce saiu no ultimo teleporte.",   py + hintY + 24, Color.DimGray);

        DrawLine(b, py + FooterSepRelY);
        DrawSmall(b, _tpStatus, py + StatusRelY, Color.DimGray);
    }

    private void DrawFishTab(SpriteBatch b, int py)
    {
        DrawSectionHead(b, "MINIGAME", py + HeadRelY);
        DrawSectionHead(b, "PEIXE ESCOLHIDO", py + FishHeadRelY);

        // Valor do seletor, centralizado entre "<" e ">"
        string name = string.IsNullOrEmpty(_options.ForcedFishId)
            ? "Normal (sem forcar)"
            : FishData.NameFor(_options.ForcedFishId);
        var sz = Game1.smallFont.MeasureString(name);
        Utility.drawTextWithShadow(b, name, Game1.smallFont,
            new Vector2(xPositionOnScreen + Pad + 64 + (360 - sz.X) / 2f, py + FishRowRelY + 6),
            string.IsNullOrEmpty(_options.ForcedFishId) ? Color.Gray : new Color(101, 55, 0));

        DrawSmall(b, "O peixe escolhido vale quando um peixe morde o anzol.",            py + 340, Color.DimGray);
        DrawSmall(b, "Se o jogo sortear lixo ou tesouro, nao ha minigame e nada muda.",  py + 364, Color.DimGray);
        DrawSmall(b, "Captura instantanea: a barra enche sozinha ao iniciar o minigame.", py + 388, Color.DimGray);

        DrawLine(b, py + FooterSepRelY);
        DrawSmall(b, _fishStatus, py + StatusRelY, Color.DimGray);
    }

    private string FishStatusText() =>
        string.IsNullOrEmpty(_options.ForcedFishId)
            ? "Pesca normal."
            : $"Peixe escolhido: {FishData.NameFor(_options.ForcedFishId)}.";

    // -----------------------------------------------------------------------
    // Helpers de desenho
    // -----------------------------------------------------------------------

    private void DrawCentered(SpriteBatch b, string text, int y, SpriteFont font, Color color)
    {
        var sz = font.MeasureString(text);
        Utility.drawTextWithShadow(b, text, font,
            new Vector2(xPositionOnScreen + (width - sz.X) / 2f, y), color);
    }

    private void DrawSectionHead(SpriteBatch b, string text, int y, int relX = Pad) =>
        Utility.drawTextWithShadow(b, text, Game1.smallFont,
            new Vector2(xPositionOnScreen + relX, y), new Color(139, 100, 30));

    private void DrawSmall(SpriteBatch b, string text, int y, Color color, int relX = Pad) =>
        Utility.drawTextWithShadow(b, text, Game1.smallFont,
            new Vector2(xPositionOnScreen + relX, y), color);

    private void DrawCheckboxRow(
        SpriteBatch b, Rectangle row, string label,
        bool enabled, int count, Color? enabledColor = null)
    {
        Color lc = enabled ? (enabledColor ?? Game1.textColor) : Color.Gray;

        int cbY = row.Y + (CbH - CbBox) / 2;
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
            row.X, cbY, CbBox, CbBox,
            Color.White * (enabled ? 1f : 0.5f), 0.5f, drawShadow: false);

        if (enabled)
        {
            var ckSz = Game1.smallFont.MeasureString("X");
            Utility.drawTextWithShadow(b, "X", Game1.smallFont,
                new Vector2(row.X + (CbBox - ckSz.X) / 2f,
                            cbY   + (CbBox - ckSz.Y) / 2f),
                new Color(0, 140, 0));
        }

        int textY = row.Y + (CbH - (int)Game1.smallFont.LineSpacing) / 2;
        Utility.drawTextWithShadow(b, label, Game1.smallFont,
            new Vector2(row.X + CbBox + 8, textY), lc);

        if (count >= 0)
        {
            string countStr   = count.ToString();
            Color  countColor = (count > 0 && enabled) ? new Color(180, 40, 40) : Color.Gray * 0.65f;
            var    csz        = Game1.smallFont.MeasureString(countStr);
            Utility.drawTextWithShadow(b, countStr, Game1.smallFont,
                new Vector2(row.Right - csz.X, textY), countColor);
        }
    }

    private void DrawProtectedRow(SpriteBatch b, string label, int count, int y)
    {
        Utility.drawTextWithShadow(b, label, Game1.smallFont,
            new Vector2(xPositionOnScreen + Pad, y), Color.DimGray);

        string countStr = count.ToString();
        var    csz      = Game1.smallFont.MeasureString(countStr);
        Utility.drawTextWithShadow(b, countStr, Game1.smallFont,
            new Vector2(xPositionOnScreen + Pad + ColW - csz.X, y), Color.Gray);
    }

    private void DrawLine(SpriteBatch b, int y) =>
        b.Draw(Game1.staminaRect,
            new Rectangle(xPositionOnScreen + Pad, y, width - Pad * 2, 2),
            Color.Gray * 0.4f);

    private void DrawBtn(SpriteBatch b, ClickableComponent btn, bool highlight = false, float textScale = 1f)
    {
        Color tint = highlight ? new Color(180, 255, 180) : Color.White;
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
            btn.bounds.X, btn.bounds.Y, btn.bounds.Width, btn.bounds.Height,
            tint, 1f, drawShadow: true);

        var   sz = Game1.smallFont.MeasureString(btn.label) * textScale;
        Color tc = highlight ? new Color(0, 100, 0) : Game1.textColor;
        Utility.drawTextWithShadow(b, btn.label, Game1.smallFont,
            new Vector2(btn.bounds.X + (btn.bounds.Width  - sz.X) / 2f,
                        btn.bounds.Y + (btn.bounds.Height - sz.Y) / 2f), tc, textScale);
    }

    private void DrawBtnDisabled(SpriteBatch b, ClickableComponent btn)
    {
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
            btn.bounds.X, btn.bounds.Y, btn.bounds.Width, btn.bounds.Height,
            Color.Gray * 0.45f, 1f);

        var sz = Game1.smallFont.MeasureString(btn.label);
        Utility.drawTextWithShadow(b, btn.label, Game1.smallFont,
            new Vector2(btn.bounds.X + (btn.bounds.Width  - sz.X) / 2f,
                        btn.bounds.Y + (btn.bounds.Height - sz.Y) / 2f),
            Color.Gray * 0.6f);
    }
}
