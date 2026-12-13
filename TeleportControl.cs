using StardewModdingAPI;
using StardewValley;

namespace FarmClear;

/// <summary>
/// Teleporte para locais principais. O ponto de chegada vem das próprias passagens (warps)
/// do jogo, então é sempre um lugar válido, o mesmo onde você chegaria andando.
/// </summary>
internal static class TeleportControl
{
    /// <summary>(nome exibido, nome interno do local)</summary>
    public static readonly (string Label, string Location)[] Destinations =
    {
        ("Fazenda",            "Farm"),
        ("Casa da fazenda",    "FarmHouse"),
        ("Cidade",             "Town"),
        ("Ponto de onibus",    "BusStop"),
        ("Floresta",           "Forest"),
        ("Praia",              "Beach"),
        ("Montanha",           "Mountain"),
        ("Minas",              "Mine"),
        ("Loja do Pierre",     "SeedShop"),
        ("Ferraria",           "Blacksmith"),
        ("Saloon",             "Saloon"),
        ("Clinica",            "Hospital"),
        ("Pescaria do Willy",  "FishShop"),
        ("Rancho da Marnie",   "AnimalShop"),
    };

    private static string? _prevLocation;
    private static int     _prevX, _prevY;

    public static bool Go(string locationName, out string message)
    {
        if (!CanTeleport(out message)) return false;

        if (!TryFindArrival(locationName, out int x, out int y))
        {
            message = "Nao encontrei o ponto de chegada desse lugar.";
            return false;
        }

        Remember();
        Game1.warpFarmer(locationName, x, y, false);
        message = "Teleportando...";
        return true;
    }

    /// <summary>Volta ao local de onde você saiu no último teleporte.</summary>
    public static bool GoBack(out string message)
    {
        if (!CanTeleport(out message)) return false;

        if (_prevLocation is null)
        {
            message = "Ainda nao ha um local anterior.";
            return false;
        }

        string name = _prevLocation;
        int    x    = _prevX;
        int    y    = _prevY;

        Remember();   // permite "ir e voltar" entre dois pontos
        Game1.warpFarmer(name, x, y, false);
        message = "Voltando...";
        return true;
    }

    private static bool CanTeleport(out string message)
    {
        if (!Context.IsWorldReady) { message = "Carregue um save primeiro.";     return false; }
        if (Game1.eventUp)         { message = "Aguarde o fim do evento atual."; return false; }

        message = "";
        return true;
    }

    private static void Remember()
    {
        var loc = Game1.currentLocation;
        if (loc is null) return;

        _prevLocation = loc.NameOrUniqueName;
        _prevX        = (int)Game1.player.Tile.X;
        _prevY        = (int)Game1.player.Tile.Y;
    }

    /// <summary>Procura, nas passagens de outros locais, onde o jogo te coloca ao entrar em "destination".</summary>
    private static bool TryFindArrival(string destination, out int x, out int y)
    {
        foreach (var loc in Game1.locations)
        {
            if (loc.Name == destination) continue;

            foreach (var warp in loc.warps)
            {
                if (string.Equals(warp.TargetName, destination, StringComparison.OrdinalIgnoreCase))
                {
                    x = warp.TargetX;
                    y = warp.TargetY;
                    return true;
                }
            }
        }

        x = y = 0;
        return false;
    }
}
