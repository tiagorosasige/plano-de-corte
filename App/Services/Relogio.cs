namespace App.Services
{
    /// <summary>Horário de Brasília, qualquer que seja o fuso do servidor.</summary>
    public static class Relogio
    {
        private static readonly TimeZoneInfo Brasilia = Fuso();

        private static TimeZoneInfo Fuso()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
            }
        }

        public static string Texto(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Brasilia)
                .ToString("dd/MM/yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture);
    }
}
