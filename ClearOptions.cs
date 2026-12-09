namespace FarmClear;

/// <summary>
/// Define quais categorias de elementos devem ser removidas na limpeza.
/// O usuário configura pelo painel de interface (checkboxes).
/// O objeto é mantido pelo ModEntry e compartilhado com o menu — alterações
/// no menu refletem imediatamente na próxima execução do Clear.
/// </summary>
internal sealed class ClearOptions
{
    public bool RemoveTrees  { get; set; } = true;
    public bool RemoveStones { get; set; } = true;
    public bool RemoveWeeds  { get; set; } = true;
    public bool RemoveTwigs  { get; set; } = true;
    public bool RemoveGrass  { get; set; } = true;

    /// <summary>true se ao menos uma categoria está habilitada.</summary>
    public bool AnyEnabled =>
        RemoveTrees || RemoveStones || RemoveWeeds || RemoveTwigs || RemoveGrass;
}
