using System.Text.RegularExpressions;
using App.Models;
using MongoDB.Bson;
using MongoDB.Driver;
using VendaERP.Core;
using VendaERP.Core.Models;

namespace App.Services
{
    /// <summary>
    /// Banco do ERP, pelo DBAccess. Grava só nas coleções PlanoCorte*;
    /// pessoas e produtos são apenas consultados.
    /// </summary>
    public class MongoStore : IOficinaStore
    {
        private const string IdDoAjuste = "000000000000000000000001";

        /// <summary>A tela de trabalhos mostra os mais recentes.</summary>
        private const int MaximoDeTrabalhosNaTela = 200;

        /// <summary>A prateleira mostra, por perfil, as pontas maiores primeiro.</summary>
        private const int MaximoDePontasNaTela = 500;

        /// <summary>Pontas que entram no cálculo de um plano, das mais antigas para as mais novas.</summary>
        private const int MaximoDePontasNoPlano = 500;

        private const int MaximoNaBusca = 20;
        private const int MaximoDeProdutosPorNome = 200;

        private static readonly FilterDefinitionBuilder<PlanoCorteSobra> Sobra = Builders<PlanoCorteSobra>.Filter;

        private readonly DBAccess _db;

        public MongoStore(DBAccess db) => _db = db;

        private IMongoCollection<T> Colecao<T>() where T : IEntity => _db.GetRepositoryFromType<T>().Collection;

        public IReadOnlyList<PlanoCorteTrabalho> Trabalhos() =>
            Colecao<PlanoCorteTrabalho>().Find(_ => true)
                .SortByDescending(t => t.CriadoEm)
                .Limit(MaximoDeTrabalhosNaTela)
                .ToList();

        public PlanoCorteTrabalho? Trabalho(string id) =>
            ObjectId.TryParse(id, out _)
                ? Colecao<PlanoCorteTrabalho>().Find(t => t.Id == id).FirstOrDefault()
                : null;

        public void Inserir(PlanoCorteTrabalho trabalho) => Colecao<PlanoCorteTrabalho>().InsertOne(trabalho);

        public bool Substituir(PlanoCorteTrabalho trabalho, int revisao) =>
            Colecao<PlanoCorteTrabalho>()
                .ReplaceOne(t => t.Id == trabalho.Id && t.Revisao == revisao, trabalho)
                .MatchedCount == 1;

        public bool Excluir(string id, int revisao) =>
            ObjectId.TryParse(id, out _)
            && Colecao<PlanoCorteTrabalho>().DeleteOne(t => t.Id == id && t.Revisao == revisao).DeletedCount == 1;

        // Só o nome e o plano dos trabalhos pedidos: é o que a prateleira mostra em cada ponta reservada.
        public IReadOnlyDictionary<string, string> DonosDasReservas(IReadOnlyCollection<string> planoIds)
        {
            var donos = new Dictionary<string, string>();
            if (planoIds.Count == 0) return donos;

            var filtro = Builders<PlanoCorteTrabalho>.Filter;
            var trabalhos = Colecao<PlanoCorteTrabalho>()
                .Find(filtro.Eq(t => t.CortadoEm, null) & filtro.In(t => t.PlanoId, planoIds))
                .Project(t => new { t.PlanoId, t.Nome })
                .Limit(planoIds.Count)
                .ToList();
            foreach (var t in trabalhos) donos[t.PlanoId] = t.Nome;
            return donos;
        }

        public IReadOnlyList<PlanoCorteSobra> Sobras() =>
            Colecao<PlanoCorteSobra>().Find(s => !s.Consumida)
                .SortBy(s => s.Perfil).ThenByDescending(s => s.ComprimentoMm)
                .Limit(MaximoDePontasNaTela)
                .ToList();

        public IReadOnlyList<PlanoCorteSobra> SobrasParaPlanejar(IReadOnlyCollection<string> perfis, string? planoAtual)
        {
            if (perfis.Count == 0) return Array.Empty<PlanoCorteSobra>();

            var dono = planoAtual == null
                ? Sobra.Eq(s => s.Reserva, null)
                : Sobra.Eq(s => s.Reserva, null) | Sobra.Eq(s => s.Reserva, planoAtual);
            return Colecao<PlanoCorteSobra>()
                .Find(Sobra.Ne(s => s.Consumida, true) & Sobra.In(s => s.Perfil, perfis) & dono)
                .SortBy(s => s.CriadaEm)
                .Limit(MaximoDePontasNoPlano)
                .ToList();
        }

        // A condição vai junto na gravação: duas pessoas nunca ficam com a mesma ponta.
        public int TrocarReservas(IReadOnlyCollection<string> ids, string? de, string? para)
        {
            if (ids.Count == 0) return 0;
            return (int)Colecao<PlanoCorteSobra>()
                .UpdateMany(
                    Sobra.In(s => s.Id, ids) & Sobra.Ne(s => s.Consumida, true) & Sobra.Eq(s => s.Reserva, de),
                    Builders<PlanoCorteSobra>.Update.Set(s => s.Reserva, para))
                .ModifiedCount;
        }

        public void LiberarReservas(string planoId) =>
            Colecao<PlanoCorteSobra>().UpdateMany(
                Sobra.Ne(s => s.Consumida, true) & Sobra.Eq(s => s.Reserva, planoId),
                Builders<PlanoCorteSobra>.Update.Set(s => s.Reserva, null));

        public void Consumir(IReadOnlyCollection<string> ids)
        {
            if (ids.Count == 0) return;
            Colecao<PlanoCorteSobra>().UpdateMany(
                Sobra.In(s => s.Id, ids),
                Builders<PlanoCorteSobra>.Update.Set(s => s.Consumida, true));
        }

        public void Acrescentar(IReadOnlyCollection<PlanoCorteSobra> sobras)
        {
            if (sobras.Count == 0) return;
            try
            {
                // Sem ordem: uma ponta que já existe não impede a gravação das outras.
                Colecao<PlanoCorteSobra>().InsertMany(sobras, new InsertManyOptions { IsOrdered = false });
            }
            catch (MongoBulkWriteException<PlanoCorteSobra> e)
                when (e.WriteErrors.All(erro => erro.Category == ServerErrorCategory.DuplicateKey))
            {
                // O Id da ponta sai do trabalho e da barra. Id repetido quer dizer que o "Cortei" foi enviado
                // duas vezes e a ponta já está guardada: não há o que fazer. Qualquer outro erro segue adiante.
            }
        }

        public int MinimoMm
        {
            get => Colecao<PlanoCorteAjuste>().Find(a => a.Id == IdDoAjuste).FirstOrDefault()?.MinimoMm ?? 500;
            set => Colecao<PlanoCorteAjuste>().ReplaceOne(
                a => a.Id == IdDoAjuste,
                new PlanoCorteAjuste { Id = IdDoAjuste, MinimoMm = value },
                new ReplaceOptions { IsUpsert = true });
        }

        // O BuscaTexto limita o tamanho do texto digitado e trata os caracteres especiais.
        public IReadOnlyList<Cliente> BuscarClientes(string texto)
        {
            var filtro = Builders<DtoPessoa>.Filter.Eq(p => p.Cliente, true)
                & BuscaTexto.Filtro<DtoPessoa>(texto, p => p.NomeFantasia, p => p.RazaoSocial);
            return _db._repositoryPessoa.Collection.Find(filtro)
                .SortBy(p => p.NomeFantasia)
                .Limit(MaximoNaBusca)
                .Project(p => new { p.Id, p.NomeFantasia, p.RazaoSocial })
                .ToList()
                .Select(p => new Cliente(p.Id, Nome(p.NomeFantasia, p.RazaoSocial)))
                .ToList();
        }

        public Cliente? Cliente(string id)
        {
            if (!ObjectId.TryParse(id, out _)) return null;
            var p = _db._repositoryPessoa.Collection.Find(x => x.Id == id && x.Cliente)
                .Project(x => new { x.Id, x.NomeFantasia, x.RazaoSocial })
                .FirstOrDefault();
            return p == null ? null : new Cliente(p.Id, Nome(p.NomeFantasia, p.RazaoSocial));
        }

        private static string Nome(string fantasia, string razao) =>
            string.IsNullOrWhiteSpace(fantasia) ? razao ?? "" : fantasia;

        public IReadOnlyList<Produto> BuscarProdutos(string texto) =>
            Produtos(BuscaTexto.Filtro<DtoProduto>(texto, p => p.Nome), MaximoNaBusca);

        public IReadOnlyList<Produto> Produtos(IReadOnlyCollection<string> ids)
        {
            var validos = ids.Where(id => ObjectId.TryParse(id, out _)).Distinct().ToArray();
            return validos.Length == 0
                ? Array.Empty<Produto>()
                : Produtos(Builders<DtoProduto>.Filter.In(p => p.Id, validos), validos.Length);
        }

        // Uma consulta só para todos os nomes. Cada nome é procurado inteiro, sem valer como expressão regular.
        public IReadOnlyList<Produto> ProdutosComNome(IReadOnlyCollection<string> nomes)
        {
            if (nomes.Count == 0) return Array.Empty<Produto>();

            var filtro = Builders<DtoProduto>.Filter;
            return Produtos(
                filtro.Or(nomes.Select(nome =>
                    filtro.Regex(p => p.Nome, new BsonRegularExpression("^" + Regex.Escape(nome) + "$", "i")))),
                MaximoDeProdutosPorNome);
        }

        /// <summary>O preço da barra é o preço de custo do cadastro.</summary>
        private IReadOnlyList<Produto> Produtos(FilterDefinition<DtoProduto> filtro, int maximo) =>
            _db._repositoryProduto.Collection.Find(filtro)
                .SortBy(p => p.Nome)
                .Limit(maximo)
                .Project(p => new { p.Id, p.Nome, p.PrecoCusto, p.EstoqueUnidade })
                .ToList()
                .Select(p => new Produto(p.Id, p.Nome, (decimal)p.PrecoCusto, p.EstoqueUnidade ?? ""))
                .ToList();
    }
}
