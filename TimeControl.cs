using StardewModdingAPI;
using StardewValley;

namespace FarmClear;

/// <summary>Estado compartilhado entre ModEntry e o menu.</summary>
internal sealed class TimeOptions
{
    /// <summary>Quando true, o relógio não avança (ModEntry zera o intervalo a cada tick).</summary>
    public bool FreezeTime { get; set; } = false;
}

/// <summary>
/// Controle da hora do dia. A data fica no TimeEngine.
///
/// Observação: ajustar a hora altera só o relógio. NPCs e máquinas não
/// "recuperam" o tempo pulado; eles se acertam no próximo avanço normal.
/// </summary>
internal static class TimeControl
{
    public const int MinTime = 600;    // 6:00
    public const int MaxTime = 2550;   // 1:50 da madrugada (2600 = desmaio)

    public static string FormatTime(int time)
    {
        int h = time / 100;
        int m = time % 100;
        if (h >= 24) h -= 24;
        return $"{h:00}:{m:00}";
    }

    /// <summary>Soma (ou subtrai) minutos à hora atual, limitando entre 06:00 e 01:50.</summary>
    public static string ShiftTime(int deltaMinutes)
    {
        if (!CanChange(out string why)) return why;

        int total = ToMinutes(Game1.timeOfDay) + deltaMinutes;
        total = Math.Clamp(total, ToMinutes(MinTime), ToMinutes(MaxTime));
        total = total / 10 * 10;

        return Apply(FromMinutes(total));
    }

    /// <summary>Define a hora exata (formato do jogo: 600 = 6:00, 1430 = 14:30, 2400 = 0:00).</summary>
    public static string SetTime(int time)
    {
        if (!CanChange(out string why)) return why;

        if (time % 100 >= 60)
            return "Hora invalida: os minutos vao de 00 a 59.";

        time = Math.Clamp(time, MinTime, MaxTime);
        time = time / 10 * 10;   // o jogo só trabalha em passos de 10 minutos

        return Apply(time);
    }

    private static string Apply(int time)
    {
        Game1.timeOfDay        = time;
        Game1.gameTimeInterval = 0;
        return $"Hora ajustada para {FormatTime(time)}.";
    }

    private static bool CanChange(out string reason)
    {
        if (!Context.IsWorldReady) { reason = "Carregue um save primeiro.";            return false; }
        if (!Context.IsMainPlayer) { reason = "Somente o host pode mudar a hora.";     return false; }
        if (Game1.eventUp)         { reason = "Aguarde o fim do evento atual.";        return false; }

        reason = "";
        return true;
    }

    private static int ToMinutes(int time)    => time / 100 * 60 + time % 100;
    private static int FromMinutes(int total) => total / 60 * 100 + total % 60;
}
