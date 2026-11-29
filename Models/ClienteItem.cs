namespace AgendaBoaAPK.Models;

public class ClienteItem
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Origem { get; set; }          // Como conseguiu o cliente
    public bool PessoaJuridica { get; set; }     // false = pessoa física
    public string? Documento { get; set; }       // CPF ou CNPJ
    public string? Telefone { get; set; }
    public string? Email { get; set; }
    public string? Cep { get; set; }
    public string? Logradouro { get; set; }
    public string? Numero { get; set; }
    public string? Complemento { get; set; }
    public string? Bairro { get; set; }
    public string? Cidade { get; set; }
    public string? Estado { get; set; }
    public string? Aniversario { get; set; }     // dd/MM/aaaa
    public string? Anotacoes { get; set; }

    // Endereço em uma linha só (para listas)
    public string? Endereco
    {
        get
        {
            var partes = new[] { Logradouro, Numero, Complemento, Bairro, Cidade, Estado }
                .Where(p => !string.IsNullOrWhiteSpace(p));
            var txt = string.Join(", ", partes);
            return txt.Length == 0 ? null : txt;
        }
    }

    public bool TemTelefone => !string.IsNullOrWhiteSpace(Telefone);
    public string TelefoneExibicao => TemTelefone ? Telefone! : "Sem telefone";
    public string Inicial => string.IsNullOrWhiteSpace(Nome) ? "?" : Nome.Trim()[..1].ToUpperInvariant();
}
