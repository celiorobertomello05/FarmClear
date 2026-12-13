using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace FarmClear;

internal sealed record RestoreResult(int Stones, int Grass, int Trees, int Weeds, int Twigs, int FreeTiles)
{
    public int Total => Stones + Grass + Trees + Weeds + Twigs;
}

/// <summary>
/// Repõe pedras, grama, árvores, ervas e galhos na área.
/// Só usa tiles livres (terra/grama sem nada em cima): nunca remove nem substitui nada.
/// </summary>
internal static class RestoreEngine
{
    private static readonly string[] StoneIds = { "343", "450" };
    private static readonly string[] TwigIds  = { "294", "295" };
    private static readonly string[] TreeIds  = { "1", "2", "3" };   // carvalho, bordo, pinheiro
    private const string WeedId = "0";

    private enum Kind { Stone, Grass, Tree, Weed, Twig }

    /// <summary>Quantos tiles da área estão livres para receber algo.</summary>
    public static int CountFree(GameLocation location, Rectangle area) =>
        TillEngine.CountTillable(location, area);

    public static RestoreResult Restore(GameLocation location, Rectangle area, ClearOptions opts, IMonitor monitor)
    {
        var kinds = new List<Kind>();
        if (opts.RestoreStones) kinds.Add(Kind.Stone);
        if (opts.RestoreGrass)  kinds.Add(Kind.Grass);
        if (opts.RestoreTrees)  kinds.Add(Kind.Tree);
        if (opts.RestoreWeeds)  kinds.Add(Kind.Weed);
        if (opts.RestoreTwigs)  kinds.Add(Kind.Twig);

        int density = Math.Clamp(opts.RestoreDensityPercent, 0, 100);
        int stones = 0, grass = 0, trees = 0, weeds = 0, twigs = 0, free = 0;

        for (int x = area.X; x < area.Right; x++)
        for (int y = area.Y; y < area.Bottom; y++)
        {
            var tile = new Vector2(x, y);
            if (!TillEngine.CanTill(location, tile)) continue;

            free++;
            if (kinds.Count == 0 || Game1.random.Next(100) >= density) continue;

            var kind = kinds[Game1.random.Next(kinds.Count)];

            try
            {
                switch (kind)
                {
                    case Kind.Stone:
                        PlaceObject(location, tile, StoneIds[Game1.random.Next(StoneIds.Length)]);
                        stones++;
                        break;

                    case Kind.Twig:
                        PlaceObject(location, tile, TwigIds[Game1.random.Next(TwigIds.Length)]);
                        twigs++;
                        break;

                    case Kind.Weed:
                        PlaceObject(location, tile, WeedId);
                        weeds++;
                        break;

                    case Kind.Grass:
                        location.terrainFeatures.Add(tile, new Grass(Grass.springGrass, 4));
                        grass++;
                        break;

                    case Kind.Tree:
                        location.terrainFeatures.Add(tile, new Tree(TreeIds[Game1.random.Next(TreeIds.Length)], 5));
                        trees++;
                        break;
                }
            }
            catch (Exception ex)
            {
                monitor.Log($"Falha ao repor {kind} em {x},{y}: {ex.Message}", LogLevel.Trace);
            }
        }

        return new RestoreResult(stones, grass, trees, weeds, twigs, free);
    }

    private static void PlaceObject(GameLocation location, Vector2 tile, string itemId)
    {
        var obj = ItemRegistry.Create<StardewValley.Object>("(O)" + itemId);
        obj.TileLocation = tile;
        location.objects.Add(tile, obj);
    }
}
