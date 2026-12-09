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
}
