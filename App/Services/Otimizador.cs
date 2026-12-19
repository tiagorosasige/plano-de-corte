using App.Models;

namespace App.Services
{
    /// <summary>
    /// Plano de corte, um perfil de cada vez. Compara três arranjos (ordem da lista,
    /// maiores primeiro e busca completa) e fica com o melhor. Como a ordem da lista
    /// é um dos candidatos, o resultado nunca é pior do que ela.
    /// </summary>
    public static class Otimizador
    {
        public const int BarraMm = 6000;
        public const int DiscoMm = 3;

        // Limites da busca completa, para a página não ficar presa em listas enormes.
        private const int MaximoDePecas = 1000;
        private const int MaximoDeEstados = 200_000;
        private const int MaximoDePassos = 3_000_000;

        private record Item(string Nome, int Mm);

        public static PlanoPerfil[] Calcular(
            IEnumerable<Peca> pecas,
            IReadOnlyCollection<SobraGuardada>? prateleira = null) =>
            pecas.GroupBy(p => p.Perfil)
                .Select(g => CalcularPerfil(
                    g.Key, g, (prateleira ?? Array.Empty<SobraGuardada>()).Where(s => s.Perfil == g.Key).ToArray()))
                .ToArray();

        private static PlanoPerfil CalcularPerfil(string perfil, IEnumerable<Peca> pecas, SobraGuardada[] pontas)
        {
            var itens = new List<Item>();
            foreach (var peca in pecas)
            {
                if (peca.ComprimentoMm <= 0 || peca.ComprimentoMm > BarraMm)
                    throw new ArgumentException($"A peça \"{peca.Nome}\" não cabe na barra.");
                itens.AddRange(Enumerable.Repeat(new Item(peca.Nome, peca.ComprimentoMm), peca.Quantidade));
            }

            var naOrdem = NaOrdemDaLista(itens).Count;

            // Primeiro a prateleira. Tenta começar pelas pontas menores e pelas maiores.
            var tentativas = new[] { pontas.OrderBy(p => p.ComprimentoMm), pontas.OrderByDescending(p => p.ComprimentoMm) }
                .Select(ordem =>
                {
                    var faltam = new List<Item>(itens);
                    var usadas = UsarPontas(faltam, ordem);
                    var (novas, completa) = MelhorArranjo(faltam);
                    return (Usadas: usadas, Novas: novas, Completa: completa, Faltam: faltam);
                })
                .ToArray();
            var escolha = tentativas
                .OrderBy(t => t.Novas.Count)
                .ThenByDescending(t => t.Novas.Sum(b => (long)Sobra(b) * Sobra(b)))
                .First();

            // Nenhum arranjo usa menos que o material somado dividido pela barra.
            var piso = (escolha.Faltam.Sum(i => (long)i.Mm + DiscoMm) + BarraMm + DiscoMm - 1) / (BarraMm + DiscoMm);
            // Com pontas em uso, a escolha delas não é testada de todas as formas.
            var comprovado = escolha.Novas.Count == 0
                || (escolha.Usadas.Count == 0 && (escolha.Completa || escolha.Novas.Count == piso));

            var barras = escolha.Usadas
                .Select(u => (u.Itens, Mm: u.Ponta.ComprimentoMm, Id: (string?)u.Ponta.Id))
                .Concat(escolha.Novas.Select(b => (Itens: b, Mm: BarraMm, Id: (string?)null)))
                .ToArray();
            var grupos = barras
                .GroupBy(b => $"{b.Id != null}|{b.Mm}|" + string.Join("|", b.Itens.Select(i => $"{i.Mm}:{i.Nome}")))
                .Select(g => Grupo(
                    g.First().Itens,
                    g.Count(),
                    g.First().Mm,
                    g.Where(b => b.Id != null).Select(b => b.Id!).ToArray()))
                .ToArray();

            return new PlanoPerfil(
                perfil,
                escolha.Novas.Count,
                naOrdem,
                escolha.Usadas.Count,
                barras.Sum(b => Sobra(b.Itens, b.Mm)),
                barras.Sum(b => b.Mm),
                comprovado,
                grupos);
        }

        private static (List<List<Item>> Barras, bool Completa) MelhorArranjo(List<Item> itens)
        {
            var candidatos = new List<List<List<Item>>> { MaioresPrimeiro(itens), NaOrdemDaLista(itens) };
            var completa = BuscaCompleta(itens);
            if (completa != null) candidatos.Insert(0, completa);

            // Menos barras; no empate, sobras mais juntas, que dão retalhos maiores.
            var melhor = candidatos
                .OrderBy(c => c.Count)
                .ThenByDescending(c => c.Sum(b => (long)Sobra(b) * Sobra(b)))
                .First();
            return (melhor, completa != null);
        }

        /// <summary>Enche cada ponta o máximo possível e tira da lista o que foi usado.</summary>
        private static List<(SobraGuardada Ponta, List<Item> Itens)> UsarPontas(
            List<Item> faltam,
            IEnumerable<SobraGuardada> pontas)
        {
            var usadas = new List<(SobraGuardada, List<Item>)>();
            foreach (var ponta in pontas)
            {
                // Soma de subconjuntos: qual combinação de peças gasta mais desta ponta.
                var cabe = ponta.ComprimentoMm + DiscoMm;
                var ultima = new int[cabe + 1];
                Array.Fill(ultima, -1);
                for (var i = 0; i < faltam.Count; i++)
                {
                    var tamanho = faltam[i].Mm + DiscoMm;
                    for (var soma = cabe; soma >= tamanho; soma--)
                        if (ultima[soma] < 0 && (soma == tamanho || ultima[soma - tamanho] >= 0))
                            ultima[soma] = i;
                }

                var cheio = cabe;
                while (cheio > 0 && ultima[cheio] < 0) cheio--;
                if (cheio == 0) continue;

                var indices = new List<int>();
                for (var soma = cheio; soma > 0; soma -= faltam[ultima[soma]].Mm + DiscoMm)
                    indices.Add(ultima[soma]);

                var itens = indices.Select(i => faltam[i]).OrderByDescending(i => i.Mm).ToList();
                foreach (var i in indices.OrderByDescending(i => i)) faltam.RemoveAt(i);
                usadas.Add((ponta, itens));
            }
            return usadas;
        }

        private static int Sobra(List<Item> barra) => Sobra(barra, BarraMm);

        private static int Sobra(List<Item> barra, int comprimento) =>
            Math.Max(0, comprimento - barra.Sum(i => i.Mm + DiscoMm));

        private static bool Cabe(List<Item> barra, Item item) =>
            barra.Sum(i => i.Mm + DiscoMm) + item.Mm <= BarraMm;

        /// <summary>Como na bancada: corta na ordem e pega outra barra quando não cabe.</summary>
        private static List<List<Item>> NaOrdemDaLista(List<Item> itens)
        {
            var barras = new List<List<Item>>();
            foreach (var item in itens)
            {
                if (barras.Count == 0 || !Cabe(barras[^1], item)) barras.Add(new List<Item>());
                barras[^1].Add(item);
            }
            return barras;
        }

        private static List<List<Item>> MaioresPrimeiro(List<Item> itens)
        {
            var barras = new List<List<Item>>();
            foreach (var item in itens.OrderByDescending(i => i.Mm))
            {
                var barra = barras.Where(b => Cabe(b, item)).OrderBy(Sobra).FirstOrDefault();
                if (barra == null) barras.Add(barra = new List<Item>());
                barra.Add(item);
            }
            return barras;
        }

        /// <summary>
        /// Programação dinâmica sobre quantas peças de cada medida ainda faltam.
        /// Acha o menor número de barras. Devolve null se a lista passar dos limites.
        /// </summary>
        private static List<List<Item>>? BuscaCompleta(List<Item> itens)
        {
            if (itens.Count == 0 || itens.Count > MaximoDePecas) return null;

            var porMedida = itens.GroupBy(i => i.Mm).OrderByDescending(g => g.Key).ToArray();
            var n = porMedida.Length;
            // Cada peça ocupa a medida mais o disco; a barra ganha um disco, pois o
            // último pedaço pode terminar junto com ela.
            var tamanho = porMedida.Select(g => g.Key + DiscoMm).ToArray();
            var total = porMedida.Select(g => g.Count()).ToArray();

            var peso = new int[n];
            long estados = 1;
            for (var i = 0; i < n; i++)
            {
                peso[i] = (int)estados;
                estados *= total[i] + 1;
                if (estados > MaximoDeEstados) return null;
            }

            var memo = new (int Barras, long Juntas, int[] Padrao)?[estados];
            var falta = (int[])total.Clone();
            var passos = 0;

            (int Barras, long Juntas, int[] Padrao)? Resolver(int estado)
            {
                if (estado == 0) return (0, 0, Array.Empty<int>());
                if (memo[estado] != null) return memo[estado];

                var maior = Array.FindIndex(falta, q => q > 0);
                var padrao = new int[n];
                (int Barras, long Juntas, int[] Padrao)? melhor = null;
                falta[maior]--;
                padrao[maior]++;

                bool Encher(int i, int livre, int usado)
                {
                    if (++passos > MaximoDePassos) return false;
                    if (i < n)
                    {
                        for (var k = Math.Min(falta[i], livre / tamanho[i]); k >= 0; k--)
                        {
                            falta[i] -= k;
                            padrao[i] += k;
                            var segue = Encher(i + 1, livre - k * tamanho[i], usado + k * peso[i]);
                            falta[i] += k;
                            padrao[i] -= k;
                            if (!segue) return false;
                        }
                        return true;
                    }

                    // Só vale barra em que não cabe mais nada do que falta.
                    for (var j = 0; j < n; j++)
                        if (falta[j] > 0 && tamanho[j] <= livre) return true;

                    var resto = Resolver(estado - usado);
                    if (resto == null) return false;
                    long sobra = Math.Max(0, livre - DiscoMm);
                    var barras = resto.Value.Barras + 1;
                    var juntas = resto.Value.Juntas + sobra * sobra;
                    if (melhor == null || barras < melhor.Value.Barras
                        || (barras == melhor.Value.Barras && juntas > melhor.Value.Juntas))
                        melhor = (barras, juntas, (int[])padrao.Clone());
                    return true;
                }

                var terminou = Encher(maior, BarraMm + DiscoMm - tamanho[maior], peso[maior]);
                falta[maior]++;
                return terminou ? memo[estado] = melhor : null;
            }

            var atual = (int)estados - 1;
            if (Resolver(atual) == null) return null;

            var filas = porMedida.Select(g => new Queue<Item>(g)).ToArray();
            var plano = new List<List<Item>>();
            while (atual != 0)
            {
                var padrao = memo[atual]!.Value.Padrao;
                var barra = new List<Item>();
                for (var i = 0; i < n; i++)
                {
                    for (var k = 0; k < padrao[i]; k++) barra.Add(filas[i].Dequeue());
                    atual -= padrao[i] * peso[i];
                }
                plano.Add(barra);
            }
            return plano;
        }

        private static GrupoBarras Grupo(List<Item> barra, int vezes, int comprimento, string[] sobraIds)
        {
            var inicio = 0;
            var pedacos = barra.Select(i =>
            {
                var pedaco = new Pedaco(i.Nome, i.Mm, inicio);
                inicio += i.Mm + DiscoMm;
                return pedaco;
            }).ToArray();
            var sobra = Sobra(barra, comprimento);
            return new GrupoBarras(
                vezes,
                pedacos,
                comprimento - barra.Sum(i => i.Mm) - sobra,
                sobra,
                comprimento,
                sobraIds.Length > 0,
                sobraIds);
        }
    }
}
