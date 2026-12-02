using System.Globalization;

namespace AgendaBoaAPK.Models;

// Cores do documento. A prévia da tela e o PDF usam exatamente as mesmas.
// Para mudar o visual inteiro, troque só a cor "Principal" (formato #RRGGBB).
public static class DocTema
{
    public const string Principal = "#4A3B8C";   // cor da marca (faixa do título, totais, detalhes)
    public const string Claro = "#F0EDF9";       // fundo suave (títulos de coluna, caixas)
    public const string Zebra = "#F8F7FC";       // linhas alternadas das tabelas
    public const string Linha = "#E3E0EF";       // filetes finos
    public const string Texto = "#1F1D2B";       // texto principal
    public const string Suave = "#6E6B80";       // texto secundário (rótulos, detalhes)
    public const string Branco = "#FFFFFF";
}

// Uma linha de serviço ou de peça dentro do documento
public class DocItem
{
    public string Descricao { get; set; } = "";
    public string Detalhe { get; set; } = "";      // texto pequeno embaixo do nome
    public string Unidade { get; set; } = "";      // só peças
    public decimal PrecoUnitario { get; set; }     // só peças
    public string Medida { get; set; } = "";       // só peças
    public string Quantidade { get; set; } = "";   // só peças
    public decimal Preco { get; set; }
}

// Tudo que aparece na folha do documento (prévia na tela e PDF usam o mesmo modelo)
public class DocumentoModel
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public string Tipo { get; set; } = "Pedido";           // ex.: "Proposta comercial"
    public string Codigo { get; set; } = "001-2026";       // ex.: "001-2026"
    public string Email { get; set; } = "";               // não aparece mais no documento (mantido para não quebrar quem preenche)
    public byte[]? Logo { get; set; }                      // bytes do PNG/JPG da logo (carregados de Resources/Raw)
    public string Data { get; set; } = DateTime.Now.ToString("dd/MM/yyyy");
    public List<DocItem> Servicos { get; set; } = new();
    public List<DocItem> Pecas { get; set; } = new();
    public decimal TotalServicos { get; set; }
    public decimal TotalPecas { get; set; }
    public decimal Total { get; set; }
    public string MeiosPagamento { get; set; } = "";

    // ---- campos usados só quando o documento é um RECIBO (EhRecibo = true)
    public bool EhRecibo { get; set; }
    public string Declaracao { get; set; } = "";       // "Declaro que recebi de ... o valor de ... em ..."
    public string ReferenteA { get; set; } = "";
    public string InfoAdicionais { get; set; } = "";

    public string Titulo => $"{Tipo} {Codigo}".Trim();

    // nome do arquivo PDF (sem acentos nem espaços)
    public string NomeArquivo
    {
        get
        {
            var baseNome = $"{Tipo}-{Codigo}".ToLowerInvariant();
            var normal = baseNome.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder();
            foreach (var c in normal)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(char.IsLetterOrDigit(c) || c == '-' ? c : '-');
            }
            return sb.ToString().Trim('-') + ".pdf";
        }
    }

    public static string Moeda(decimal v) => string.Format(PtBr, "R$ {0:N2}", v);

    // Monta o modelo de um recibo. A prévia (DocumentoPage) e o PDF (DocumentoPdf) usam este mesmo modelo.
    // "id" é o identificador do recebimento: as 6 primeiras letras/números viram o "Nº" do recibo (vazio = sem número).
    public static DocumentoModel NovoRecibo(
        string cliente,
        decimal valor,
        DateTime data,
        string meioPagamento,
        string referenteA = "",
        string infoAdicionais = "",
        string id = "")
    {
        cliente = string.IsNullOrWhiteSpace(cliente) ? "Cliente" : cliente.Trim();
        if (data == default) data = DateTime.Today;
        var dataTexto = data.ToString("dd/MM/yyyy", PtBr);
        var meio = string.IsNullOrWhiteSpace(meioPagamento) ? "Dinheiro" : meioPagamento.Trim();
        if (!meio.EndsWith(".", StringComparison.Ordinal)) meio += ".";

        return new DocumentoModel
        {
            EhRecibo = true,
            Tipo = "Recibo",
            Codigo = CodigoDoId(id),
            Data = dataTexto,
            Declaracao = $"Declaro que recebi de {cliente} o valor de {Moeda(valor)} em {dataTexto}.",
            MeiosPagamento = meio,
            ReferenteA = (referenteA ?? "").Trim(),
            InfoAdicionais = (infoAdicionais ?? "").Trim(),
            Total = valor
        };
    }

    private static string CodigoDoId(string? id)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var c in id ?? "")
        {
            if (!char.IsLetterOrDigit(c)) continue;
            sb.Append(char.ToUpperInvariant(c));
            if (sb.Length == 6) break;
        }
        return sb.ToString();
    }
}
