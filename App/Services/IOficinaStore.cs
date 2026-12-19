using App.Models;

namespace App.Services
{
    // O que o app lê do cadastro. Ficam aqui porque App.Models já tem classes com esses nomes.
    public record Cliente(string Id, string Nome);

    public record Produto(string Id, string Nome, decimal Preco, string Unidade);

    /// <summary>Operações que o app precisa guardar. Cada uma é indivisível.</summary>
    public interface IOficinaStore
    {
        IReadOnlyList<PlanoCorteTrabalho> Trabalhos();
        PlanoCorteTrabalho? Trabalho(string id);
        void Inserir(PlanoCorteTrabalho trabalho);

        /// <summary>Só grava se a revisão no banco ainda for a informada.</summary>
        bool Substituir(PlanoCorteTrabalho trabalho, int revisao);

        /// <summary>Só apaga se a revisão no banco ainda for a informada.</summary>
        bool Excluir(string id, int revisao);

        /// <summary>Pontas ainda não consumidas.</summary>
        IReadOnlyList<PlanoCorteSobra> Sobras();

        /// <summary>Só troca se a ponta existir, não tiver sido consumida e o dono for "de".</summary>
        bool TrocarReserva(string id, string? de, string? para);

        void Consumir(IReadOnlyCollection<string> ids);

        /// <summary>Não faz nada se o Id já existir, mesmo consumido.</summary>
        void Acrescentar(PlanoCorteSobra sobra);

        int MinimoMm { get; set; }

        // Cadastro do ERP, somente leitura.
        IReadOnlyList<Cliente> BuscarClientes(string texto);
        Cliente? Cliente(string id);
        IReadOnlyList<Produto> BuscarProdutos(string texto);
        Produto? Produto(string id);
    }
}
