using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace FarmClear;

// ---------------------------------------------------------------------------
// Dados do Scan (imutável)
// ---------------------------------------------------------------------------

internal sealed record ScanResult(
    int NormalTrees,
    int FruitTrees,
    int Grass,
    int OtherTerrainProtected,
    int Weeds,
    int Twigs,
    int Stones,
    int OtherObjectsProtected,
    string LocationName,
    Rectangle Area
)
{
    /// <summary>Tudo que pode ser removido (sem considerar options).</summary>
    public int TotalRemovableAll => NormalTrees + Grass + Weeds + Twigs + Stones;

    /// <summary>Elementos que serão removidos com base nas opções do usuário.</summary>
    public int CountSelected(ClearOptions opts) =>
        (opts.RemoveTrees  ? NormalTrees : 0) +
        (opts.RemoveGrass  ? Grass       : 0) +
        (opts.RemoveWeeds  ? Weeds       : 0) +
        (opts.RemoveTwigs  ? Twigs       : 0) +
        (opts.RemoveStones ? Stones      : 0);

    /// <summary>Tudo que não será tocado.</summary>
    public int TotalProtected => FruitTrees + OtherTerrainProtected + OtherObjectsProtected;
}

// ---------------------------------------------------------------------------
// Resultado de uma limpeza
// ---------------------------------------------------------------------------

internal sealed record ClearResult(
    int TreesRemoved,
    int GrassRemoved,
    int ObjectsRemoved,
    int Failures
)
{
    public int TotalRemoved => TreesRemoved + GrassRemoved + ObjectsRemoved;
}

// ---------------------------------------------------------------------------
// Lógica de scan e limpeza — sem estado próprio
// ---------------------------------------------------------------------------

internal static class ClearEngine
{
    // -----------------------------------------------------------------------
    // Scan: conta elementos sem modificar nada
    // -----------------------------------------------------------------------

    public static ScanResult Scan(GameLocation location, Rectangle area)
    {
        int normalTrees = 0, fruitTrees = 0, grass = 0, otherTerrain = 0;
        int weeds = 0, twigs = 0, stones = 0, otherObj = 0;

        foreach (var pair in location.terrainFeatures.Pairs)
        {
            if (!Contains(area, pair.Key)) continue;

            if (pair.Value is FruitTree)
                fruitTrees++;
            else if (pair.Value is Tree)
                normalTrees++;
            else if (pair.Value is Grass)
                grass++;
            else
                otherTerrain++; // HoeDirt, Flooring -> protegidos
        }

        foreach (var pair in location.objects.Pairs)
        {
            if (!Contains(area, pair.Key)) continue;

            var obj  = pair.Value;
            string name = obj.Name ?? "";

            if (name.Equals("Weeds", StringComparison.OrdinalIgnoreCase))
                weeds++;
            else if (obj.ParentSheetIndex is 294 or 295)
                twigs++;
            else if (name.Equals("Stone", StringComparison.OrdinalIgnoreCase))
                stones++;
            else
                otherObj++; // baús, máquinas, cercas -> protegidos
        }

        return new ScanResult(
            normalTrees, fruitTrees, grass, otherTerrain,
            weeds, twigs, stones, otherObj,
            location.Name, area);
    }

    // -----------------------------------------------------------------------
    // Clear: remove os elementos das categorias habilitadas nas options
    // -----------------------------------------------------------------------

    public static ClearResult Clear(
        GameLocation location,
        Rectangle area,
        ClearOptions opts,
        IMonitor monitor)
    {
        var axe     = Game1.player.getToolFromName("Axe")     as Axe;
        var pickaxe = Game1.player.getToolFromName("Pickaxe") as Pickaxe;

        if (axe is null || pickaxe is null)
        {
            monitor.Log(
                "Limpeza cancelada: machado e/ou picareta não encontrados no inventário do jogador.",
                LogLevel.Error);
            return new ClearResult(0, 0, 0, 0);
        }

        int treesRemoved = 0, grassRemoved = 0, objectsRemoved = 0, failures = 0;

        // ── Árvores comuns ──────────────────────────────────────────────────
        if (opts.RemoveTrees)
        {
            var trees = location.terrainFeatures.Pairs
                .Where(p => Contains(area, p.Key) && p.Value is Tree)
                .Select(p => (Tile: p.Key, Tree: (Tree)p.Value))
                .ToList();

            foreach (var (tile, tree) in trees)
            {
                bool destroyed = false;
                for (int hit = 0; hit < 30 && !destroyed; hit++)
                {
                    try
                    {
                        destroyed = InvokeToolAction(tree, axe, location, tile);
                    }
                    catch (Exception ex)
                    {
                        monitor.Log(
                            $"Falha ao processar árvore em {tile}: {Unwrap(ex).Message}",
                            LogLevel.Error);
                        failures++;
                        break;
                    }
                }

                if (destroyed)
                {
                    location.terrainFeatures.Remove(tile);
                    treesRemoved++;
                }
                else
                {
                    // Hipótese: árvore em estágio de muda ou sem resposta ao machado.
                    // Registra a falha sem forçar a remoção — preserva o comportamento esperado.
                    monitor.Log(
                        $"Árvore em {tile} não destruída após 30 tentativas (possível muda).",
                        LogLevel.Warn);
                    failures++;
                }
            }
        }

        // ── Grama ────────────────────────────────────────────────────────────
        //
        // A grama é removida diretamente da lista de terrainFeatures sem chamar
        // performToolAction. Isso equivale a varrer a grama sem coletar fibra.
        // É intencional: o objetivo do mod é limpar o terreno, não farmar recursos.
        //
        if (opts.RemoveGrass)
        {
            var grassTiles = location.terrainFeatures.Pairs
                .Where(p => Contains(area, p.Key) && p.Value is Grass)
                .Select(p => p.Key)
                .ToList();

            foreach (var tile in grassTiles)
            {
                location.terrainFeatures.Remove(tile);
                grassRemoved++;
            }
        }

        // ── Objetos elegíveis (ervas, galhos, pedras) ───────────────────────
        var candidates = location.objects.Pairs
            .Where(p => Contains(area, p.Key) && IsEligible(p.Value, opts))
            .Select(p => (Tile: p.Key, Obj: p.Value))
            .ToList();

        foreach (var (tile, obj) in candidates)
        {
            bool isStone = (obj.Name ?? "").Equals("Stone", StringComparison.OrdinalIgnoreCase);
            var tool = isStone ? (Tool)pickaxe : axe;

            try
            {
                bool destroyed = InvokeToolAction(obj, tool, location, tile);
                if (destroyed)
                {
                    location.objects.Remove(tile);
                    objectsRemoved++;
                }
                else
                {
                    failures++;
                }
            }
            catch (Exception ex)
            {
                monitor.Log(
                    $"Falha ao processar objeto em {tile}: {Unwrap(ex).Message}",
                    LogLevel.Error);
                failures++;
            }
        }

        return new ClearResult(treesRemoved, grassRemoved, objectsRemoved, failures);
    }

    // -----------------------------------------------------------------------
    // Helpers privados
    // -----------------------------------------------------------------------

    /// <summary>
    /// Chama performToolAction via reflexão para ser compatível com diferentes
    /// versões do jogo (a assinatura pode variar entre builds).
    /// </summary>
    private static bool InvokeToolAction(
        object target, Tool tool, GameLocation location, Vector2 tile)
    {
        var methods = target.GetType()
            .GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)
            .Where(m => m.Name == "performToolAction")
            .OrderByDescending(m => m.GetParameters().Length);

        foreach (var method in methods)
        {
            var parameters = method.GetParameters();
            var values     = new object?[parameters.Length];
            bool ok        = true;

            for (int i = 0; i < parameters.Length; i++)
            {
                var t = parameters[i].ParameterType;
                if (typeof(Tool).IsAssignableFrom(t) || t.IsAssignableFrom(tool.GetType()))
                    values[i] = tool;
                else if (t == typeof(GameLocation))
                    values[i] = location;
                else if (t == typeof(Vector2))
                    values[i] = tile;
                else if (t == typeof(int))
                    values[i] = 0;
                else if (parameters[i].HasDefaultValue)
                    values[i] = parameters[i].DefaultValue;
                else { ok = false; break; }
            }

            if (!ok) continue;

            object? result = method.Invoke(target, values);
            return result is bool b && b;
        }

        throw new MissingMethodException(
            $"performToolAction compatível não encontrado em {target.GetType().FullName}.");
    }

    private static bool IsEligible(StardewValley.Object obj, ClearOptions opts)
    {
        string name = obj.Name ?? "";
        if (opts.RemoveWeeds  && name.Equals("Weeds", StringComparison.OrdinalIgnoreCase)) return true;
        if (opts.RemoveTwigs  && obj.ParentSheetIndex is 294 or 295)                        return true;
        if (opts.RemoveStones && name.Equals("Stone", StringComparison.OrdinalIgnoreCase))  return true;
        return false;
    }

    private static bool Contains(Rectangle area, Vector2 tile) =>
        tile.X >= area.X && tile.X < area.Right &&
        tile.Y >= area.Y && tile.Y < area.Bottom;

    private static Exception Unwrap(Exception ex)
    {
        while (ex is System.Reflection.TargetInvocationException && ex.InnerException is not null)
            ex = ex.InnerException;
        return ex;
    }
}
