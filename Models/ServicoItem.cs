using System.Globalization;

namespace AgendaBoaAPK.Models;

public class ServicoItem
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public decimal Valor { get; set; }
    public string? Descricao { get; set; }

    public string ValorTexto => Valor.ToString("C", new CultureInfo("pt-BR"));
}
