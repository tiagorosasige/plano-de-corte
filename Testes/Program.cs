using App.Models;
using App.Services;

// As medidas são repetidas aqui de propósito: se alguém mudar no app, o teste acusa.
const int Barra = 6000;
const int Disco = 3;
const string Perfil = "Metalon 30×20";

var falharam = 0;
var total = 0;

void Teste(string nome, Action corpo)
{
    total++;
    try
    {
        corpo();
        Console.WriteLine($"OK     {nome}");
    }
    catch (Exception e)
    {
        falharam++;
        Console.WriteLine($"FALHOU {nome}: {e.Message}");
    }
}

static void Exigir(bool condicao, string mensagem)
{
    if (!condicao) throw new Exception(mensagem);
}

// ---------- Listas sorteadas, sempre as mesmas a cada execução ----------

var sorte = new Random(2026);
var casos = Enumerable.Range(0, 3000).Select(caso =>
{
    var pecas = Enumerable.Range(0, sorte.Next(1, 8))
        .Select(i => new Peca(
            "peça " + i,
            sorte.Next(3) == 0 ? "Cantoneira" : Perfil,
            sorte.Next(50, Barra + 1),
            sorte.Next(1, 10)))
        .ToArray();
    // Metade dos casos tem prateleira.
    var pontas = caso % 2 == 0
        ? Array.Empty<SobraGuardada>()
        : Enumerable.Range(0, sorte.Next(1, 8))
            .Select(i => new SobraGuardada($"s{i}", sorte.Next(3) == 0 ? "Cantoneira" : Perfil, sorte.Next(100, Barra)))
            .ToArray();
    return (Pecas: pecas, Pontas: pontas, Plano: Otimizador.Calcular(pecas, pontas));
}).ToArray();

/* Corta na ordem da lista, contando as barras novas. Escrito à parte do app. */
static int NaOrdemDaLista(IEnumerable<Peca> pecas)
{
    var barras = 0;
    var livre = -1;
    foreach (var peca in pecas)
        for (var i = 0; i < peca.Quantidade; i++)
        {
            if (peca.ComprimentoMm > livre)
            {
                barras++;
                livre = Barra;
            }
            livre -= peca.ComprimentoMm + Disco;
        }
    return barras;
}

Teste("todas as peças aparecem no plano uma única vez", () =>
{
    foreach (var (pecas, _, plano) in casos)
    {
        var pedidas = pecas
            .SelectMany(p => Enumerable.Repeat($"{p.Perfil}|{p.Nome}|{p.ComprimentoMm}", p.Quantidade));
        var cortadas = plano.SelectMany(p => p.Grupos.SelectMany(g => Enumerable.Range(0, g.Vezes)
            .SelectMany(_ => g.Pedacos.Select(c => $"{p.Perfil}|{c.Nome}|{c.ComprimentoMm}"))));
        Exigir(pedidas.OrderBy(x => x).SequenceEqual(cortadas.OrderBy(x => x)), "lista e plano diferem");
    }
});

Teste("nenhuma barra ou ponta passa do tamanho", () =>
{
    foreach (var (_, pontas, plano) in casos)
        foreach (var perfil in plano)
            foreach (var g in perfil.Grupos)
            {
                Exigir(g.Pedacos.All(c => c.InicioMm >= 0 && c.InicioMm + c.ComprimentoMm <= g.BarraMm), "pedaço passa do fim");
                Exigir(g.DaPrateleira || g.BarraMm == Barra, "barra nova com tamanho errado");
                Exigir(g.SobraIds.All(id => pontas.Single(s => s.Id == id).ComprimentoMm == g.BarraMm), "ponta com tamanho errado");
                Exigir(g.Pedacos.Sum(c => c.ComprimentoMm) + g.DiscoMm + g.SobraMm == g.BarraMm, "a conta da barra não fecha");
            }
});

Teste("o disco consome 3 mm entre um pedaço e outro", () =>
{
    foreach (var (_, _, plano) in casos)
        foreach (var g in plano.SelectMany(p => p.Grupos))
            for (var i = 1; i < g.Pedacos.Length; i++)
                Exigir(g.Pedacos[i].InicioMm == g.Pedacos[i - 1].InicioMm + g.Pedacos[i - 1].ComprimentoMm + Disco, "posição sem o disco");

    static int Barras(params int[] medidas) =>
        Otimizador.Calcular(medidas.Select((m, i) => new Peca("p" + i, Perfil, m, 1)))[0].Barras;

    Exigir(Barras(2998, 2999) == 1, "2998 + disco + 2999 cabe em uma barra");
    Exigir(Barras(2999, 2999) == 2, "2999 + disco + 2999 não cabe em uma barra");
    Exigir(Barras(1998, 1998, 1998) == 1, "três de 1998 cabem");
    Exigir(Barras(2000, 2000, 2000) == 2, "três de 2000 não cabem, por causa do disco");
    Exigir(Barras(Barra) == 1, "peça do tamanho da barra não precisa de corte");
});

Teste("peça maior que a barra é recusada e nada é gravado", () =>
{
    foreach (var medida in new[] { Barra + 1, 12000, 0, -5 })
    {
        var recusou = false;
        try
        {
            Otimizador.Calcular(new[] { new Peca("viga", Perfil, medida, 1) });
        }
        catch (ArgumentException)
        {
            recusou = true;
        }
        Exigir(recusou, $"o cálculo aceitou {medida} mm");

        var banco = new MemoriaStore();
        var (id, erro) = new Oficina(banco).Salvar(Novo("x", new Peca("viga", Perfil, medida, 1)));
        Exigir(id == null && erro != null && banco.Trabalhos().Count == 0, $"gravou trabalho com {medida} mm");
    }
});

Teste("a mesma sobra não entra em dois trabalhos salvos em sequência", () =>
{
    var banco = Prateleira(1);
    var oficina = new Oficina(banco);
    oficina.Salvar(Novo("a", new Peca("barra", Perfil, 900, 1)));
    oficina.Salvar(Novo("b", new Peca("barra", Perfil, 900, 1)));
    Exigir(Usadas(oficina).Length == 1, "a única ponta devia estar em um só trabalho");
});

Teste("a mesma sobra não entra em dois trabalhos quando outra pessoa a pega no meio do cálculo", () =>
{
    var banco = Prateleira(1);
    var atravessado = new Atravessado(banco);
    var oficina = new Oficina(atravessado);
    // Entre a leitura da prateleira e a reserva, um segundo trabalho é salvo e leva a ponta.
    atravessado.AntesDeReservar = () => new Oficina(banco).Salvar(Novo("rápido", new Peca("barra", Perfil, 900, 1)));
    oficina.Salvar(Novo("lento", new Peca("barra", Perfil, 900, 1)));

    var trabalhos = oficina.Trabalhos().Trabalhos;
    Exigir(trabalhos.Length == 2, "os dois deviam ter sido salvos");
    Exigir(Usadas(oficina).Length == 1, "a ponta entrou em dois trabalhos");
    Exigir(trabalhos.Single(t => t.Nome == "lento").SobrasUsadas == 0, "o segundo devia usar barra nova");
});

Teste("a mesma sobra não entra em dois trabalhos com muita gente salvando e recalculando", () =>
{
    for (var rodada = 0; rodada < 30; rodada++)
    {
        var banco = Prateleira(40);
        var oficina = new Oficina(banco);
        Parallel.For(0, 24, new ParallelOptions { MaxDegreeOfParallelism = 12 }, i =>
        {
            var (id, erro) = oficina.Salvar(Novo("t" + i, new Peca("barra", Perfil, 900, 25)));
            Exigir(erro == null, erro ?? "");
            if (i % 3 == 0) oficina.Recalcular(id!);
        });

        var usadas = Usadas(oficina);
        Exigir(usadas.Length == usadas.Distinct().Count(), $"rodada {rodada}: ponta repetida");
        var sobras = banco.Sobras();
        foreach (var t in oficina.Trabalhos().Trabalhos)
            Exigir(Ids(t).All(id => sobras.Single(s => s.Id == id).Reserva == t.PlanoId), "reserva de outro dono");
        Exigir(sobras.Count(s => s.Reserva != null) == usadas.Length, "ponta presa sem dono");
    }
});

Teste("o plano nunca gasta mais barras que a ordem da lista", () =>
{
    foreach (var (pecas, _, plano) in casos)
        foreach (var perfil in plano)
        {
            var ordem = NaOrdemDaLista(pecas.Where(p => p.Perfil == perfil.Perfil));
            Exigir(perfil.BarrasNaOrdem == ordem, $"a ordem da lista dá {ordem}, o app diz {perfil.BarrasNaOrdem}");
            Exigir(perfil.Barras <= ordem, $"plano com {perfil.Barras} barras, ordem com {ordem}");
        }
});

Teste("excluir devolve as sobras para a prateleira", () =>
{
    var banco = Prateleira(3);
    var oficina = new Oficina(banco);
    var (id, _) = oficina.Salvar(Novo("a", new Peca("barra", Perfil, 900, 3)));
    Exigir(banco.Sobras().Any(s => s.Reserva != null), "o trabalho devia ter reservado pontas");

    Exigir(oficina.Excluir(id!), "não excluiu");
    Exigir(banco.Trabalhos().Count == 0, "o trabalho continua lá");
    Exigir(banco.Sobras().Count == 3 && banco.Sobras().All(s => s.Reserva == null), "ponta não voltou");
    Exigir(!oficina.Excluir(id!), "excluiu duas vezes");

    oficina.Salvar(Novo("b", new Peca("barra", Perfil, 900, 3)));
    Exigir(Usadas(oficina).Length > 0, "a ponta devolvida devia ser usada de novo");
});

Teste("trabalho que começou a ser cortado, ou já cortado, não é excluído", () =>
{
    var banco = Prateleira(1);
    var oficina = new Oficina(banco);
    oficina.Salvar(Novo("a", new Peca("barra", Perfil, 900, 1)));
    var t = oficina.Trabalhos().Trabalhos.Single();

    Exigir(oficina.Iniciar(t.Id, t.PlanoId), "não iniciou");
    Exigir(!oficina.Excluir(t.Id), "excluiu um trabalho em corte");
    Exigir(banco.Sobras().Single().Reserva == t.PlanoId, "soltou a ponta de um trabalho em corte");

    Exigir(oficina.Concluir(t.Id, t.PlanoId), "não concluiu");
    Exigir(!oficina.Excluir(t.Id), "excluiu um trabalho cortado");
});

Teste("o primeiro corte no meio da exclusão vence: nada é apagado", () =>
{
    var banco = Prateleira(1);
    var atravessado = new Atravessado(banco);
    var oficina = new Oficina(atravessado);
    oficina.Salvar(Novo("a", new Peca("barra", Perfil, 900, 1)));
    var t = oficina.Trabalhos().Trabalhos.Single();

    atravessado.AntesDeExcluir = () => new Oficina(banco).Iniciar(t.Id, t.PlanoId);
    Exigir(!oficina.Excluir(t.Id), "excluiu");
    Exigir(banco.Trabalhos().Count == 1 && banco.Sobras().Single().Reserva == t.PlanoId, "perdeu o trabalho ou a ponta");
});

Teste("excluir no meio de um recálculo não deixa ponta presa", () =>
{
    var banco = Prateleira(3);
    var atravessado = new Atravessado(banco);
    var oficina = new Oficina(atravessado);
    var (id, _) = oficina.Salvar(Novo("a", new Peca("barra", Perfil, 900, 3)));

    atravessado.AntesDeReservar = () => new Oficina(banco).Excluir(id!);
    Exigir(!oficina.Recalcular(id!), "recalculou um trabalho excluído");
    Exigir(banco.Trabalhos().Count == 0, "o trabalho voltou");
    Exigir(banco.Sobras().All(s => s.Reserva == null), "ficou ponta presa");
});

Console.WriteLine($"\n{total - falharam} de {total} testes passaram.");
return falharam == 0 ? 0 : 1;

// ---------- Apoio ----------

static NovoTrabalho Novo(string nome, params Peca[] pecas) => new(nome, "c1", "grade", "", pecas, null);

static MemoriaStore Prateleira(int pontas)
{
    var banco = new MemoriaStore();
    for (var i = 1; i <= pontas; i++)
        banco.Acrescentar(new[] { new PlanoCorteSobra { Id = "s" + i, Perfil = Perfil, ComprimentoMm = 1000 + i * 40 } });
    return banco;
}

static IEnumerable<string> Ids(TrabalhoCalculado t) =>
    t.Perfis.SelectMany(p => p.Grupos).SelectMany(g => g.SobraIds);

static string[] Usadas(Oficina oficina) => oficina.Trabalhos().Trabalhos.SelectMany(Ids).ToArray();

/* Armazenamento que deixa outra pessoa agir logo antes da primeira reserva. */
class Atravessado : IOficinaStore
{
    private readonly IOficinaStore _real;
    public Action? AntesDeReservar;

    public Action? AntesDeExcluir;

    public Atravessado(IOficinaStore real) => _real = real;

    public bool Excluir(string id, int revisao)
    {
        var outra = AntesDeExcluir;
        AntesDeExcluir = null;
        outra?.Invoke();
        return _real.Excluir(id, revisao);
    }

    public int TrocarReservas(IReadOnlyCollection<string> ids, string? de, string? para)
    {
        var outra = AntesDeReservar;
        AntesDeReservar = null;
        outra?.Invoke();
        return _real.TrocarReservas(ids, de, para);
    }

    public IReadOnlyList<PlanoCorteTrabalho> Trabalhos() => _real.Trabalhos();
    public PlanoCorteTrabalho? Trabalho(string id) => _real.Trabalho(id);
    public void Inserir(PlanoCorteTrabalho trabalho) => _real.Inserir(trabalho);
    public bool Substituir(PlanoCorteTrabalho trabalho, int revisao) => _real.Substituir(trabalho, revisao);
    public IReadOnlyList<PlanoCorteSobra> Sobras() => _real.Sobras();
    public void Consumir(IReadOnlyCollection<string> ids) => _real.Consumir(ids);
    public void Acrescentar(IReadOnlyCollection<PlanoCorteSobra> sobras) => _real.Acrescentar(sobras);
    public IReadOnlyList<PlanoCorteSobra> SobrasParaPlanejar(IReadOnlyCollection<string> perfis, string? planoAtual) =>
        _real.SobrasParaPlanejar(perfis, planoAtual);
    public IReadOnlyDictionary<string, string> DonosDasReservas(IReadOnlyCollection<string> planoIds) =>
        _real.DonosDasReservas(planoIds);
    public void LiberarReservas(string planoId) => _real.LiberarReservas(planoId);
    public int MinimoMm { get => _real.MinimoMm; set => _real.MinimoMm = value; }
    public IReadOnlyList<Cliente> BuscarClientes(string texto) => _real.BuscarClientes(texto);
    public Cliente? Cliente(string id) => _real.Cliente(id);
    public IReadOnlyList<Produto> BuscarProdutos(string texto) => _real.BuscarProdutos(texto);
    public IReadOnlyList<Produto> Produtos(IReadOnlyCollection<string> ids) => _real.Produtos(ids);
    public IReadOnlyList<Produto> ProdutosComNome(IReadOnlyCollection<string> nomes) => _real.ProdutosComNome(nomes);
}
