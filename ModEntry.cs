using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.Menus;

namespace FarmClear;

/// <summary>
/// Ponto de entrada do mod. Coordena eventos, comandos de console e a interface visual.
/// A lógica de scan/clear fica em ClearEngine.cs.
/// A interface fica em FarmClearMenu.cs.
/// As opções de categoria ficam em ClearOptions.cs.
/// </summary>
internal sealed class ModEntry : Mod
{
    // -----------------------------------------------------------------------
    // Estado
    // -----------------------------------------------------------------------
    private ModConfig _config = null!;

    /// <summary>Opções compartilhadas com o menu (mesma instância).</summary>
    private readonly ClearOptions _clearOptions = new();

    /// <summary>Estado do controle de tempo (parar o tempo), compartilhado com o menu.</summary>
    private readonly TimeOptions _timeOptions = new();

    /// <summary>Área marcada no mapa (outline verde/dourado).</summary>
    private Rectangle? _previewArea;
    private string     _previewLocation = "";

    /// <summary>Resultado do último scan, aguardando confirmação.</summary>
    private ScanResult? _pendingScan;

    /// <summary>Textura 1×1 para o outline da área no mundo.</summary>
    private Texture2D? _pixel;

    // -----------------------------------------------------------------------
    // Entry
    // -----------------------------------------------------------------------

    public override void Entry(IModHelper helper)
    {
        _config = helper.ReadConfig<ModConfig>();
        _clearOptions.ClayChancePercent = Math.Clamp(_config.ClayChancePercent, 0, 100);
        _clearOptions.UiScalePercent    = _config.UiScalePercent <= 0 ? 0 : Math.Clamp(_config.UiScalePercent, 60, 250);
        _clearOptions.StoneBonusChancePercent = Math.Clamp(_config.StoneBonusChancePercent, 0, 100);
        _clearOptions.DropMode                = Math.Clamp(_config.DropMode, 0, 2);
        _clearOptions.DropBoostMultiplier     = Math.Clamp(_config.DropBoostMultiplier, 1, 20);

        helper.Events.Input.ButtonsChanged     += OnButtonsChanged;
        helper.Events.Display.RenderedWorld     += OnRenderedWorld;
        helper.Events.Display.RenderedHud       += OnRenderedHud;
        helper.Events.GameLoop.SaveLoaded       += OnSaveLoaded;
        helper.Events.GameLoop.ReturnedToTitle  += OnReturnedToTitle;

        // Energia Infinita: restaura stamina a cada tick enquanto a opção estiver ativa
        helper.Events.GameLoop.UpdateTicked     += OnUpdateTicked;

        helper.ConsoleCommands.Add(
            "farmclear",
            "FarmClear 1.2.0 — abra a interface com F8 (ou a tecla configurada).\n" +
            "Comandos: nearby <raio> | preview <x> <y> <l> <h> | scan | clear confirm | cancel | ui | freeze | time <HHMM> | date <dia> <estacao 1-4> <ano>",
            OnCommand);
    }

    // -----------------------------------------------------------------------
    // Energia Infinita — UpdateTicked
    // -----------------------------------------------------------------------

    private bool _invincibleApplied;
    private int  _appliedSpeedBonus;   // 0 = buff de velocidade não aplicado
    private const string SpeedBuffId = "Local.FarmClear.Speed";
    private BobberBar? _lastBar;

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady) return;

        // Parar o tempo: zera o acumulador do relógio a cada tick
        if (_timeOptions.FreezeTime)
        {
            Game1.gameTimeInterval = 0;

            // Festivais (ex.: Caçada de Ovos) têm um countdown próprio em
            // Game1.CurrentEvent.festivalTimer que é independente do relógio.
            // Sem isso, o FreezeTime não afeta o timer da brincadeira.
            FreezeFestivalTimer();
        }

        ApplyPlayerCheats();
        ApplyFishingCheats();
    }

    /// <summary>Energia infinita, invencibilidade e velocidade.</summary>
    private void ApplyPlayerCheats()
    {
        var player = Game1.player;

        // ── Energia infinita ────────────────────────────────────────────
        if (_clearOptions.InfiniteEnergy)
        {
            if (player.Stamina < player.MaxStamina)
                player.Stamina = player.MaxStamina;

            // Remove o estado de exausto (ocorre quando stamina ≤ -15)
            if (player.exhausted.Value)
                player.exhausted.Value = false;
        }

        // ── Invencibilidade ─────────────────────────────────────────────
        if (_clearOptions.Invincible)
        {
            player.temporarilyInvincible       = true;
            player.temporaryInvincibilityTimer = -1000000000;

            if (player.health < player.maxHealth)
                player.health = player.maxHealth;

            _invincibleApplied = true;
        }
        else if (_invincibleApplied)
        {
            player.temporarilyInvincible       = false;
            player.temporaryInvincibilityTimer = 0;
            _invincibleApplied = false;
        }

        // ── Velocidade ──────────────────────────────────────────────────
        // No 1.6 a velocidade vem dos buffs, então aplicamos um buff sem duração.
        // Ele é reaplicado se o bônus mudar ou se o jogo o remover (ex.: ao dormir).
        // Durante festivais, o jogo pode limpar todos os buffs ao iniciar o evento —
        // por isso forçamos a reaplicação a cada tick quando há um evento ativo.
        if (_clearOptions.SpeedBoost)
        {
            int bonus = Math.Clamp(_clearOptions.SpeedBonus, 1, 10);

            bool inFestival   = Game1.CurrentEvent != null;
            bool buffMissing  = !player.buffs.IsApplied(SpeedBuffId);
            bool bonusChanged = _appliedSpeedBonus != bonus;

            if (bonusChanged || buffMissing || inFestival)
            {
                var effects = new BuffEffects();
                effects.Speed.Value = bonus;

                player.buffs.Apply(new Buff(
                    id: SpeedBuffId,
                    displayName: "FarmClear: Velocidade",
                    duration: Buff.ENDLESS,
                    effects: effects));

                _appliedSpeedBonus = bonus;
            }
        }
        else if (_appliedSpeedBonus != 0)
        {
            player.buffs.Remove(SpeedBuffId);
            _appliedSpeedBonus = 0;
        }
    }

    /// <summary>
    /// Minigame de pesca: força o peixe escolhido (uma vez por minigame) e/ou
    /// enche a barra de captura. Usa reflexão para não depender de campos privados.
    /// </summary>
    private void ApplyFishingCheats()
    {
        if (Game1.activeClickableMenu is not BobberBar bar)
        {
            _lastBar = null;
            return;
        }

        try
        {
            if (!ReferenceEquals(bar, _lastBar))
            {
                _lastBar = bar;

                string forced = _clearOptions.ForcedFishId;
                if (!string.IsNullOrEmpty(forced))
                {
                    var field = Helper.Reflection.GetField<string>(bar, "whichFish", required: false);
                    if (field is null)
                        Monitor.LogOnce("Campo 'whichFish' nao encontrado no minigame de pesca; o peixe escolhido nao sera aplicado.", LogLevel.Warn);
                    else
                    {
                        field.SetValue(forced);
                        Monitor.Log($"Peixe forcado no minigame: {FishData.NameFor(forced)} ({forced})", LogLevel.Debug);
                    }
                }
            }

            if (_clearOptions.FishInstantCatch)
                Helper.Reflection.GetField<float>(bar, "distanceFromCatching", required: false)?.SetValue(1f);
        }
        catch (Exception ex)
        {
            Monitor.LogOnce($"Falha ao aplicar o ajuste de pesca: {ex.Message}", LogLevel.Warn);
        }
    }

    /// <summary>
    /// Congela o countdown do festival ativo (ex.: Caçada de Ovos de Primavera).
    /// O relógio normal é congelado zerando <c>gameTimeInterval</c>; o timer do
    /// festival é um campo separado em <c>Game1.CurrentEvent.festivalTimer</c>.
    ///
    /// Como funciona:
    ///   – A Caçada de Ovos inicializa <c>festivalTimer</c> com ~50 000 (ms).
    ///   – A cada atualização do jogo o valor decresce pelo tempo decorrido.
    ///   – Quando chega a 0 a brincadeira termina.
    ///   – Aqui mantemos o valor sempre em 50 000 enquanto FreezeTime estiver ativo.
    ///
    /// HIPÓTESE: o valor inicial de 50 000 é o padrão do jogo base.
    ///   Se alguma versão futura mudar esse valor, a brincadeira simplesmente
    ///   nunca terminará enquanto FreezeTime estiver ligado — comportamento correto.
    /// </summary>
    private void FreezeFestivalTimer()
    {
        var evt = Game1.CurrentEvent;
        if (evt is null) return;

        try
        {
            var field = Helper.Reflection.GetField<int>(evt, "festivalTimer", required: false);
            if (field is null) return;

            // Só age se o timer estiver rodando (> 0).
            // Valor 0 significa que o festival não usa esse timer — não interferir.
            if (field.GetValue() > 0)
                field.SetValue(50_000);   // reset ao valor inicial a cada tick
        }
        catch
        {
            // Falha silenciosa — o timer simplesmente não é congelado nesse caso.
        }
    }

    // -----------------------------------------------------------------------
    // Keybind: abre/fecha a interface
    // -----------------------------------------------------------------------

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (!Context.IsWorldReady) return;
        if (_config.ToggleKey.JustPressed())
            ToggleMenu();
    }

    private void ToggleMenu()
    {
        if (Game1.activeClickableMenu is FarmClearMenu)
        {
            Game1.exitActiveMenu();
            return;
        }

        if (Game1.activeClickableMenu is not null) return;

        OpenMenu();
    }

    private void OpenMenu()
    {
        var menu = new FarmClearMenu(
            options:  _clearOptions,
            timeOptions: _timeOptions,
            onNearby: radius =>
            {
                SetNearby(radius);
                ActiveMenu()?.UpdateArea(AreaLabel());
            },
            onScan: () =>
            {
                var result = DoScan();
                if (result is not null)
                    ActiveMenu()?.UpdateScan(result);
            },
            onClear: () =>
            {
                var result = DoClear();
                if (result is not null)
                    ActiveMenu()?.UpdateAfterClear(result);
            },
            onCancel: () =>
            {
                DoCancel();
                ActiveMenu()?.ResetState();
            },
            onShiftTime: delta => TimeControl.ShiftTime(delta),
            onSetTime:   time  => TimeControl.SetTime(time),
            onApplyDate: (day, season, year) => TimeEngine.SetDate(year, season, day, Monitor),
            getArea:      () => _previewArea,
            onAreaChange: ChangeArea,
            onAreaCenter: CenterArea,
            onCountFree:  DoCountFree,
            onRestore:    DoRestore,
            onScaleChanged: percent =>
            {
                _config.UiScalePercent = percent;
                Helper.WriteConfig(_config);
            }
        );

        // Restaura estado anterior se o menu for reaberto
        if (_previewArea.HasValue)
            menu.UpdateArea(AreaLabel());
        if (_pendingScan is not null)
            menu.UpdateScan(_pendingScan);

        Game1.activeClickableMenu = menu;
    }

    private static FarmClearMenu? ActiveMenu() =>
        Game1.activeClickableMenu as FarmClearMenu;

    // -----------------------------------------------------------------------
    // Operações de engine (chamadas pelo menu e pelos comandos de console)
    // -----------------------------------------------------------------------

    private void SetNearby(int radius)
    {
        if (!Context.IsWorldReady || Game1.currentLocation is null) return;

        int px = (int)Game1.player.Tile.X;
        int py = (int)Game1.player.Tile.Y;
        _previewArea     = new Rectangle(px - radius, py - radius, radius * 2 + 1, radius * 2 + 1);
        _previewLocation = Game1.currentLocation.Name;
        _pendingScan     = null;

        Monitor.Log($"Area definida: {AreaLabel()}", LogLevel.Info);
        Monitor.Log("Use 'farmclear scan' ou clique em 'Analisar'.", LogLevel.Info);
    }

    private void SetPreview(int x, int y, int w, int h)
    {
        if (!Context.IsWorldReady || Game1.currentLocation is null) return;

        _previewArea     = new Rectangle(x, y, w, h);
        _previewLocation = Game1.currentLocation.Name;
        _pendingScan     = null;

        Monitor.Log($"Area definida: {AreaLabel()}", LogLevel.Info);
    }

    private ScanResult? DoScan()
    {
        if (_previewArea is not Rectangle area)
        {
            Monitor.Log("Defina uma area primeiro (nearby ou preview).", LogLevel.Warn);
            return null;
        }
        if (Game1.currentLocation?.Name != _previewLocation)
        {
            Monitor.Log(
                $"Voce esta em '{Game1.currentLocation?.Name}', mas a area foi definida em '{_previewLocation}'. Redefina a area.",
                LogLevel.Warn);
            return null;
        }

        var result = ClearEngine.Scan(Game1.currentLocation!, area);
        _pendingScan = result;
        LogScan(result);
        return result;
    }

    private ClearResult? DoClear()
    {
        if (_pendingScan is null)
        {
            Monitor.Log("Execute 'farmclear scan' antes de limpar.", LogLevel.Warn);
            return null;
        }
        if (!_clearOptions.AnyEnabled)
        {
            Monitor.Log("Nenhuma categoria selecionada. Marque ao menos uma opcao na interface.", LogLevel.Warn);
            return null;
        }
        if (Game1.currentLocation?.Name != _pendingScan.LocationName)
        {
            Monitor.Log(
                $"Voce saiu do mapa '{_pendingScan.LocationName}'. Redefina a area.",
                LogLevel.Warn);
            return null;
        }

        var result = ClearEngine.Clear(
            Game1.currentLocation!, _pendingScan.Area, _clearOptions, Monitor);

        LogClear(result);

        // A area continua marcada: da para repor, ajustar ou analisar de novo no mesmo lugar.
        _pendingScan = null;

        return result;
    }

    private const int MaxAreaSize = 60;

    /// <summary>Move/redimensiona a area atual. Sem area, comeca uma de 5x5 em volta do jogador.</summary>
    private string ChangeArea(int dx, int dy, int dw, int dh)
    {
        if (!Context.IsWorldReady || Game1.currentLocation is null)
            return "Carregue um save primeiro.";

        if (_previewArea is null || Game1.currentLocation.Name != _previewLocation)
            SetNearby(2);

        var a = _previewArea!.Value;
        _previewArea = new Rectangle(
            Math.Max(0, a.X + dx),
            Math.Max(0, a.Y + dy),
            Math.Clamp(a.Width  + dw, 1, MaxAreaSize),
            Math.Clamp(a.Height + dh, 1, MaxAreaSize));
        _previewLocation = Game1.currentLocation.Name;
        _pendingScan     = null;

        return AreaLabel();
    }

    /// <summary>Centraliza a area (mantendo o tamanho) no jogador.</summary>
    private string CenterArea()
    {
        if (!Context.IsWorldReady || Game1.currentLocation is null)
            return "Carregue um save primeiro.";

        if (_previewArea is null || Game1.currentLocation.Name != _previewLocation)
        {
            SetNearby(2);
            return AreaLabel();
        }

        var a  = _previewArea.Value;
        int px = (int)Game1.player.Tile.X;
        int py = (int)Game1.player.Tile.Y;
        _previewArea = new Rectangle(Math.Max(0, px - a.Width / 2), Math.Max(0, py - a.Height / 2), a.Width, a.Height);
        _pendingScan = null;

        return AreaLabel();
    }

    private string DoCountFree()
    {
        if (_previewArea is not Rectangle area)
            return "Defina uma area primeiro (raio ou aba Area).";
        if (Game1.currentLocation?.Name != _previewLocation)
            return "Voce esta em outro mapa. Redefina a area.";

        int free = RestoreEngine.CountFree(Game1.currentLocation!, area);
        return $"Tiles livres na area: {free}.";
    }

    private string DoRestore()
    {
        if (_previewArea is not Rectangle area)
            return "Defina uma area primeiro (raio ou aba Area).";
        if (Game1.currentLocation?.Name != _previewLocation)
            return "Voce esta em outro mapa. Redefina a area.";

        var o = _clearOptions;
        if (!(o.RestoreStones || o.RestoreGrass || o.RestoreTrees || o.RestoreWeeds || o.RestoreTwigs))
            return "Marque ao menos um tipo para repor.";

        var r = RestoreEngine.Restore(Game1.currentLocation!, area, o, Monitor);

        var parts = new List<string>();
        if (r.Stones > 0) parts.Add($"{r.Stones} pedras");
        if (r.Grass  > 0) parts.Add($"{r.Grass} grama");
        if (r.Trees  > 0) parts.Add($"{r.Trees} arvores");
        if (r.Weeds  > 0) parts.Add($"{r.Weeds} ervas");
        if (r.Twigs  > 0) parts.Add($"{r.Twigs} galhos");

        string msg = r.Total > 0
            ? "Reposto: " + string.Join(", ", parts) + "."
            : r.FreeTiles == 0
                ? "Nao ha tiles livres nessa area."
                : "Nada reposto: aumente a densidade.";

        Monitor.Log(msg, LogLevel.Info);
        return msg;
    }

    private void DoCancel()
    {
        _previewArea     = null;
        _previewLocation = "";
        _pendingScan     = null;
        Monitor.Log("Operacao cancelada. Nenhum elemento foi alterado.", LogLevel.Info);
    }

    // -----------------------------------------------------------------------
    // Comandos de console
    // -----------------------------------------------------------------------

    private void OnCommand(string command, string[] args)
    {
        if (!Context.IsWorldReady)
        {
            Monitor.Log("Carregue seu save antes de usar farmclear.", LogLevel.Warn);
            return;
        }

        if (args.Length == 0) { ShowHelp(); return; }

        switch (args[0].ToLowerInvariant())
        {
            case "ui":
                ToggleMenu();
                return;

            case "cancel":
                DoCancel();
                return;

            case "nearby":
                if (args.Length != 2 || !int.TryParse(args[1], out int r) || r < 2 || r > 20)
                {
                    Monitor.Log("farmclear nearby <raio> (entre 2 e 20)", LogLevel.Warn);
                    return;
                }
                SetNearby(r);
                return;

            case "preview":
                if (args.Length == 5
                    && int.TryParse(args[1], out int x)  && int.TryParse(args[2], out int y)
                    && int.TryParse(args[3], out int w)  && int.TryParse(args[4], out int h)
                    && x >= 0 && y >= 0 && w >= 1 && h >= 1 && w <= 40 && h <= 40)
                {
                    SetPreview(x, y, w, h);
                    Monitor.Log($"Previa: {AreaLabel()}. Use 'farmclear scan'.", LogLevel.Info);
                    return;
                }
                Monitor.Log("farmclear preview <x> <y> <largura> <altura>", LogLevel.Warn);
                return;

            case "scan":
                DoScan();
                return;

            case "clear":
                if (args.Length != 2 || !args[1].Equals("confirm", StringComparison.OrdinalIgnoreCase))
                {
                    Monitor.Log("farmclear clear confirm", LogLevel.Warn);
                    return;
                }
                DoClear();
                return;

            case "freeze":
                _timeOptions.FreezeTime = !_timeOptions.FreezeTime;
                Monitor.Log(_timeOptions.FreezeTime ? "Tempo parado." : "Tempo voltou a correr.", LogLevel.Info);
                return;

            case "time":
                if (args.Length != 2 || !int.TryParse(args[1], out int hhmm))
                {
                    Monitor.Log("farmclear time <HHMM>  (ex.: 1430 = 14:30, 600 = 06:00)", LogLevel.Warn);
                    return;
                }
                Monitor.Log(TimeControl.SetTime(hhmm), LogLevel.Info);
                return;

            case "date":
                if (args.Length != 4
                    || !int.TryParse(args[1], out int dd)
                    || !int.TryParse(args[2], out int ss)
                    || !int.TryParse(args[3], out int yy))
                {
                    Monitor.Log("farmclear date <dia 1-28> <estacao 1-4> <ano>  (1=Primavera, 2=Verao, 3=Outono, 4=Inverno)", LogLevel.Warn);
                    return;
                }
                Monitor.Log(TimeEngine.SetDate(yy, ss - 1, dd, Monitor), LogLevel.Info);
                return;

            default:
                ShowHelp();
                return;
        }
    }

    private void ShowHelp()
    {
        Monitor.Log("FarmClear 1.2.0 — tecla para abrir interface: F8 (configuravel em config.json)", LogLevel.Info);
        Monitor.Log("Comandos:", LogLevel.Info);
        Monitor.Log("  farmclear ui                        — abre/fecha a interface visual", LogLevel.Info);
        Monitor.Log("  farmclear nearby <raio>             — define area em torno do jogador (raio 2-20)", LogLevel.Info);
        Monitor.Log("  farmclear preview <x> <y> <l> <h>  — define area por coordenadas", LogLevel.Info);
        Monitor.Log("  farmclear scan                      — analisa a area sem modificar nada", LogLevel.Info);
        Monitor.Log("  farmclear clear confirm             — executa as operacoes da area analisada", LogLevel.Info);
        Monitor.Log("  farmclear freeze                    — para/retoma o tempo", LogLevel.Info);
        Monitor.Log("  farmclear time <HHMM>               — define a hora (ex.: 1430)", LogLevel.Info);
        Monitor.Log("  farmclear date <dia> <estacao> <ano> — define a data (estacao 1-4)", LogLevel.Info);
        Monitor.Log("  farmclear cancel                    — cancela a operacao atual", LogLevel.Info);
    }

    private void LogScan(ScanResult r)
    {
        Monitor.Log($"ANALISE {r.Area.Width}x{r.Area.Height} em '{r.LocationName}':", LogLevel.Info);
        Monitor.Log($"  Para remover : {r.NormalTrees} arvores | {r.Grass} grama | {r.Stones} pedras | {r.Weeds} ervas | {r.Twigs} galhos", LogLevel.Info);
        Monitor.Log($"  Terra        : {r.Tillable} tile(s) livre(s) para arar", LogLevel.Info);
        Monitor.Log($"  Plantacao    : {r.Growable} para crescer | {r.ReadyCrops} pronta(s) para colheita | {r.DryCrops} tile(s) precisando de agua", LogLevel.Info);
        Monitor.Log($"  Protegidos   : {r.FruitTrees} arvores frutiferas | {r.OtherTerrainProtected} terreno | {r.OtherObjectsProtected} objetos", LogLevel.Info);
        Monitor.Log($"  Total removivel: {r.TotalRemovableAll} elemento(s).", r.TotalRemovableAll > 0 ? LogLevel.Warn : LogLevel.Info);

        if (r.CountSelected(_clearOptions) > 0)
            Monitor.Log("Para executar: farmclear clear confirm (ou botao 'Executar operacoes' na interface)", LogLevel.Warn);
    }

    private void LogClear(ClearResult r)
    {
        var parts = new List<string>();
        if (r.TreesRemoved   > 0) parts.Add($"{r.TreesRemoved} arvores");
        if (r.GrassRemoved   > 0) parts.Add($"{r.GrassRemoved} grama");
        if (r.ObjectsRemoved > 0) parts.Add($"{r.ObjectsRemoved} objetos");
        if (r.TilesTilled    > 0) parts.Add($"{r.TilesTilled} tiles arados");
        if (r.ClayGiven      > 0) parts.Add($"{r.ClayGiven} argila");
        if (r.CropsGrown     > 0) parts.Add($"{r.CropsGrown} cultivos crescidos");
        if (r.CropsHarvested > 0) parts.Add($"{r.CropsHarvested} cultivos colhidos");
        if (r.CropsWatered   > 0) parts.Add($"{r.CropsWatered} tiles regados");

        string summary = parts.Count > 0
            ? string.Join(", ", parts)
            : "nada alterado";

        Monitor.Log($"Operacao concluida: {summary}. Falhas: {r.Failures}.", LogLevel.Info);

        if (r.TotalRemoved > 0 || r.CropsHarvested > 0)
            Monitor.Log("Confira o inventario para os itens coletados.", LogLevel.Info);
    }

    // -----------------------------------------------------------------------
    // Overlay visual: outline da área no mapa
    // -----------------------------------------------------------------------

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        if (_previewArea is not Rectangle area
            || _pixel is null
            || !Context.IsWorldReady
            || Game1.currentLocation?.Name != _previewLocation)
            return;

        var tl   = Game1.GlobalToLocal(Game1.viewport, new Vector2(area.X     * 64f, area.Y      * 64f));
        var br   = Game1.GlobalToLocal(Game1.viewport, new Vector2(area.Right  * 64f, area.Bottom * 64f));
        var rect = new Rectangle(
            (int)tl.X, (int)tl.Y,
            Math.Max(1, (int)(br.X - tl.X)),
            Math.Max(1, (int)(br.Y - tl.Y)));

        e.SpriteBatch.Draw(_pixel, rect, Color.LimeGreen * 0.10f);

        Color outlineColor = _pendingScan is not null
            ? Color.Gold      * 0.90f
            : Color.LimeGreen * 0.85f;

        const int t = 3;
        e.SpriteBatch.Draw(_pixel, new Rectangle(rect.X,         rect.Y,          rect.Width,  t),           outlineColor);
        e.SpriteBatch.Draw(_pixel, new Rectangle(rect.X,         rect.Bottom - t, rect.Width,  t),           outlineColor);
        e.SpriteBatch.Draw(_pixel, new Rectangle(rect.X,         rect.Y,          t,           rect.Height), outlineColor);
        e.SpriteBatch.Draw(_pixel, new Rectangle(rect.Right - t, rect.Y,          t,           rect.Height), outlineColor);
    }

    // -----------------------------------------------------------------------
    // Indicador no HUD quando o tempo está parado
    // -----------------------------------------------------------------------

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsWorldReady || !_timeOptions.FreezeTime || Game1.activeClickableMenu is not null)
            return;

        Utility.drawTextWithShadow(e.SpriteBatch, "Tempo parado", Game1.smallFont,
            new Vector2(16, 16), Color.White);
    }

    // -----------------------------------------------------------------------
    // Ciclo de vida
    // -----------------------------------------------------------------------

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        _pixel?.Dispose();
        _pixel = new Texture2D(Game1.graphics.GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

        Monitor.Log("FarmClear 1.2.0 pronto. Pressione F8 (ou a tecla configurada) para abrir a interface.", LogLevel.Info);
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        _timeOptions.FreezeTime = false;
        _invincibleApplied      = false;
        _appliedSpeedBonus      = 0;
        _lastBar                = null;
        _previewArea     = null;
        _previewLocation = "";
        _pendingScan     = null;
        _pixel?.Dispose();
        _pixel           = null;
    }

    // -----------------------------------------------------------------------
    // Helper
    // -----------------------------------------------------------------------

    private string AreaLabel()
    {
        if (_previewArea is not Rectangle a) return "Nenhuma area selecionada.";
        return $"{a.Width}x{a.Height} | {_previewLocation} | X{a.X}-{a.Right - 1} Y{a.Y}-{a.Bottom - 1}";
    }
}
