using System.Globalization;

namespace AgendaBoaAPK.Models;

public class PecaItem
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Unidade { get; set; } = "unidade";
    public decimal Valor { get; set; }
    public decimal Estoque { get; set; }

    public string ValorTexto => Valor.ToString("C", new CultureInfo("pt-BR"));
}
