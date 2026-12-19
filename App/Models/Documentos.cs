using VendaERP.Core;

namespace App.Models
{
    // Cada classe é uma coleção própria no banco do ERP, com o nome da classe.
    // Datas são gravadas em UTC (é como o BSON guarda) e exibidas no horário de Brasília.

    public class PlanoCorteTrabalho : Entity
    {
        public string Nome { get; set; } = "";
        public string ClienteId { get; set; } = "";
        public string Cliente { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Medida { get; set; } = "";
        public string PecasJson { get; set; } = "[]";
        public string PrecosJson { get; set; } = "{}";
        public string PlanoJson { get; set; } = "[]";

        /// <summary>Muda quando o plano é recalculado. É também o dono das pontas reservadas.</summary>
        public string PlanoId { get; set; } = "";

        /// <summary>Aumenta a cada gravação, para ninguém sobrescrever o outro.</summary>
        public int Revisao { get; set; }

        public DateTime CriadoEm { get; set; }
        public DateTime? IniciadoEm { get; set; }
        public DateTime? CortadoEm { get; set; }
        public int MinimoNoCorte { get; set; }
    }

    public class PlanoCorteSobra : Entity
    {
        public string Perfil { get; set; } = "";
        public int ComprimentoMm { get; set; }
        public string Origem { get; set; } = "";

        /// <summary>PlanoId de quem vai usar a ponta. Vazio quando está livre.</summary>
        public string? Reserva { get; set; }

        public bool Consumida { get; set; }
        public DateTime CriadaEm { get; set; }
    }

    public class PlanoCorteAjuste : Entity
    {
        public int MinimoMm { get; set; }
    }
}
