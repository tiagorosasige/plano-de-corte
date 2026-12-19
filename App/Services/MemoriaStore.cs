using System.Text.Json;
using App.Models;

namespace App.Services
{
    /// <summary>
    /// Modo de exemplo: tudo na memória, inclusive um cadastro fictício.
    /// Devolve cópias, para se comportar como um banco.
    /// </summary>
    public class MemoriaStore : IOficinaStore
    {
        private readonly object _trava = new();
        private readonly Dictionary<string, PlanoCorteTrabalho> _trabalhos = new();
        private readonly Dictionary<string, PlanoCorteSobra> _sobras = new();
        private int _minimoMm = 500;

        private static readonly Cliente[] Clientes =
        {
            new("c1", "Cliente Exemplo Alfa"),
            new("c2", "Cliente Exemplo Beta"),
            new("c3", "Cliente Exemplo Gama"),
            new("c4", "Cliente Exemplo Delta"),
        };

        private static readonly Produto[] Produtos = TrabalhosDeExemplo.PrecoPorBarra
            .Select((p, i) => new Produto($"p{i + 1}", p.Key, p.Value, "barra"))
            .ToArray();

        private static T Copia<T>(T valor) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(valor))!;

        public IReadOnlyList<PlanoCorteTrabalho> Trabalhos()
        {
            lock (_trava) return _trabalhos.Values.OrderByDescending(t => t.CriadoEm).Select(Copia).ToList();
        }

        public PlanoCorteTrabalho? Trabalho(string id)
        {
            lock (_trava) return _trabalhos.TryGetValue(id, out var t) ? Copia(t) : null;
        }

        public void Inserir(PlanoCorteTrabalho trabalho)
        {
            lock (_trava) _trabalhos.Add(trabalho.Id, Copia(trabalho));
        }

        public bool Substituir(PlanoCorteTrabalho trabalho, int revisao)
        {
            lock (_trava)
            {
                if (!_trabalhos.TryGetValue(trabalho.Id, out var atual) || atual.Revisao != revisao) return false;
                _trabalhos[trabalho.Id] = Copia(trabalho);
                return true;
            }
        }

        public bool Excluir(string id, int revisao)
        {
            lock (_trava)
                return _trabalhos.TryGetValue(id, out var atual) && atual.Revisao == revisao && _trabalhos.Remove(id);
        }

        public IReadOnlyList<PlanoCorteSobra> Sobras()
        {
            lock (_trava) return _sobras.Values.Where(s => !s.Consumida).Select(Copia).ToList();
        }

        public bool TrocarReserva(string id, string? de, string? para)
        {
            lock (_trava)
            {
                if (!_sobras.TryGetValue(id, out var s) || s.Consumida || s.Reserva != de) return false;
                s.Reserva = para;
                return true;
            }
        }

        public void Consumir(IReadOnlyCollection<string> ids)
        {
            lock (_trava)
                foreach (var id in ids)
                    if (_sobras.TryGetValue(id, out var s)) s.Consumida = true;
        }

        public void Acrescentar(PlanoCorteSobra sobra)
        {
            lock (_trava) _sobras.TryAdd(sobra.Id, Copia(sobra));
        }

        public int MinimoMm
        {
            get { lock (_trava) return _minimoMm; }
            set { lock (_trava) _minimoMm = value; }
        }

        public IReadOnlyList<Cliente> BuscarClientes(string texto) =>
            Clientes.Where(c => c.Nome.Contains(texto, StringComparison.OrdinalIgnoreCase)).ToList();

        public Cliente? Cliente(string id) => Clientes.FirstOrDefault(c => c.Id == id);

        public IReadOnlyList<Produto> BuscarProdutos(string texto) =>
            Produtos.Where(p => p.Nome.Contains(texto, StringComparison.OrdinalIgnoreCase)).ToList();

        public Produto? Produto(string id) => Produtos.FirstOrDefault(p => p.Id == id);
    }
}
