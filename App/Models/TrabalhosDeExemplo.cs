namespace App.Models
{
    /// <summary>
    /// Trabalhos fictícios que ficam só na memória. Não passam pelo banco.
    /// </summary>
    public static class TrabalhosDeExemplo
    {
        /// <summary>Preços inventados, por barra de 6 m.</summary>
        public static readonly IReadOnlyDictionary<string, decimal> PrecoPorBarra = new Dictionary<string, decimal>
        {
            ["Metalon 50×30"] = 95m,
            ["Metalon 30×20"] = 52m,
            ["Barra chata 1.1/4\""] = 48m,
            ["Ferro quadrado 1/2\""] = 55m,
            ["Perfil U 100×40"] = 240m,
            ["Cantoneira 1.1/2\""] = 85m,
            ["Tubo redondo 2\""] = 130m,
            ["Tubo redondo 1\""] = 70m,
        };

        public static readonly Trabalho[] Todos =
        {
            new("Portão da garagem", "portao", "3,00 × 2,10 m", new Peca[]
            {
                new("Travessa do quadro", "Metalon 50×30", 3000, 3),
                new("Montante do quadro", "Metalon 50×30", 2100, 2),
                new("Barra vertical", "Metalon 30×20", 2000, 22),
            }),
            new("Grades das janelas", "grade", "4 vãos de 1,50 × 1,20 m", new Peca[]
            {
                new("Travessa", "Barra chata 1.1/4\"", 1500, 12),
                new("Lateral", "Barra chata 1.1/4\"", 1200, 8),
                new("Barra vertical", "Metalon 30×20", 1150, 44),
            }),
            new("Escada do mezanino", "escada", "14 degraus de 0,90 m", new Peca[]
            {
                new("Viga lateral", "Perfil U 100×40", 4200, 2),
                new("Frente e fundo do degrau", "Cantoneira 1.1/2\"", 900, 28),
                new("Lado do degrau", "Cantoneira 1.1/2\"", 280, 28),
            }),
            new("Corrimão da entrada", "corrimao", "4,20 m", new Peca[]
            {
                new("Corrimão", "Tubo redondo 2\"", 4200, 2),
                new("Montante", "Tubo redondo 2\"", 900, 8),
                new("Travessa intermediária", "Tubo redondo 1\"", 4200, 4),
            }),
        };
    }
}
