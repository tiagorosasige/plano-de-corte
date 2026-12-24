using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using App.Models;
using MongoDB.Bson;

namespace App.Services
{
    /// <summary>
    /// Regras dos trabalhos e das sobras. Uma ponta só entra num plano depois de reservada,
    /// e a reserva é indivisível no armazenamento: ela nunca fica em dois trabalhos.
    /// </summary>
    public class Oficina
    {
        private static readonly string[] Tipos = { "portao", "grade", "escada", "corrimao" };
        private const int MaximoDeLetras = 100;
        private const int MaximoDePerfis = 50;

        /// <summary>Vezes que o plano tenta reservar pontas antes de desistir delas e usar só barras novas.</summary>
        private const int TentativasComPontas = 5;
        private readonly IOficinaStore _store;

        public Oficina(IOficinaStore store) => _store = store;

        public IReadOnlyList<Cliente> BuscarClientes(string texto) => _store.BuscarClientes(texto);
        public IReadOnlyList<Produto> BuscarProdutos(string texto) => _store.BuscarProdutos(texto);

        public (string? Id, string? Erro) Salvar(NovoTrabalho novo)
        {
            var nome = novo.Nome?.Trim() ?? "";
            if (nome.Length is 0 or > 100) return (null, "Informe o nome do trabalho (até 100 letras).");
            var cliente = _store.Cliente(novo.ClienteId ?? "");
            if (cliente == null) return (null, "Escolha um cliente do cadastro.");
            if (!Tipos.Contains(novo.Tipo)) return (null, "Tipo de trabalho desconhecido.");

            var pecas = (novo.Pecas ?? Array.Empty<Peca>()).Where(p => p.Quantidade > 0).ToArray();
            if (pecas.Length == 0) return (null, "A lista de peças está vazia.");
            if (pecas.Any(p => string.IsNullOrWhiteSpace(p.Nome) || string.IsNullOrWhiteSpace(p.Perfil)))
                return (null, "Toda peça precisa de nome e perfil.");
            if (pecas.Any(p => p.ComprimentoMm <= 0 || p.ComprimentoMm > Otimizador.BarraMm))
                return (null, "Há peça sem medida ou maior que a barra de 6 m.");
            if (pecas.Sum(p => (long)p.Quantidade) > 2000) return (null, "O limite é de 2.000 peças por trabalho.");
            if (pecas.Any(p => p.Nome.Length > MaximoDeLetras || p.Perfil.Length > MaximoDeLetras))
                return (null, $"O nome e o perfil da peça têm até {MaximoDeLetras} letras.");
            if (pecas.Select(p => p.Perfil).Distinct().Count() > MaximoDePerfis)
                return (null, $"O limite é de {MaximoDePerfis} perfis diferentes por trabalho.");
            var medida = novo.Medida?.Trim() ?? "";
            if (medida.Length > MaximoDeLetras) return (null, $"A medida tem até {MaximoDeLetras} letras.");

            var trabalho = new PlanoCorteTrabalho
            {
                Id = ObjectId.GenerateNewId().ToString(),
                Nome = nome,
                ClienteId = cliente.Id,
                Cliente = cliente.Nome,
                Tipo = novo.Tipo,
                Medida = medida,
                PecasJson = JsonSerializer.Serialize(pecas),
                PrecosJson = JsonSerializer.Serialize(Precos(pecas, novo.Produtos)),
                CriadoEm = DateTime.UtcNow,
            };
            Inserir(trabalho, pecas);
            return (trabalho.Id, null);
        }

        /// <summary>Preço do produto escolhido ou, sem escolha, do produto com o mesmo nome do perfil.</summary>
        private Dictionary<string, decimal> Precos(Peca[] pecas, Dictionary<string, string>? escolhidos)
        {
            var perfis = pecas.Select(p => p.Perfil).Distinct().ToArray();
            var comEscolha = perfis
                .Where(p => escolhidos != null && !string.IsNullOrEmpty(escolhidos.GetValueOrDefault(p)))
                .ToDictionary(p => p, p => escolhidos![p]);
            var semEscolha = perfis.Where(p => !comEscolha.ContainsKey(p)).ToArray();

            // Duas consultas para o trabalho inteiro: uma pelos produtos escolhidos, outra pelos nomes dos perfis.
            var porId = _store.Produtos(comEscolha.Values.Distinct().ToArray()).ToDictionary(p => p.Id);
            var porNome = _store.ProdutosComNome(semEscolha)
                .GroupBy(p => p.Nome, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var precos = new Dictionary<string, decimal>();
            foreach (var perfil in perfis)
            {
                var produto = comEscolha.TryGetValue(perfil, out var id)
                    ? porId.GetValueOrDefault(id)
                    : porNome.GetValueOrDefault(perfil);
                if (produto is { Preco: > 0 }) precos[perfil] = produto.Preco;
            }
            return precos;
        }

        /// <summary>As pontas que um plano reservou, separadas pelo dono que tinham antes.</summary>
        private record Reservas(string[] Livres, string[] DoPlanoAnterior, string? PlanoAnterior)
        {
            public static readonly Reservas Nenhuma = new(Array.Empty<string>(), Array.Empty<string>(), null);
        }

        private void Inserir(PlanoCorteTrabalho trabalho, Peca[] pecas)
        {
            var (planoId, planoJson, reservas) = Planejar(pecas, null);
            trabalho.PlanoId = planoId;
            trabalho.PlanoJson = planoJson;
            try
            {
                _store.Inserir(trabalho);
            }
            catch
            {
                Devolver(reservas, planoId);
                throw;
            }
        }

        /// <summary>
        /// Calcula e reserva as pontas usadas. Se outra pessoa pegar uma delas no meio,
        /// devolve o que reservou e calcula de novo.
        /// </summary>
        private (string PlanoId, string PlanoJson, Reservas Reservas) Planejar(Peca[] pecas, string? planoAtual)
        {
            var planoId = ObjectId.GenerateNewId().ToString();
            var perfisDasPecas = pecas.Select(p => p.Perfil).Distinct().ToArray();

            for (var tentativa = 0; tentativa < TentativasComPontas; tentativa++)
            {
                // Só as pontas que servem a este trabalho: dos perfis dele, livres ou já reservadas para ele.
                var disponiveis = _store.SobrasParaPlanejar(perfisDasPecas, planoAtual);
                var perfis = Otimizador.Calcular(
                    pecas,
                    disponiveis.Select(s => new SobraGuardada(s.Id, s.Perfil, s.ComprimentoMm)).ToArray());

                var donos = disponiveis.ToDictionary(s => s.Id, s => s.Reserva);
                var usadas = perfis.SelectMany(p => p.Grupos).SelectMany(g => g.SobraIds).ToArray();
                var reservas = new Reservas(
                    usadas.Where(id => donos[id] == null).ToArray(),
                    usadas.Where(id => donos[id] != null).ToArray(),
                    planoAtual);

                if (Reservar(reservas, planoId)) return (planoId, JsonSerializer.Serialize(perfis), reservas);
                Devolver(reservas, planoId);
            }

            // Outra pessoa levou pontas em todas as tentativas: desiste delas e usa só barras novas.
            var soBarrasNovas = Otimizador.Calcular(pecas, Array.Empty<SobraGuardada>());
            return (planoId, JsonSerializer.Serialize(soBarrasNovas), Reservas.Nenhuma);
        }

        // Uma gravação por grupo, com a condição junto: se alguma ponta já tem outro dono, a contagem não fecha.
        private bool Reservar(Reservas reservas, string planoId) =>
            _store.TrocarReservas(reservas.Livres, null, planoId) == reservas.Livres.Length
            && (reservas.DoPlanoAnterior.Length == 0
                || _store.TrocarReservas(reservas.DoPlanoAnterior, reservas.PlanoAnterior, planoId) == reservas.DoPlanoAnterior.Length);

        // Só volta o que está mesmo com este plano; cada ponta retorna ao dono que tinha antes.
        private void Devolver(Reservas reservas, string planoId)
        {
            if (reservas.Livres.Length > 0) _store.TrocarReservas(reservas.Livres, planoId, null);
            if (reservas.DoPlanoAnterior.Length > 0)
                _store.TrocarReservas(reservas.DoPlanoAnterior, planoId, reservas.PlanoAnterior);
        }

        /// <summary>Refaz o plano com as sobras de agora. Só antes do primeiro corte.</summary>
        public bool Recalcular(string id)
        {
            var trabalho = _store.Trabalho(id);
            if (trabalho == null || trabalho.IniciadoEm != null) return false;

            var (revisao, anterior) = (trabalho.Revisao, trabalho.PlanoId);
            var (planoId, planoJson, reservas) = Planejar(Pecas(trabalho), anterior);
            trabalho.PlanoId = planoId;
            trabalho.PlanoJson = planoJson;
            trabalho.Revisao++;
            if (!_store.Substituir(trabalho, revisao))
            {
                Devolver(reservas, planoId);
                // Se o trabalho foi excluído enquanto se calculava, o que voltou para ele fica livre.
                if (_store.Trabalho(id) == null) Liberar(anterior);
                return false;
            }

            Liberar(anterior);
            return true;
        }

        /// <summary>
        /// Apaga um trabalho que ainda não começou a ser cortado e devolve as pontas dele
        /// para a prateleira.
        /// </summary>
        public bool Excluir(string id)
        {
            while (true)
            {
                var trabalho = _store.Trabalho(id);
                if (trabalho == null || trabalho.IniciadoEm != null) return false;

                // Só apaga se ninguém gravou no meio, como um primeiro "Cortei".
                if (!_store.Excluir(id, trabalho.Revisao)) continue;
                Liberar(trabalho.PlanoId);
                return true;
            }
        }

        private void Liberar(string planoId) => _store.LiberarReservas(planoId);

        /// <summary>
        /// Marca que o corte começou: daqui em diante o plano não muda. Falso se o plano
        /// que a pessoa está vendo já não é o atual, ou se o trabalho já foi cortado.
        /// </summary>
        public bool Iniciar(string id, string planoId)
        {
            while (true)
            {
                var trabalho = _store.Trabalho(id);
                if (trabalho == null || trabalho.PlanoId != planoId || trabalho.CortadoEm != null) return false;
                if (trabalho.IniciadoEm != null) return true;

                var revisao = trabalho.Revisao++;
                trabalho.IniciadoEm = DateTime.UtcNow;
                if (_store.Substituir(trabalho, revisao)) return true;
            }
        }

        /// <summary>Consome as pontas usadas e guarda as novas. Repetir não duplica nada.</summary>
        public bool Concluir(string id, string planoId)
        {
            if (!Iniciar(id, planoId)) return false;
            var trabalho = _store.Trabalho(id)!;
            var minimo = _store.MinimoMm;
            var numero = 0;
            var novas = new List<PlanoCorteSobra>();
            var consumidas = new List<string>();

            // Monta as listas na memória e grava cada uma de uma vez.
            foreach (var perfil in Perfis(trabalho))
                foreach (var grupo in perfil.Grupos)
                {
                    for (var i = 0; i < grupo.Vezes; i++)
                    {
                        numero++;
                        if (grupo.SobraMm < minimo) continue;
                        novas.Add(new PlanoCorteSobra
                        {
                            Id = IdDaPonta(id, numero),
                            Perfil = perfil.Perfil,
                            ComprimentoMm = grupo.SobraMm,
                            Origem = trabalho.Nome,
                            CriadaEm = DateTime.UtcNow,
                        });
                    }
                    consumidas.AddRange(grupo.SobraIds);
                }
            _store.Acrescentar(novas);
            _store.Consumir(consumidas);

            while (trabalho.CortadoEm == null)
            {
                var revisao = trabalho.Revisao++;
                trabalho.CortadoEm = DateTime.UtcNow;
                trabalho.MinimoNoCorte = minimo;
                if (_store.Substituir(trabalho, revisao)) break;
                trabalho = _store.Trabalho(id)!;
            }
            return true;
        }

        /// <summary>O mesmo trabalho e a mesma barra dão sempre o mesmo Id.</summary>
        private static string IdDaPonta(string trabalhoId, int barra) =>
            Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes($"{trabalhoId}:{barra}")))[..24].ToLowerInvariant();

        public TelaTrabalhos Trabalhos()
        {
            var minimo = _store.MinimoMm;
            return new TelaTrabalhos(_store.Trabalhos().Select(t => Calculado(t, minimo)).ToArray());
        }

        public TelaSobras Sobras()
        {
            var pontas = _store.Sobras();
            // Só os trabalhos donos das pontas que estão na tela.
            var donos = _store.DonosDasReservas(
                pontas.Where(s => s.Reserva != null).Select(s => s.Reserva!).Distinct().ToArray());
            var perfis = pontas
                .GroupBy(s => s.Perfil)
                .OrderBy(g => g.Key)
                .Select(g => new PerfilNaPrateleira(
                    g.Key,
                    g.OrderByDescending(s => s.ComprimentoMm)
                        .Select(s => new PontaNaTela(
                            s.Id,
                            s.ComprimentoMm,
                            s.Origem,
                            Relogio.Texto(s.CriadaEm),
                            s.Reserva == null ? null : donos.GetValueOrDefault(s.Reserva, "outro trabalho")))
                        .ToArray()))
                .ToArray();
            return new TelaSobras(_store.MinimoMm, Otimizador.BarraMm, perfis);
        }

        public void GuardarAPartirDe(int mm)
        {
            if (mm >= 50 && mm <= Otimizador.BarraMm) _store.MinimoMm = mm;
        }

        private static Peca[] Pecas(PlanoCorteTrabalho t) => JsonSerializer.Deserialize<Peca[]>(t.PecasJson)!;

        private static PlanoPerfil[] Perfis(PlanoCorteTrabalho t) =>
            JsonSerializer.Deserialize<PlanoPerfil[]>(t.PlanoJson)!;

        private static TrabalhoCalculado Calculado(PlanoCorteTrabalho t, int minimo)
        {
            var perfis = Perfis(t);
            var precos = JsonSerializer.Deserialize<Dictionary<string, decimal>>(t.PrecosJson)!;
            var economia = perfis.Sum(p => p.BarrasNaOrdem - p.Barras);

            return new TrabalhoCalculado(
                t.Id,
                t.Nome,
                t.Cliente,
                t.Tipo,
                t.Medida,
                Otimizador.BarraMm,
                Otimizador.DiscoMm,
                t.CortadoEm == null ? minimo : t.MinimoNoCorte,
                t.PlanoId,
                t.IniciadoEm != null,
                t.CortadoEm != null,
                Relogio.Texto(t.CriadoEm),
                t.CortadoEm == null ? null : Relogio.Texto(t.CortadoEm.Value),
                perfis,
                perfis.Sum(p => p.Barras),
                perfis.Sum(p => p.SobrasUsadas),
                perfis.Sum(p => p.SobraMm),
                perfis.Sum(p => p.MaterialMm),
                economia,
                economia * Otimizador.BarraMm,
                perfis.Sum(p => (p.BarrasNaOrdem - p.Barras) * precos.GetValueOrDefault(p.Perfil)),
                perfis.Select(p => p.Perfil).Where(p => !precos.ContainsKey(p)).ToArray());
        }

        /// <summary>Os quatro trabalhos do modo de exemplo.</summary>
        public void CriarExemplos()
        {
            var clientes = _store.BuscarClientes("");
            for (var i = 0; i < TrabalhosDeExemplo.Todos.Length; i++)
            {
                var e = TrabalhosDeExemplo.Todos[i];
                var cliente = clientes[i];
                Salvar(new NovoTrabalho(e.Nome, cliente.Id, e.Tipo, e.Medida, e.Pecas, null));
            }
        }
    }
}
