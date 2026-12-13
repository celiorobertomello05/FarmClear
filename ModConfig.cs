using StardewModdingAPI.Utilities;

namespace FarmClear;

/// <summary>
/// Configuracoes salvas em config.json na pasta do mod.
/// Edite o arquivo gerado para trocar a tecla de atalho.
/// </summary>
internal sealed class ModConfig
{
    /// <summary>Tecla (ou combinacao) para abrir e fechar a interface FarmClear.</summary>
    public KeybindList ToggleKey { get; set; } = KeybindList.Parse("F8");

    /// <summary>Chance (0-100) de ganhar 1 argila por tile arado quando "Coletar argila ao arar" esta marcado.</summary>
    public int ClayChancePercent { get; set; } = 100;

    /// <summary>Tamanho do painel em % (60-250). 0 = automatico. Tambem muda pelos botoes A- / A+ do painel.</summary>
    public int UiScalePercent { get; set; } = 0;

    /// <summary>
    /// Chance (0-100) de cada pedra quebrada dar um bonus aleatorio: carvao, cobre,
    /// ferro, geodo ou geodo congelado.
    /// Vale com "Coletar drops" marcado.
    /// </summary>
    public int StoneBonusChancePercent { get; set; } = 50;

    /// <summary>
    /// Como os drops sorteados (semente de arvore, sementes mistas, bonus de pedra, argila) funcionam:
    /// 0 = chance do jogo; 1 = chance do jogo multiplicada por DropBoostMultiplier; 2 = sempre dropa.
    /// Tambem muda pelo botao "Drops" do painel (aba Fazenda).
    /// </summary>
    public int DropMode { get; set; } = 0;

    /// <summary>Multiplicador das chances no modo 1 (2 = dobro; o resultado nunca passa de 100%).</summary>
    public int DropBoostMultiplier { get; set; } = 2;
}
