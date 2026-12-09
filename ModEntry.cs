using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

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

    /// <summary>Opções de categoria compartilhadas com o menu.</summary>
    private readonly ClearOptions _clearOptions = new();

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

        helper.Events.Input.ButtonsChanged    += OnButtonsChanged;
        helper.Events.Display.RenderedWorld    += OnRenderedWorld;
        helper.Events.GameLoop.SaveLoaded      += OnSaveLoaded;
        helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;

        helper.ConsoleCommands.Add(
            "farmclear",
            "FarmClear 0.4.1 — abra a interface com F8 (ou a tecla configurada).\n" +
            "Comandos: nearby <raio> | preview <x> <y> <l> <h> | scan | clear confirm | cancel | ui",
            OnCommand);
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

        Monitor.Log(
            $"Limpeza concluida: {result.TreesRemoved} arvores, {result.GrassRemoved} grama, " +
            $"{result.ObjectsRemoved} objetos removidos. Falhas: {result.Failures}.",
            LogLevel.Info);
        Monitor.Log("Confira o chao e o inventario para verificar os drops.", LogLevel.Warn);

        _pendingScan     = null;
        _previewArea     = null;
        _previewLocation = "";

        return result;
    }

    private void DoCancel()
    {
        _previewArea     = null;
        _previewLocation = "";
        _pendingScan     = null;
        Monitor.Log("Operacao cancelada. Nenhum elemento foi alterado.", LogLevel.Info);
    }

    // -----------------------------------------------------------------------
    // Comandos de console (mantidos para compatibilidade com versões anteriores)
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

            default:
                ShowHelp();
                return;
        }
    }

    private void ShowHelp()
    {
        Monitor.Log("FarmClear 0.4.1 — tecla para abrir interface: F8 (configuravel em config.json)", LogLevel.Info);
        Monitor.Log("Comandos:", LogLevel.Info);
        Monitor.Log("  farmclear ui                        — abre/fecha a interface visual", LogLevel.Info);
        Monitor.Log("  farmclear nearby <raio>             — define area em torno do jogador (raio 2-20)", LogLevel.Info);
        Monitor.Log("  farmclear preview <x> <y> <l> <h>  — define area por coordenadas", LogLevel.Info);
        Monitor.Log("  farmclear scan                      — analisa a area sem modificar nada", LogLevel.Info);
        Monitor.Log("  farmclear clear confirm             — executa a limpeza da area analisada", LogLevel.Info);
        Monitor.Log("  farmclear cancel                    — cancela a operacao atual", LogLevel.Info);
    }

    private void LogScan(ScanResult r)
    {
        Monitor.Log($"ANALISE {r.Area.Width}x{r.Area.Height} em '{r.LocationName}':", LogLevel.Info);
        Monitor.Log($"  Para remover: {r.NormalTrees} arvores | {r.Grass} grama | {r.Stones} pedras | {r.Weeds} ervas | {r.Twigs} galhos", LogLevel.Info);
        Monitor.Log($"  Protegidos:   {r.FruitTrees} arvores frutiferas | {r.OtherTerrainProtected} terreno | {r.OtherObjectsProtected} objetos", LogLevel.Info);
        Monitor.Log($"  Total removivel: {r.TotalRemovableAll} elemento(s).", r.TotalRemovableAll > 0 ? LogLevel.Warn : LogLevel.Info);

        if (r.TotalRemovableAll > 0)
            Monitor.Log("Para executar: farmclear clear confirm (ou botao 'Limpar area selecionada' na interface)", LogLevel.Warn);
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

        var tl   = Game1.GlobalToLocal(Game1.viewport, new Vector2(area.X         * 64f, area.Y          * 64f));
        var br   = Game1.GlobalToLocal(Game1.viewport, new Vector2(area.Right      * 64f, area.Bottom     * 64f));
        var rect = new Rectangle(
            (int)tl.X, (int)tl.Y,
            Math.Max(1, (int)(br.X - tl.X)),
            Math.Max(1, (int)(br.Y - tl.Y)));

        // Preenchimento suave
        e.SpriteBatch.Draw(_pixel, rect, Color.LimeGreen * 0.10f);

        // Borda: dourada após scan, verde apenas com área definida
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
    // Ciclo de vida
    // -----------------------------------------------------------------------

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        _pixel?.Dispose();
        _pixel = new Texture2D(Game1.graphics.GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });

        Monitor.Log("FarmClear 0.4.1 pronto. Pressione F8 (ou a tecla configurada) para abrir a interface.", LogLevel.Info);
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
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
        return $"{a.Width}x{a.Height} tiles | {_previewLocation} | X {a.X}-{a.Right - 1}, Y {a.Y}-{a.Bottom - 1}";
    }
}
