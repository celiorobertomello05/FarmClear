using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace FarmClear;

/// <summary>
/// Painel visual integrado ao Stardew Valley (IClickableMenu nativo).
/// Permite selecionar categorias de elementos a remover antes de executar a limpeza.
/// Abrir/fechar com a tecla configurada (padrão F8).
/// </summary>
internal sealed class FarmClearMenu : IClickableMenu
{
    // -----------------------------------------------------------------------
    // Dimensões do painel
    // -----------------------------------------------------------------------
    private const int PanelW = 440;
    private const int PanelH = 620;
    private const int Pad    = 24;
    private const int BtnH   = 44;
    private const int CbH    = 30;   // altura de cada linha de checkbox
    private const int CbBox  = 20;   // tamanho do quadrado visual do checkbox

    // Y relativos ao topo do painel (yPositionOnScreen + valor abaixo)
    private const int TitleRelY     = 20;
    private const int AreaHeadRelY  = 60;
    private const int BtnRowRelY    = 80;
    private const int AreaLblRelY   = 132;
    private const int Sep1RelY      = 158;

    private const int WhatHeadRelY  = 170;
    private const int FirstCbRelY   = 194;   // 5 checkboxes × 30px = 150 → última em 194+4*30=314, fundo em 344

    private const int Sep2RelY      = 350;
    private const int ProtHeadRelY  = 362;
    private const int ProtRow0RelY  = 386;   // 3 linhas × 26px = 78 → fundo em 464

    private const int Sep3RelY      = 470;
    private const int StatusRelY    = 482;

    private const int BtnActRelY    = 518;   // [Analisar] [Cancelar]
    private const int BtnClrRelY    = 570;   // [Limpar area selecionada]
    // PanelH: 570 + 44 + 6 (padding) = 620 ✓

    // -----------------------------------------------------------------------
    // Callbacks para o ModEntry
    // -----------------------------------------------------------------------
    private readonly Action<int> _onNearby;
    private readonly Action       _onScan;
    private readonly Action       _onClear;
    private readonly Action       _onCancel;

    // -----------------------------------------------------------------------
    // Opções (mesma referência mantida pelo ModEntry — alterações aqui
    // refletem diretamente no próximo Clear sem necessitar de sincronização)
    // -----------------------------------------------------------------------
    private readonly ClearOptions _options;

    // -----------------------------------------------------------------------
    // Estado exibido
    // -----------------------------------------------------------------------
    private string      _areaLabel = "Nenhuma area selecionada.";
    private ScanResult? _scan      = null;
    private string      _status    = "Escolha um raio para definir a area.";
    private bool        _canClear  = false;

    // -----------------------------------------------------------------------
    // Botões de raio
    // -----------------------------------------------------------------------
    private readonly ClickableComponent _btnR5;
    private readonly ClickableComponent _btnR8;
    private readonly ClickableComponent _btnR15;

    // -----------------------------------------------------------------------
    // Checkboxes — 5 categorias, na mesma ordem que ClearOptions
    // -----------------------------------------------------------------------
    private static readonly string[] CbNames  = { "trees",          "stones", "weeds",          "twigs",  "grass" };
    private static readonly string[] CbLabels = { "Arvores comuns", "Pedras", "Ervas daninhas", "Galhos", "Grama" };
    private readonly ClickableComponent[] _checkboxes = new ClickableComponent[5];

    // -----------------------------------------------------------------------
    // Botões de ação
    // -----------------------------------------------------------------------
    private readonly ClickableComponent _btnScan;
    private readonly ClickableComponent _btnCancel;
    private readonly ClickableComponent _btnClear;

    // -----------------------------------------------------------------------
    // Construtor
    // -----------------------------------------------------------------------
    public FarmClearMenu(
        ClearOptions options,
        Action<int> onNearby,
        Action onScan,
        Action onClear,
        Action onCancel)
        : base(
            (Game1.uiViewport.Width  - PanelW) / 2,
            (Game1.uiViewport.Height - PanelH) / 2,
            PanelW, PanelH,
            showUpperRightCloseButton: true)
    {
        _options  = options;
        _onNearby = onNearby;
        _onScan   = onScan;
        _onClear  = onClear;
        _onCancel = onCancel;

        int lx = xPositionOnScreen + Pad;

        // Botões de raio
        int bw  = (PanelW - Pad * 2 - 10) / 3;
        int ry  = yPositionOnScreen + BtnRowRelY;
        _btnR5  = MkBtn("r5",  "Raio 5",  lx,                ry, bw, BtnH);
        _btnR8  = MkBtn("r8",  "Raio 8",  lx + bw + 5,        ry, bw, BtnH);
        _btnR15 = MkBtn("r15", "Raio 15", lx + (bw + 5) * 2,  ry, bw, BtnH);

        // Checkboxes — a área clicável cobre toda a largura da linha
        for (int i = 0; i < 5; i++)
        {
            _checkboxes[i] = new ClickableComponent(
                new Rectangle(lx, yPositionOnScreen + FirstCbRelY + i * CbH, PanelW - Pad * 2, CbH),
                CbNames[i], CbLabels[i]);
        }

        // Botões de ação
        int hw = (PanelW - Pad * 2 - 8) / 2;
        int ay = yPositionOnScreen + BtnActRelY;
        _btnScan   = MkBtn("scan",   "Analisar", lx,          ay, hw, BtnH);
        _btnCancel = MkBtn("cancel", "Cancelar", lx + hw + 8, ay, hw, BtnH);

        _btnClear = MkBtn("clear", "Limpar area selecionada",
            lx, yPositionOnScreen + BtnClrRelY, PanelW - Pad * 2, BtnH);
    }

    private static ClickableComponent MkBtn(string name, string label, int x, int y, int w, int h) =>
        new(new Rectangle(x, y, w, h), name, label);

    // -----------------------------------------------------------------------
    // API pública — chamada pelo ModEntry para atualizar o estado exibido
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
        _areaLabel = "Nenhuma area selecionada.";

        if (r.Failures == 0)
            _status = $"Concluido: {r.TreesRemoved} arvores, {r.GrassRemoved} grama, {r.ObjectsRemoved} objetos removidos.";
        else
            _status = $"Concluido com {r.Failures} falha(s): {r.TotalRemoved} removidos. Confira o log.";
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
        // Raio
        if (_btnR5.containsPoint(x, y))  { Game1.playSound("smallSelect"); _onNearby(5);  return; }
        if (_btnR8.containsPoint(x, y))  { Game1.playSound("smallSelect"); _onNearby(8);  return; }
        if (_btnR15.containsPoint(x, y)) { Game1.playSound("smallSelect"); _onNearby(15); return; }

        // Checkboxes
        for (int i = 0; i < _checkboxes.Length; i++)
        {
            if (_checkboxes[i].containsPoint(x, y))
            {
                Game1.playSound("smallSelect");
                ToggleOption(i);
                return;
            }
        }

        // Ação
        if (_btnScan.containsPoint(x, y))   { Game1.playSound("coin");       _onScan();   return; }
        if (_btnCancel.containsPoint(x, y)) { Game1.playSound("bigDeSelect"); _onCancel(); return; }

        if (_canClear && _btnClear.containsPoint(x, y))
        {
            Game1.playSound("explosion");
            _onClear();
            return;
        }

        base.receiveLeftClick(x, y, playSound);
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape) exitThisMenu();
        base.receiveKeyPress(key);
    }

    // Alterna a opção correspondente ao checkbox clicado e atualiza o estado
    private void ToggleOption(int index)
    {
        switch (index)
        {
            case 0: _options.RemoveTrees  = !_options.RemoveTrees;  break;
            case 1: _options.RemoveStones = !_options.RemoveStones; break;
            case 2: _options.RemoveWeeds  = !_options.RemoveWeeds;  break;
            case 3: _options.RemoveTwigs  = !_options.RemoveTwigs;  break;
            case 4: _options.RemoveGrass  = !_options.RemoveGrass;  break;
        }
        RefreshClearState();
    }

    // Recalcula se o botão Limpar deve ficar ativo (depois de scan ou toggle de checkbox)
    private void RefreshClearState()
    {
        if (_scan is ScanResult r)
        {
            int count = r.CountSelected(_options);
            _canClear = count > 0;
            _status = count > 0
                ? $"Pronto: {count} elemento(s) selecionados para remover."
                : "Nenhum elemento selecionado ou encontrado.";
        }
    }

    // -----------------------------------------------------------------------
    // Desenho
    // -----------------------------------------------------------------------

    public override void draw(SpriteBatch b)
    {
        // Overlay semitransparente atrás do painel
        b.Draw(Game1.fadeToBlackRect,
            Game1.graphics.GraphicsDevice.Viewport.Bounds,
            Color.Black * 0.35f);

        // Fundo do painel com textura nativa do jogo
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
            xPositionOnScreen, yPositionOnScreen,
            width, height, Color.White, 1f, drawShadow: true);

        int px = xPositionOnScreen;
        int py = yPositionOnScreen;

        // ── Título ──────────────────────────────────────────────────────────
        DrawCentered(b, "FarmClear 0.4.1",
            py + TitleRelY, Game1.dialogueFont, new Color(101, 55, 0));

        // ── Seção: Área ──────────────────────────────────────────────────────
        DrawSectionHead(b, "AREA DE LIMPEZA", py + AreaHeadRelY);

        DrawBtn(b, _btnR5);
        DrawBtn(b, _btnR8);
        DrawBtn(b, _btnR15);

        DrawSmall(b, _areaLabel, py + AreaLblRelY, Color.DimGray);
        DrawLine(b, py + Sep1RelY);

        // ── Seção: O que remover ─────────────────────────────────────────────
        DrawSectionHead(b, "O QUE REMOVER", py + WhatHeadRelY);

        for (int i = 0; i < _checkboxes.Length; i++)
        {
            bool enabled = GetOptionEnabled(i);
            int  count   = GetCbCount(i);
            DrawCheckboxRow(b, _checkboxes[i].bounds, CbLabels[i], enabled, count);
        }

        DrawLine(b, py + Sep2RelY);

        // ── Seção: Protegidos ────────────────────────────────────────────────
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

        DrawLine(b, py + Sep3RelY);

        // ── Status ───────────────────────────────────────────────────────────
        DrawSmall(b, _status, py + StatusRelY, Color.DimGray);

        // ── Botões de ação ───────────────────────────────────────────────────
        DrawBtn(b, _btnScan);
        DrawBtn(b, _btnCancel);

        if (_canClear)
            DrawBtn(b, _btnClear, highlight: true);
        else
            DrawBtnDisabled(b, _btnClear);

        // Botão X e cursor (do IClickableMenu base)
        base.draw(b);
        drawMouse(b);
    }

    // -----------------------------------------------------------------------
    // Helpers de desenho
    // -----------------------------------------------------------------------

    private void DrawCentered(SpriteBatch b, string text, int y, SpriteFont font, Color color)
    {
        var sz = font.MeasureString(text);
        Utility.drawTextWithShadow(b, text, font,
            new Vector2(xPositionOnScreen + (width - sz.X) / 2f, y), color);
    }

    private void DrawSectionHead(SpriteBatch b, string text, int y) =>
        Utility.drawTextWithShadow(b, text, Game1.smallFont,
            new Vector2(xPositionOnScreen + Pad, y), new Color(139, 100, 30));

    private void DrawSmall(SpriteBatch b, string text, int y, Color color) =>
        Utility.drawTextWithShadow(b, text, Game1.smallFont,
            new Vector2(xPositionOnScreen + Pad, y), color);

    private void DrawCheckboxRow(SpriteBatch b, Rectangle row, string label, bool enabled, int count)
    {
        // Quadrado do checkbox
        int cbY = row.Y + (CbH - CbBox) / 2;
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
            row.X, cbY, CbBox, CbBox,
            Color.White * (enabled ? 1f : 0.5f), 0.5f, drawShadow: false);

        // Marca de seleção dentro do quadrado
        if (enabled)
        {
            var ckSz = Game1.smallFont.MeasureString("X");
            Utility.drawTextWithShadow(b, "X", Game1.smallFont,
                new Vector2(row.X + (CbBox - ckSz.X) / 2f,
                            cbY   + (CbBox - ckSz.Y) / 2f),
                new Color(0, 140, 0));
        }

        // Label da categoria
        Color labelColor = enabled ? Game1.textColor : Color.Gray;
        Utility.drawTextWithShadow(b, label, Game1.smallFont,
            new Vector2(row.X + CbBox + 8, row.Y + (CbH - (int)Game1.smallFont.LineSpacing) / 2),
            labelColor);

        // Contagem à direita (— se scan ainda não feito)
        string countStr  = count >= 0 ? count.ToString() : "—";
        Color  countColor = (count > 0 && enabled) ? new Color(180, 40, 40) : Color.Gray * 0.65f;
        var    csz       = Game1.smallFont.MeasureString(countStr);
        Utility.drawTextWithShadow(b, countStr, Game1.smallFont,
            new Vector2(xPositionOnScreen + width - Pad - csz.X,
                        row.Y + (CbH - (int)Game1.smallFont.LineSpacing) / 2),
            countColor);
    }

    private void DrawProtectedRow(SpriteBatch b, string label, int count, int y)
    {
        Utility.drawTextWithShadow(b, label, Game1.smallFont,
            new Vector2(xPositionOnScreen + Pad, y), Color.DimGray);

        string countStr = count.ToString();
        var    csz      = Game1.smallFont.MeasureString(countStr);
        Utility.drawTextWithShadow(b, countStr, Game1.smallFont,
            new Vector2(xPositionOnScreen + width - Pad - csz.X, y),
            Color.Gray);
    }

    private void DrawLine(SpriteBatch b, int y) =>
        b.Draw(Game1.staminaRect,
            new Rectangle(xPositionOnScreen + Pad, y, width - Pad * 2, 2),
            Color.Gray * 0.4f);

    private void DrawBtn(SpriteBatch b, ClickableComponent btn, bool highlight = false)
    {
        Color tint = highlight ? new Color(180, 255, 180) : Color.White;
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60),
            btn.bounds.X, btn.bounds.Y, btn.bounds.Width, btn.bounds.Height,
            tint, 1f, drawShadow: true);

        var   sz        = Game1.smallFont.MeasureString(btn.label);
        Color textColor = highlight ? new Color(0, 100, 0) : Game1.textColor;
        Utility.drawTextWithShadow(b, btn.label, Game1.smallFont,
            new Vector2(btn.bounds.X + (btn.bounds.Width  - sz.X) / 2f,
                        btn.bounds.Y + (btn.bounds.Height - sz.Y) / 2f),
            textColor);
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

    // -----------------------------------------------------------------------
    // Helpers de estado
    // -----------------------------------------------------------------------

    private bool GetOptionEnabled(int i) => i switch
    {
        0 => _options.RemoveTrees,
        1 => _options.RemoveStones,
        2 => _options.RemoveWeeds,
        3 => _options.RemoveTwigs,
        4 => _options.RemoveGrass,
        _ => false
    };

    private int GetCbCount(int i) => _scan is null ? -1 : i switch
    {
        0 => _scan.NormalTrees,
        1 => _scan.Stones,
        2 => _scan.Weeds,
        3 => _scan.Twigs,
        4 => _scan.Grass,
        _ => 0
    };
}
