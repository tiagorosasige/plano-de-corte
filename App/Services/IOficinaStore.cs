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

        /// <summary>Entre os planos informados, os de trabalhos ainda não cortados, com o nome do trabalho.</summary>
        IReadOnlyDictionary<string, string> DonosDasReservas(IReadOnlyCollection<string> planoIds);

        /// <summary>Pontas ainda não consumidas, até o teto da tela da prateleira.</summary>
        IReadOnlyList<PlanoCorteSobra> Sobras();

        /// <summary>Pontas destes perfis que estão livres ou reservadas para o plano informado.</summary>
        IReadOnlyList<PlanoCorteSobra> SobrasParaPlanejar(IReadOnlyCollection<string> perfis, string? planoAtual);

        /// <summary>
        /// Troca o dono das pontas informadas, em uma gravação só. Só muda a ponta que existe, não foi
        /// consumida e tem "de" como dono. Devolve quantas mudou.
        /// </summary>
        int TrocarReservas(IReadOnlyCollection<string> ids, string? de, string? para);

        /// <summary>Solta todas as pontas reservadas para o plano.</summary>
        void LiberarReservas(string planoId);

        void Consumir(IReadOnlyCollection<string> ids);

        /// <summary>Guarda as pontas novas. Não faz nada com as de Id já existente, mesmo consumidas.</summary>
        void Acrescentar(IReadOnlyCollection<PlanoCorteSobra> sobras);

        int MinimoMm { get; set; }

        // Cadastro do ERP, somente leitura.
        IReadOnlyList<Cliente> BuscarClientes(string texto);
        Cliente? Cliente(string id);
        IReadOnlyList<Produto> BuscarProdutos(string texto);
        IReadOnlyList<Produto> Produtos(IReadOnlyCollection<string> ids);

        /// <summary>Produtos cujo nome é igual a um dos informados, sem diferenciar maiúsculas.</summary>
        IReadOnlyList<Produto> ProdutosComNome(IReadOnlyCollection<string> nomes);
    }
}
