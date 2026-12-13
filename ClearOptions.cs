namespace FarmClear;

/// <summary>
/// Define o que remover, o que fazer com plantações e como o mod deve se comportar.
/// A instância é compartilhada entre ModEntry e FarmClearMenu — qualquer alteração
/// no menu reflete imediatamente na próxima execução.
/// </summary>
internal sealed class ClearOptions
{
    // ── O que remover ────────────────────────────────────────────────────────
    public bool RemoveTrees  { get; set; } = true;
    public bool RemoveStones { get; set; } = true;
    public bool RemoveWeeds  { get; set; } = true;
    public bool RemoveTwigs  { get; set; } = true;
    public bool RemoveGrass  { get; set; } = true;

    // ── Terra ────────────────────────────────────────────────────────────────
    /// <summary>
    /// Ara os tiles livres da área (terra "diggable" sem nada em cima).
    /// Roda depois das remoções, então tiles limpos na mesma execução também são arados.
    /// </summary>
    public bool TillGround { get; set; } = true;

    /// <summary>
    /// Ao arar, entrega argila direto no inventário (1 por tile, vezes a chance abaixo).
    /// O mod ara sem usar a enxada, então o sorteio de argila do jogo não acontece.
    /// </summary>
    public bool ClayOnTill { get; set; } = true;

    /// <summary>Chance (0-100) por tile arado. Vem do config.json.</summary>
    public int ClayChancePercent { get; set; } = 100;

    // ── Crescimento ──────────────────────────────────────────────────────────
    /// <summary>
    /// Faz as plantações da área crescerem até o fim na hora (ficam prontas para colher).
    /// Roda antes da colheita, então "crescer" + "colher" juntos colhem na mesma execução.
    /// </summary>
    public bool GrowCrops { get; set; } = false;

    // ── Plantação ────────────────────────────────────────────────────────────
    /// <summary>
    /// Colhe automaticamente todos os cultivos prontos na área selecionada.
    /// Os itens colhidos vão direto para o inventário.
    /// </summary>
    public bool HarvestCrops { get; set; } = true;

    /// <summary>
    /// Rega automaticamente todo o solo arado seco na área selecionada.
    /// Equivale a usar o regador em cada tile.
    /// </summary>
    public bool WaterCrops   { get; set; } = false;

    // ── Comportamento ────────────────────────────────────────────────────────
    /// <summary>
    /// Quando true, os drops (madeira, pedra, fibra, sementes, bolotas...)
    /// são entregues direto no inventário sem precisar passar pelo chão.
    /// Se o inventário estiver cheio, o excesso é derrubado próximo ao jogador.
    /// </summary>
    public bool CollectDrops  { get; set; } = true;

    /// <summary>
    /// Quando true, a energia do jogador é continuamente restaurada ao máximo.
    /// O efeito persiste enquanto a opção estiver marcada, não apenas durante a limpeza.
    /// </summary>
    public bool InfiniteEnergy { get; set; } = false;

    /// <summary>Sem dano: o jogador fica invencível e a vida é mantida no máximo.</summary>
    public bool Invincible { get; set; } = false;

    /// <summary>Soma um bônus ao passo do jogador (ver SpeedBonus).</summary>
    public bool SpeedBoost { get; set; } = false;

    /// <summary>Bônus de velocidade, de 1 a 10.</summary>
    public int SpeedBonus { get; set; } = 3;

    /// <summary>0 = chance do jogo, 1 = chance x multiplicador, 2 = sempre dropa.</summary>
    public int DropMode { get; set; } = 0;

    /// <summary>Multiplicador das chances no DropMode 1 (1-20).</summary>
    public int DropBoostMultiplier { get; set; } = 2;

    // ── Bônus das pedras ─────────────────────────────────────────────────────
    /// <summary>Chance (0-100) de bônus por pedra removida (carvão, cobre, ferro ou geodo). Vem do config.json.</summary>
    public int StoneBonusChancePercent { get; set; } = 50;

    // ── Repor (aba Repor) ────────────────────────────────────────────────────
    public bool RestoreStones { get; set; } = true;
    public bool RestoreGrass  { get; set; } = true;
    public bool RestoreTrees  { get; set; } = true;
    public bool RestoreWeeds  { get; set; } = true;
    public bool RestoreTwigs  { get; set; } = true;

    /// <summary>Chance (5-100) de cada tile livre receber um item na reposição.</summary>
    public int RestoreDensityPercent { get; set; } = 15;

    // ── Interface ────────────────────────────────────────────────────────────
    /// <summary>Tamanho do painel em % (60-250). 0 = automatico (ajusta a tela).</summary>
    public int UiScalePercent { get; set; } = 0;

    // ── Pesca ────────────────────────────────────────────────────────────────
    /// <summary>A barra do minigame de pesca enche sozinha: captura instantânea.</summary>
    public bool FishInstantCatch { get; set; } = false;

    /// <summary>ID do peixe forçado quando um peixe morde. Vazio = pesca normal.</summary>
    public string ForcedFishId { get; set; } = "";

    // ── Auxiliar ─────────────────────────────────────────────────────────────
    /// <summary>
    /// true se ao menos uma operação ativa está habilitada (remoção ou colheita/rega).
    /// Usado para validar se existe algo a fazer antes de executar.
    /// </summary>
    public bool AnyEnabled =>
        TillGround || RemoveTrees || RemoveStones || RemoveWeeds || RemoveTwigs || RemoveGrass ||
        GrowCrops || HarvestCrops || WaterCrops;
}
