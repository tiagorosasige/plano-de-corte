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
        private readonly DBAccess _db;

        public MongoStore(DBAccess db) => _db = db;

        private IMongoCollection<T> Colecao<T>() where T : IEntity => _db.GetRepositoryFromType<T>().Collection;

        public IReadOnlyList<PlanoCorteTrabalho> Trabalhos() =>
            Colecao<PlanoCorteTrabalho>().Find(_ => true).SortByDescending(t => t.CriadoEm).Limit(200).ToList();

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

        public IReadOnlyList<PlanoCorteSobra> Sobras() =>
            Colecao<PlanoCorteSobra>().Find(s => !s.Consumida).ToList();

        // A condição vai junto na gravação: duas pessoas nunca ficam com a mesma ponta.
        public bool TrocarReserva(string id, string? de, string? para) =>
            Colecao<PlanoCorteSobra>()
                .UpdateOne(
                    s => s.Id == id && !s.Consumida && s.Reserva == de,
                    Builders<PlanoCorteSobra>.Update.Set(s => s.Reserva, para))
                .MatchedCount == 1;

        public void Consumir(IReadOnlyCollection<string> ids)
        {
            if (ids.Count == 0) return;
            Colecao<PlanoCorteSobra>().UpdateMany(
                Builders<PlanoCorteSobra>.Filter.In(s => s.Id, ids),
                Builders<PlanoCorteSobra>.Update.Set(s => s.Consumida, true));
        }

        public void Acrescentar(PlanoCorteSobra sobra)
        {
            try
            {
                Colecao<PlanoCorteSobra>().InsertOne(sobra);
            }
            catch (MongoWriteException e) when (e.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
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

        private static BsonRegularExpression Contendo(string texto) => new(Regex.Escape(texto), "i");

        public IReadOnlyList<Cliente> BuscarClientes(string texto)
        {
            var f = Builders<DtoPessoa>.Filter;
            var filtro = f.Eq(p => p.Cliente, true)
                & (f.Regex(p => p.NomeFantasia, Contendo(texto)) | f.Regex(p => p.RazaoSocial, Contendo(texto)));
            return _db._repositoryPessoa.Collection.Find(filtro)
                .SortBy(p => p.NomeFantasia)
                .Limit(20)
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
            Produtos(Builders<DtoProduto>.Filter.Regex(p => p.Nome, Contendo(texto)));

        public Produto? Produto(string id) =>
            ObjectId.TryParse(id, out _)
                ? Produtos(Builders<DtoProduto>.Filter.Eq(p => p.Id, id)).FirstOrDefault()
                : null;

        /// <summary>O preço da barra é o preço de custo do cadastro.</summary>
        private IReadOnlyList<Produto> Produtos(FilterDefinition<DtoProduto> filtro) =>
            _db._repositoryProduto.Collection.Find(filtro)
                .SortBy(p => p.Nome)
                .Limit(20)
                .Project(p => new { p.Id, p.Nome, p.PrecoCusto, p.EstoqueUnidade })
                .ToList()
                .Select(p => new Produto(p.Id, p.Nome, (decimal)p.PrecoCusto, p.EstoqueUnidade ?? ""))
                .ToList();
    }
}
