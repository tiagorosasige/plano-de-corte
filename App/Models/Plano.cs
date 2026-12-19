namespace App.Models
{
    public record Pedaco(string Nome, int ComprimentoMm, int InicioMm);

    /// <summary>Uma ponta que o cálculo pode usar.</summary>
    public record SobraGuardada(string Id, string Perfil, int ComprimentoMm);

    /// <summary>
    /// Barras cortadas exatamente do mesmo jeito. BarraMm é o comprimento antes do corte:
    /// a barra nova inteira ou a ponta tirada da prateleira.
    /// </summary>
    public record GrupoBarras(
        int Vezes,
        Pedaco[] Pedacos,
        int DiscoMm,
        int SobraMm,
        int BarraMm,
        bool DaPrateleira,
        string[] SobraIds);

    /// <summary>Barras conta só as novas.</summary>
    public record PlanoPerfil(
        string Perfil,
        int Barras,
        int BarrasNaOrdem,
        int SobrasUsadas,
        int SobraMm,
        int MaterialMm,
        bool MinimoComprovado,
        GrupoBarras[] Grupos);

    /// <summary>O que a tela recebe de cada trabalho. Datas já vêm no horário de Brasília.</summary>
    public record TrabalhoCalculado(
        string Id,
        string Nome,
        string Cliente,
        string Tipo,
        string Medida,
        int BarraMm,
        int DiscoMm,
        int MinimoMm,
        string PlanoId,
        bool Iniciado,
        bool Cortado,
        string SalvoEm,
        string? CortadoEm,
        PlanoPerfil[] Perfis,
        int Barras,
        int SobrasUsadas,
        int SobraMm,
        int MaterialMm,
        int EconomiaBarras,
        int EconomiaMm,
        decimal EconomiaReais,
        string[] PerfisSemPreco);

    public record TelaTrabalhos(TrabalhoCalculado[] Trabalhos);

    public record PontaNaTela(string Id, int ComprimentoMm, string Origem, string GuardadaEm, string? ReservadaPara);

    public record PerfilNaPrateleira(string Perfil, PontaNaTela[] Pontas);

    public record TelaSobras(int MinimoMm, int BarraMm, PerfilNaPrateleira[] Perfis);

    // O que a tela de montar envia.
    public record NovoTrabalho(
        string Nome,
        string ClienteId,
        string Tipo,
        string Medida,
        Peca[] Pecas,
        Dictionary<string, string>? Produtos);
}
