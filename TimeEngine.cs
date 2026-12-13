using StardewModdingAPI;
using StardewValley;

namespace FarmClear;

/// <summary>
/// Controle de calendário: definir uma data específica (voltar ou avançar).
/// IMPORTANTE: muda apenas o calendário. Plantações, clima e o estado do mundo
/// NÃO são simulados nem desfeitos ao pular dias.
/// </summary>
internal static class TimeEngine
{
    public static readonly string[] SeasonNames = { "Primavera", "Verao", "Outono", "Inverno" };
    public static readonly string[] DayNames    = { "Segunda", "Terca", "Quarta", "Quinta", "Sexta", "Sabado", "Domingo" };

    public const int DaysPerSeason = 28;
    public const int DaysPerYear   = 112;
    public const int MaxYear       = 999;

    // Dia 1 de cada estação cai numa segunda-feira, então (dia - 1) % 7 dá o dia da semana.
    public static string DayName(int dayOfMonth) => DayNames[(dayOfMonth - 1) % 7];

    public static int ToTotalDays(int year, int seasonIndex, int day) =>
        (year - 1) * DaysPerYear + seasonIndex * DaysPerSeason + (day - 1);

    public static (int Year, int Season, int Day) FromTotalDays(int total)
    {
        total = Math.Max(0, total);
        int year = total / DaysPerYear + 1;
        int rem  = total % DaysPerYear;
        return (year, rem / DaysPerSeason, rem % DaysPerSeason + 1);
    }

    public static int CurrentSeasonIndex => (int)Game1.season;

    public static int CurrentTotalDays =>
        ToTotalDays(Game1.year, CurrentSeasonIndex, Game1.dayOfMonth);

    public static string CurrentDateLabel() =>
        $"{SeasonNames[CurrentSeasonIndex]}, dia {Game1.dayOfMonth}, ano {Game1.year} ({DayName(Game1.dayOfMonth)})";

    /// <summary>Define a data do jogo. Retorna uma mensagem de status.</summary>
    public static string SetDate(int year, int seasonIndex, int day, IMonitor monitor)
    {
        if (!Context.IsWorldReady)
            return "Carregue um save primeiro.";
        if (!Context.IsMainPlayer)
            return "Somente o host pode mudar a data.";
        if (Game1.eventUp)
            return "Aguarde o fim do evento atual.";

        year        = Math.Clamp(year, 1, MaxYear);
        seasonIndex = Math.Clamp(seasonIndex, 0, 3);
        day         = Math.Clamp(day, 1, DaysPerSeason);

        int before = CurrentTotalDays;

        Game1.year       = year;
        Game1.season     = (Season)seasonIndex;
        Game1.dayOfMonth = day;

        // Mantém o contador de dias jogados coerente com o calendário.
        Game1.stats.DaysPlayed = (uint)(ToTotalDays(year, seasonIndex, day) + 1);

        // Atualiza o visual da estação (árvores, chão, etc.).
        Game1.setGraphicsForSeason();

        int diff = CurrentTotalDays - before;
        string msg = $"Data: {CurrentDateLabel()} ({(diff >= 0 ? "+" : "")}{diff} dias).";
        monitor.Log(msg, LogLevel.Info);
        return msg;
    }
}
