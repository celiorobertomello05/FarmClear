using StardewValley;

namespace FarmClear;

/// <summary>
/// Lista de peixes que podem ser forçados na pesca.
/// Só guardamos os IDs; o nome exibido vem do próprio jogo (no idioma do jogo).
/// </summary>
internal static class FishData
{
    /// <summary>ID do bagre (Catfish).</summary>
    public const string Catfish = "143";

    /// <summary>Peixes comuns (sem lendários). O bagre vem primeiro.</summary>
    public static readonly string[] Ids =
    {
        "143",                                              // Bagre
        "128", "129", "130", "131", "132",                  // Baiacu, Anchova, Atum, Sardinha, Dourada
        "136", "137", "138", "139", "140", "141",           // Achigã, Black bass, Truta, Salmão, Walleye, Perca
        "142", "144", "145", "146", "147", "148",           // Carpa, Lúcio, Peixe-sol, Salmonete, Arenque, Enguia
        "149", "150", "151", "154", "155", "156", "158",    // Polvo, Pargo, Lula, Pepino, Super pepino, Fantasma, Peixe-pedra
        "164", "165", "267", "269",                         // Sandfish, Scorpion carp, Linguado, Carpa-meia-noite
        "698", "699", "700", "701", "702",                  // Esturjão, Truta-tigre, Bullhead, Tilápia, Chub
        "704", "705", "706", "707", "708",                  // Dourado, Albacora, Shad, Lingcod, Halibut
        "734", "795", "796", "836", "837", "838"            // Woodskip, Salmão-vazio, Slimejack, Arraia, Peixe-leão, Disco-azul
    };

    /// <summary>Nome do peixe no idioma do jogo.</summary>
    public static string NameFor(string id)
    {
        try
        {
            return ItemRegistry.GetDataOrErrorItem("(O)" + id).DisplayName;
        }
        catch
        {
            return id;
        }
    }

    /// <summary>Próximo/anterior na lista; "" (pesca normal) fica antes do primeiro.</summary>
    public static string Cycle(string current, int direction)
    {
        var all = new List<string> { "" };
        all.AddRange(Ids);

        int idx = all.IndexOf(current);
        if (idx < 0) idx = 0;

        idx = (idx + direction + all.Count) % all.Count;
        return all[idx];
    }
}
