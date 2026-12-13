using System.Globalization;
using StardewModdingAPI;
using StardewValley;

namespace FarmClear;

/// <summary>
/// Dinheiro atual e "total arrecadado" (a estatística de ganhos totais do jogo).
/// Os dois são independentes: mexer em um não altera o outro.
/// </summary>
internal static class MoneyControl
{
    /// <summary>Passos disponíveis nos botões - e +.</summary>
    public static readonly long[] Steps = { 1_000, 10_000, 100_000, 1_000_000, 10_000_000 };

    private static readonly CultureInfo Pt = new("pt-BR");

    public static string Format(long value) => value.ToString("N0", Pt) + " g";

    public static long CurrentMoney  => Game1.player.Money;
    public static long CurrentTotal  => Game1.player.totalMoneyEarned;

    public static string AddMoney(long delta)
    {
        if (!Context.IsWorldReady) return "Carregue um save primeiro.";

        var  p     = Game1.player;
        uint total = p.totalMoneyEarned;   // o jogo pode somar ao total quando o dinheiro sobe

        long next = Math.Clamp((long)p.Money + delta, 0L, int.MaxValue);
        p.Money = (int)next;

        p.totalMoneyEarned = total;        // mantém o total arrecadado como estava
        return $"Dinheiro: {Format(next)}.";
    }

    public static string AddTotalEarned(long delta)
    {
        if (!Context.IsWorldReady) return "Carregue um save primeiro.";

        var  p    = Game1.player;
        long next = Math.Clamp((long)p.totalMoneyEarned + delta, 0L, uint.MaxValue);
        p.totalMoneyEarned = (uint)next;

        return $"Total arrecadado: {Format(next)}.";
    }
}
