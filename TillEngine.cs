using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace FarmClear;

/// <summary>
/// Arar terra: transforma tiles livres e "diggable" em HoeDirt.
/// Usado pelo ClearEngine (Scan conta, Clear ara).
/// </summary>
internal static class TillEngine
{
    /// <summary>Conta os tiles da área que podem ser arados agora.</summary>
    public static int CountTillable(GameLocation location, Rectangle area)
    {
        int count = 0;
        for (int x = area.X; x < area.Right; x++)
        for (int y = area.Y; y < area.Bottom; y++)
            if (CanTill(location, new Vector2(x, y)))
                count++;
        return count;
    }

    /// <summary>Ara todos os tiles livres da área. Retorna quantos foram arados.</summary>
    public static int TillArea(GameLocation location, Rectangle area, IMonitor monitor)
    {
        int tilled = 0;

        for (int x = area.X; x < area.Right; x++)
        for (int y = area.Y; y < area.Bottom; y++)
        {
            var tile = new Vector2(x, y);
            if (!CanTill(location, tile)) continue;

            try
            {
                // Se estiver chovendo, o solo já nasce molhado (igual ao jogo base).
                int startState = location.IsRainingHere() ? HoeDirt.watered : HoeDirt.dry;
                location.terrainFeatures.Add(tile, new HoeDirt(startState, location));
                tilled++;
            }
            catch (Exception ex)
            {
                monitor.Log($"Falha ao arar {x},{y}: {ex.Message}", LogLevel.Trace);
            }
        }

        if (tilled > 0)
            location.playSound("hoeHit");

        return tilled;
    }

    /// <summary>Tile livre, com propriedade Diggable, sem nada em cima.</summary>
    internal static bool CanTill(GameLocation location, Vector2 tile)
    {
        int x = (int)tile.X, y = (int)tile.Y;

        if (location.doesTileHaveProperty(x, y, "Diggable", "Back") is null)
            return false;

        if (location.terrainFeatures.ContainsKey(tile)) return false;
        if (location.objects.ContainsKey(tile)) return false;

        foreach (var clump in location.resourceClumps)
            if (clump.occupiesTile(x, y)) return false;

        if (location.buildings.Any(b => b.occupiesTile(tile))) return false;

        if (location.IsTileOccupiedBy(tile)) return false;

        return true;
    }
}
