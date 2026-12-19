namespace App.Models
{
    public record Peca(string Nome, string Perfil, int ComprimentoMm, int Quantidade);

    public record Trabalho(string Nome, string Tipo, string Medida, Peca[] Pecas);
}
