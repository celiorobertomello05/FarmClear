using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace FarmClear;

// ---------------------------------------------------------------------------
// Dados do Scan (imutável)
// ---------------------------------------------------------------------------

internal sealed record ScanResult(
    // Terrain features a remover
    int NormalTrees,
    int FruitTrees,
    int Grass,
    int OtherTerrainProtected,
    // Objetos a remover
    int Weeds,
    int Twigs,
    int Stones,
    int OtherObjectsProtected,
    // Plantação
    int ReadyCrops,   // Cultivos prontos para colher
    int DryCrops,     // Solo arado que precisa de água
    int Growable,     // Cultivos que ainda não terminaram de crescer
    int Tillable,     // Tiles livres que podem ser arados agora
    // Meta
    string LocationName,
    Rectangle Area
)
{
    /// <summary>Total de elementos de terreno/objeto que podem ser removidos.</summary>
    public int TotalRemovableAll => NormalTrees + Grass + Weeds + Twigs + Stones;

    /// <summary>Quantidade de elementos que serão processados nas opções habilitadas.</summary>
    public int CountSelected(ClearOptions opts) =>
        (opts.RemoveTrees   ? NormalTrees : 0) +
        (opts.RemoveGrass   ? Grass       : 0) +
        (opts.RemoveWeeds   ? Weeds       : 0) +
        (opts.RemoveTwigs   ? Twigs       : 0) +
        (opts.RemoveStones  ? Stones      : 0) +
        (opts.TillGround    ? Tillable    : 0) +
        (opts.GrowCrops     ? Growable    : 0) +
        (opts.HarvestCrops  ? ReadyCrops  : 0) +
        (opts.WaterCrops    ? DryCrops    : 0);

    /// <summary>Elementos protegidos (nunca alterados pelo mod).</summary>
    public int TotalProtected => FruitTrees + OtherTerrainProtected + OtherObjectsProtected;
}

// ---------------------------------------------------------------------------
// Resultado de uma operação de limpeza/colheita/rega
// ---------------------------------------------------------------------------

internal sealed record ClearResult(
    int TreesRemoved,
    int GrassRemoved,
    int ObjectsRemoved,
    int CropsHarvested,
    int CropsWatered,
    int TilesTilled,
    int ClayGiven,
    int CropsGrown,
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
    // IDs de itens no formato SV 1.6 com qualificador de tipo "(O)" = Object
    private const string ItemClay       = "(O)330";
    private const string ItemWood       = "(O)388";
    private const string ItemHardwood   = "(O)709";
    private const string ItemStone      = "(O)390";

    /// <summary>
    /// Bônus ao quebrar uma pedra comum da fazenda: só itens plausíveis (nada de ouro,
    /// irídio ou geodos raros). (id, quantidade mínima, quantidade máxima, peso do sorteio)
    /// </summary>
    private static readonly (string Id, int Min, int Max, int Weight)[] StoneBonusLoot =
    {
        ("(O)382", 1, 2, 3),   // Carvão
        ("(O)378", 1, 2, 3),   // Minério de cobre
        ("(O)380", 1, 2, 2),   // Minério de ferro
        ("(O)535", 1, 1, 2),   // Geodo
        ("(O)536", 1, 1, 1),   // Geodo congelado
    };
    private const string ItemFiber      = "(O)771";
    private const string ItemSap        = "(O)92";
    private const string ItemMixedSeeds = "(O)770";
    private const string ItemAcorn      = "(O)309";   // Bolota (Carvalho)
    private const string ItemMapleSeed  = "(O)310";   // Semente de Bordo
    private const string ItemPineCone   = "(O)311";   // Pinha

    // -----------------------------------------------------------------------
    // Scan: conta elementos sem modificar nada
    // -----------------------------------------------------------------------

    public static ScanResult Scan(GameLocation location, Rectangle area)
    {
        int normalTrees = 0, fruitTrees = 0, grass = 0, otherTerrain = 0;
        int weeds = 0, twigs = 0, stones = 0, otherObj = 0;
        int readyCrops = 0, dryDirt = 0, growable = 0;

        foreach (var pair in location.terrainFeatures.Pairs)
        {
            if (!Contains(area, pair.Key)) continue;

            switch (pair.Value)
            {
                case FruitTree fruitTree:
                    fruitTrees++;
                    if (!fruitTree.stump.Value && fruitTree.fruit.Count > 0)
                        readyCrops++; // fruta madura conta como colheita pronta
                    break;

                case Tree:
                    normalTrees++;
                    break;

                case Grass:
                    grass++;
                    break;

                case HoeDirt dirt:
                    // O próprio HoeDirt (solo arado) é sempre protegido — contamos, mas não removemos.
                    // O cultivo em cima dele e o estado de rega são tratados separadamente.
                    otherTerrain++;
                    if (IsCropReadyToHarvest(dirt))
                        readyCrops++;
                    if (IsCropGrowable(dirt))
                        growable++;
                    if (dirt.state.Value != HoeDirt.watered)
                        dryDirt++;
                    break;

                default:
                    otherTerrain++; // Flooring, outros → protegidos
                    break;
            }
        }

        // Troncos, tocos e pedregulhos grandes (ocupam 2x2 tiles)
        foreach (var clump in location.resourceClumps)
        {
            if (!Contains(area, clump.Tile)) continue;

            int id = clump.parentSheetIndex.Value;
            if (id == ClumpStump || id == ClumpLog)            normalTrees++;
            else if (id == ClumpBoulder || id == ClumpMeteor)  stones++;
        }

        foreach (var pair in location.objects.Pairs)
        {
            if (!Contains(area, pair.Key)) continue;

            var    obj  = pair.Value;
            string name = obj.Name ?? "";

            if      (name.Equals("Weeds", StringComparison.OrdinalIgnoreCase)) weeds++;
            else if (obj.ItemId == "294" || obj.ItemId == "295")               twigs++;
            else if (name.Equals("Stone", StringComparison.OrdinalIgnoreCase)) stones++;
            else                                                                 otherObj++;
        }

        int tillable = TillEngine.CountTillable(location, area);

        return new ScanResult(
            normalTrees, fruitTrees, grass, otherTerrain,
            weeds, twigs, stones, otherObj,
            readyCrops, dryDirt, growable, tillable,
            location.Name, area);
    }

    // -----------------------------------------------------------------------
    // Clear: executa todas as operações habilitadas nas options
    // -----------------------------------------------------------------------

    public static ClearResult Clear(
        GameLocation location,
        Rectangle area,
        ClearOptions opts,
        IMonitor monitor)
    {
        int treesRemoved   = 0;
        int grassRemoved   = 0;
        int objectsRemoved = 0;
        int cropsHarvested = 0;
        int cropsWatered   = 0;
        int tilesTilled    = 0;
        int clayGiven      = 0;
        int cropsGrown     = 0;

        _collect = opts.CollectDrops;
        _dropMode = opts.DropMode;
        _dropMult = Math.Clamp(opts.DropBoostMultiplier, 1, 20);

        // ── Árvores comuns ──────────────────────────────────────────────────
        //
        // Remoção direta. Capturamos o objeto Tree ANTES de remover para
        // calcular os drops (madeira, seiva, bolotas/sementes) com base no
        // tipo e estágio de crescimento da árvore.
        //
        if (opts.RemoveTrees)
        {
            var treesToRemove = location.terrainFeatures.Pairs
                .Where(p => Contains(area, p.Key) && p.Value is Tree)
                .Select(p => (Tile: p.Key, Tree: (Tree)p.Value))
                .ToList();

            foreach (var (tile, tree) in treesToRemove)
            {
                location.terrainFeatures.Remove(tile);
                treesRemoved++;

                // Tapper (e o produto dentro dele) estava preso na árvore: devolve.
                ReleaseTapper(location, tile);
                GiveTreeDrops(tree, location, tile);
            }
        }

        // ── Tocos e troncos grandes (junto com "árvores"); pedregulhos (junto com "pedras") ──
        if (opts.RemoveTrees)  treesRemoved   += RemoveClumps(location, area, true);
        if (opts.RemoveStones) objectsRemoved += RemoveClumps(location, area, false);

        // ── Grama ─────────────────────────────────────────────────────────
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
                GiveItem(ItemFiber, 1, location, tile);
            }
        }

        // ── Crescimento instantâneo ─────────────────────────────────────────
        // Antes da colheita: "crescer" + "colher" na mesma execução já colhe.
        if (opts.GrowCrops)
        {
            foreach (var pair in location.terrainFeatures.Pairs)
            {
                if (!Contains(area, pair.Key) || pair.Value is not HoeDirt dirt) continue;
                if (!IsCropGrowable(dirt)) continue;

                try
                {
                    GrowCropNow(dirt.crop);
                    cropsGrown++;
                }
                catch (Exception ex)
                {
                    monitor.Log($"Falha ao crescer cultivo em {pair.Key.X},{pair.Key.Y}: {ex.Message}", LogLevel.Trace);
                }
            }
        }

        // ── Cultivos (colheita) ─────────────────────────────────────────────
        if (opts.HarvestCrops)
        {
            var cropsToHarvest = location.terrainFeatures.Pairs
                .Where(p => Contains(area, p.Key) &&
                            p.Value is HoeDirt dirt && IsCropReadyToHarvest(dirt))
                .Select(p => (Tile: p.Key, Dirt: (HoeDirt)p.Value))
                .ToList();

            foreach (var (tile, dirt) in cropsToHarvest)
            {
                if (dirt.crop == null || dirt.crop.dead.Value) continue;

                // harvest() devolve true quando o pé acabou (colheita única) e false quando
                // rebrota (tomate, mirtilo...) — nos dois casos os itens já foram entregues.
                bool ok = dirt.crop.harvest((int)tile.X, (int)tile.Y, dirt);
                bool regrew = !ok && dirt.crop != null && dirt.crop.dayOfCurrentPhase.Value > 0;

                if (ok || regrew)
                    cropsHarvested++;

                if (ok)
                {
                    try   { dirt.destroyCrop(false); }
                    catch { dirt.crop = null; } // fallback seguro
                }
            }

            // Frutas das árvores frutíferas (macieira, laranjeira...): colher junto.
            foreach (var pair in location.terrainFeatures.Pairs.ToList())
            {
                if (!Contains(area, pair.Key) || pair.Value is not FruitTree fruitTree) continue;
                cropsHarvested += HarvestFruitTree(fruitTree, location, pair.Key);
            }
        }

        // ── Objetos elegíveis (ervas, galhos, pedras) ──────────────────────
        //
        // Capturamos o objeto ANTES de remover para calcular o drop correto.
        //
        if (opts.RemoveWeeds || opts.RemoveTwigs || opts.RemoveStones)
        {
            var objectsToRemove = location.objects.Pairs
                .Where(p => Contains(area, p.Key) && IsEligible(p.Value, opts))
                .Select(p => (Tile: p.Key, Obj: p.Value))
                .ToList();

            foreach (var (tile, obj) in objectsToRemove)
            {
                location.objects.Remove(tile);
                objectsRemoved++;
                GiveObjectDrops(obj, location, opts, tile);
            }
        }

        // ── Arar terra livre ────────────────────────────────────────────────
        // Depois das remoções: tiles limpos agora (grama, pedra, erva, galho, árvore)
        // já aparecem livres. A rega vem em seguida para molhar o solo recém-arado.
        if (opts.TillGround)
        {
            tilesTilled = TillEngine.TillArea(location, area, monitor);

            // Argila: o mod ara direto (sem a enxada), então o sorteio do jogo não roda.
            if (opts.ClayOnTill && tilesTilled > 0)
            {
                int chance = Math.Clamp(opts.ClayChancePercent, 0, 100);
                for (int i = 0; i < tilesTilled; i++)
                    if (Roll(chance / 100.0))
                        clayGiven++;

                GiveItem(ItemClay, clayGiven, location, Game1.player.Tile);
            }
        }

        // ── Solo arado (rega) ───────────────────────────────────────────────
        if (opts.WaterCrops)
        {
            var dirtToWater = location.terrainFeatures.Pairs
                .Where(p => Contains(area, p.Key) &&
                            p.Value is HoeDirt dirt &&
                            dirt.state.Value != HoeDirt.watered)
                .Select(p => (Tile: p.Key, Dirt: (HoeDirt)p.Value))
                .ToList();

            foreach (var (_, dirt) in dirtToWater)
            {
                dirt.state.Value = HoeDirt.watered;
                cropsWatered++;
            }
        }

        return new ClearResult(treesRemoved, grassRemoved, objectsRemoved, cropsHarvested, cropsWatered, tilesTilled, clayGiven, cropsGrown, 0);
    }

    // -----------------------------------------------------------------------
    // Drops por tipo de elemento
    // -----------------------------------------------------------------------

    /// <summary>true = drops vão para o inventário; false = caem no chão do tile.</summary>
    private static bool _collect = true;
    private static int  _dropMode = 0;
    private static int  _dropMult = 2;

    /// <summary>
    /// Sorteio dos drops: modo 0 = chance do jogo; 1 = chance x multiplicador (máx. 100%); 2 = sempre.
    /// </summary>
    private static bool Roll(double baseChance)
    {
        if (_dropMode == 2) return true;
        double chance = _dropMode == 1 ? Math.Min(1.0, baseChance * _dropMult) : baseChance;
        return Game1.random.NextDouble() < chance;
    }

    /// <summary>
    /// Drops de árvore, como se ela fosse derrubada e o toco também:
    /// adulta → madeira, seiva e a semente do tipo (bolota, semente de bordo, pinha, coco...),
    /// mais madeira de lei (mogno), musgo e o tapper com o produto dentro.
    /// Toco → só a madeira do toco. Muda → só a semente.
    /// </summary>
    private static void GiveTreeDrops(Tree tree, GameLocation location, Vector2 tile)
    {
        int stage       = tree.growthStage.Value;
        string treeType = tree.treeType.Value;

        // Semente do tipo: vem dos dados do jogo (funciona com mogno, palmeira, cogumelo, mods...).
        string? seedId = null;
        bool hardwood  = false;
        double seedChance = 0.75; // padrão do jogo; sobrescrito pelos dados da árvore
        try
        {
            var data = tree.GetData();
            if (data != null)
            {
                seedId   = data.SeedItemId;
                seedChance = data.SeedOnChopChance;
                hardwood = data.DropHardwoodOnLumberChop;
            }
        }
        catch { /* usa o plano B abaixo */ }
        seedId ??= GetTreeSeedId(treeType);
        if (seedId is not null && !seedId.StartsWith("("))
            seedId = "(O)" + seedId;

        // Musgo (árvores com musgo dão musgo ao serem cortadas).
        if (tree.hasMoss.Value)
            GiveItem("(O)Moss", Game1.random.Next(1, 3), location, tile);

        if (tree.stump.Value)
        {
            // Só sobrou o toco: madeira do toco (+ madeira de lei se for mogno).
            GiveItem(ItemWood, 5, location, tile);
            if (hardwood) GiveItem(ItemHardwood, 1, location, tile);
            return;
        }

        if (stage <= 0) return; // Semente no chão — sem drop

        if (stage >= 5)
        {
            // Árvore adulta: tronco (12) + toco (5), seiva e semente do tipo.
            GiveItem(ItemWood, 17, location, tile);
            GiveItem(ItemSap,   1, location, tile);
            if (hardwood)         GiveItem(ItemHardwood, 2, location, tile);
            if (seedId is not null && Roll(seedChance)) GiveItem(seedId, 1, location, tile);
        }
        else
        {
            // Muda: devolve a semente (ou um pouco de madeira se o tipo não tem semente).
            if (seedId is not null) { if (Roll(seedChance)) GiveItem(seedId, 1, location, tile); }
            else                    GiveItem(ItemWood, stage >= 3 ? 4 : 2, location, tile);
        }
    }

    private const int ClumpStump = 600, ClumpLog = 602, ClumpBoulder = 672, ClumpMeteor = 622;

    /// <summary>
    /// Remove tocos e troncos grandes (wood = true) ou pedregulhos e meteoritos (wood = false)
    /// da área e entrega o que o jogo daria: tronco 8 madeira de lei, toco grande 2,
    /// pedregulho 15 pedras, meteorito 6 minérios de irídio.
    /// </summary>
    private static int RemoveClumps(GameLocation location, Rectangle area, bool wood)
    {
        var found = location.resourceClumps
            .Where(c => Contains(area, c.Tile) && (wood
                ? c.parentSheetIndex.Value is ClumpStump or ClumpLog
                : c.parentSheetIndex.Value is ClumpBoulder or ClumpMeteor))
            .ToList();

        foreach (var clump in found)
        {
            location.resourceClumps.Remove(clump);
            Vector2 tile = clump.Tile;

            switch (clump.parentSheetIndex.Value)
            {
                case ClumpStump:   GiveItem(ItemHardwood, 2,  location, tile); break;
                case ClumpLog:     GiveItem(ItemHardwood, 8,  location, tile); break;
                case ClumpBoulder: GiveItem(ItemStone,    15, location, tile); break;
                case ClumpMeteor:  GiveItem("(O)386",     6,  location, tile); break;
            }
        }
        return found.Count;
    }

    /// <summary>
    /// Se havia um tapper na árvore removida, devolve o tapper ao jogador
    /// e entrega o produto que estava dentro (xarope, resina, etc.).
    /// </summary>
    private static void ReleaseTapper(GameLocation location, Vector2 tile)
    {
        if (!location.objects.TryGetValue(tile, out var obj)) return;
        if (obj.ItemId != "105" && obj.ItemId != "264") return; // tapper e tapper reforçado

        location.objects.Remove(tile);

        var product = obj.heldObject.Value;
        if (product != null && obj.readyForHarvest.Value)
            GiveItem(product, location, tile);

        obj.heldObject.Value = null;
        GiveItem(obj, location, tile);
    }

    /// <summary>
    /// Retorna o ID do item semente do tipo de árvore (plano B quando os dados do jogo não respondem).
    /// </summary>
    private static string? GetTreeSeedId(string treeType) => treeType switch
    {
        "1" => ItemAcorn,      // Carvalho → Bolota
        "2" => ItemMapleSeed,  // Bordo    → Semente de Bordo
        "3" => ItemPineCone,   // Pinheiro → Pinha
        _   => null
    };

    /// <summary>
    /// Pedras de minério: item que o jogo dá ao quebrar cada tipo (id do nó → id do item, mín, máx).
    /// Pedras comuns não estão aqui: dão pedra + o bônus sorteado.
    /// </summary>
    private static readonly Dictionary<string, (string Id, int Min, int Max)> NodeDrops = new()
    {
        ["751"] = ("(O)378", 1, 2),  // Nó de cobre
        ["290"] = ("(O)380", 1, 2),  // Nó de ferro
        ["764"] = ("(O)384", 1, 2),  // Nó de ouro
        ["765"] = ("(O)386", 1, 2),  // Nó de irídio
        ["75"]  = ("(O)535", 1, 1),  // Nó de geodo
        ["76"]  = ("(O)536", 1, 1),  // Nó de geodo congelado
        ["77"]  = ("(O)537", 1, 1),  // Nó de geodo magmático
        ["819"] = ("(O)749", 1, 1),  // Nó de geodo ômega
        ["95"]  = ("(O)909", 1, 1),  // Nó radioativo
        ["2"]   = ("(O)72",  1, 1),  // Diamante
        ["4"]   = ("(O)64",  1, 1),  // Rubi
        ["6"]   = ("(O)70",  1, 1),  // Jade
        ["8"]   = ("(O)66",  1, 1),  // Ametista
        ["10"]  = ("(O)68",  1, 1),  // Topázio
        ["12"]  = ("(O)60",  1, 1),  // Esmeralda
        ["14"]  = ("(O)62",  1, 1),  // Água-marinha
        ["818"] = ("(O)330", 1, 2),  // Pedra de argila
        ["816"] = ("(O)881", 1, 2),  // Nó de fóssil (fragmento de osso)
        ["817"] = ("(O)881", 1, 2),
    };

    /// <summary>
    /// Drops de objetos elegíveis:
    /// ervas → fibra (+ chance de sementes mistas), galhos → madeira,
    /// pedras → pedra + bônus (ou o minério/gema do nó).
    /// </summary>
    private static void GiveObjectDrops(StardewValley.Object obj, GameLocation location, ClearOptions opts, Vector2 tile)
    {
        string name = obj.Name ?? "";

        if (name.Equals("Weeds", StringComparison.OrdinalIgnoreCase))
        {
            GiveItem(ItemFiber, 1, location, tile);

            // 25% de chance de sementes mistas — igual ao comportamento do jogo base
            if (Roll(0.25))
                GiveItem(ItemMixedSeeds, 1, location, tile);
        }
        else if (obj.ItemId == "294" || obj.ItemId == "295")
        {
            // Galhos → madeira
            GiveItem(ItemWood, 1, location, tile);
        }
        else if (name.Equals("Stone", StringComparison.OrdinalIgnoreCase))
        {
            // Nó de minério/gema: o que o nó dá no jogo (+ 1 pedra)
            if (NodeDrops.TryGetValue(obj.ItemId, out var node))
            {
                GiveItem(ItemStone, 1, location, tile);
                GiveItem(node.Id, Game1.random.Next(node.Min, node.Max + 1), location, tile);
                return;
            }

            // Pedra comum → pedra, mais um bônus sorteado (carvão, cobre, ferro ou geodo)
            GiveItem(ItemStone, 1, location, tile);

            if (Roll(Math.Clamp(opts.StoneBonusChancePercent, 0, 100) / 100.0))
            {
                int roll = Game1.random.Next(StoneBonusLoot.Sum(l => l.Weight));
                foreach (var loot in StoneBonusLoot)
                {
                    if (roll < loot.Weight)
                    {
                        GiveItem(loot.Id, Game1.random.Next(loot.Min, loot.Max + 1), location, tile);
                        break;
                    }
                    roll -= loot.Weight;
                }
            }
        }
    }

    // -----------------------------------------------------------------------
    // Entrega de item
    // -----------------------------------------------------------------------

    /// <summary>
    /// Entrega o item. Com "coletar drops" ligado vai para o inventário (se estiver cheio,
    /// o excesso cai perto do jogador). Desligado, cai no chão do tile, como no jogo.
    /// </summary>
    private static void GiveItem(string itemId, int quantity, GameLocation location, Vector2 tile)
    {
        if (quantity <= 0) return;
        if (!ItemRegistry.Exists(itemId)) return; // item inexistente nesta versão do jogo: ignora

        GiveItem(ItemRegistry.Create(itemId, quantity), location, tile);
    }

    private static void GiveItem(Item item, GameLocation location, Vector2 tile)
    {
        if (_collect && Game1.player.addItemToInventoryBool(item))
            return;

        Vector2 origin = _collect
            ? Game1.player.Position
            : new Vector2(tile.X * 64f + 32f, tile.Y * 64f + 32f);

        Game1.createItemDebris(item, origin, Game1.random.Next(4), location);
    }

    // -----------------------------------------------------------------------
    // Helpers privados
    // -----------------------------------------------------------------------

    /// <summary>Cultivo vivo que ainda não terminou de crescer (ou está esperando o rebrote).</summary>
    private static bool IsCropGrowable(HoeDirt dirt)
    {
        var crop = dirt.crop;
        if (crop == null || crop.dead.Value) return false;

        bool growing   = crop.currentPhase.Value < crop.phaseDays.Count - 1;
        bool regrowing = crop.currentPhase.Value >= crop.phaseDays.Count - 1 && crop.dayOfCurrentPhase.Value > 0;
        return growing || regrowing;
    }

    /// <summary>Vai direto para a fase final e zera a espera: o cultivo fica pronto para colher.</summary>
    private static void GrowCropNow(Crop crop)
    {
        crop.currentPhase.Value      = Math.Max(0, crop.phaseDays.Count - 1);
        crop.dayOfCurrentPhase.Value = 0;
    }

    private static bool IsCropReadyToHarvest(HoeDirt dirt)
    {
        var crop = dirt.crop;
        if (crop == null || crop.dead.Value) return false;
        // Pronto na fase final e sem espera de rebrote (cultivo que rebrota espera dayOfCurrentPhase dias)
        return crop.currentPhase.Value >= crop.phaseDays.Count - 1
            && (!crop.fullyGrown.Value || crop.dayOfCurrentPhase.Value <= 0);
    }

    private static bool IsEligible(StardewValley.Object obj, ClearOptions opts)
    {
        string name = obj.Name ?? "";
        if (opts.RemoveWeeds  && name.Equals("Weeds", StringComparison.OrdinalIgnoreCase)) return true;
        if (opts.RemoveTwigs  && (obj.ItemId == "294" || obj.ItemId == "295"))              return true;
        if (opts.RemoveStones && name.Equals("Stone", StringComparison.OrdinalIgnoreCase))  return true;
        return false;
    }

    private static bool Contains(Rectangle area, Vector2 tile) =>
        tile.X >= area.X && tile.X < area.Right &&
        tile.Y >= area.Y && tile.Y < area.Bottom;

    /// <summary>Colhe as frutas maduras de uma árvore frutífera. Retorna 1 se havia fruta.</summary>
    private static int HarvestFruitTree(FruitTree tree, GameLocation location, Vector2 tile)
    {
        if (tree.stump.Value || tree.fruit.Count == 0) return 0;

        foreach (var item in tree.fruit.ToList())
            GiveItem(item, location, tile);

        tree.fruit.Clear();
        return 1;
    }
}
