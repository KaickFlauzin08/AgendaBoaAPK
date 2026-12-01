using System.Collections.ObjectModel;
using System.Globalization;
using AgendaBoaAPK.Models;
using AgendaBoaAPK.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgendaBoaAPK.ViewModels;

public partial class CriarPedidoViewModel : ObservableObject
{
    private readonly LocalDataService _service;
    private readonly List<decimal> _valoresItens = new();

    private string _numeroPedido = $"Pedido n. 001-{DateTime.Now.Year}";
    private string _dataEmissao = DateTime.Now.ToString("dd/MM/yyyy");
    private string _referencia = string.Empty;

    private ClienteItem? _clienteSelecionado;
    private string _textoCliente = "Selecione ou adicione um cliente";

    private bool _temCompromisso;
    private DateTime _dataCompromisso = DateTime.Today;
    private TimeSpan _horaCompromisso = DateTime.Now.TimeOfDay;

    private string _descontoTexto = string.Empty;
    private string _taxaEntregaTexto = string.Empty;
    private string _outrasTaxasTexto = string.Empty;
    private string _totalFormatado = "R$ 0,00";

    private string _condicoesPagamento = string.Empty;
    private string _meioPagamento = "Boleto, transferência bancária, dinheiro, cheque, cartão, Pix";
    private string _garantia = string.Empty;
    private string _anotacoes = string.Empty;
    private string? _caminhoFoto;

    public string NumeroPedido
    {
        get => _numeroPedido;
        set => SetProperty(ref _numeroPedido, value);
    }

    public string DataEmissao
    {
        get => _dataEmissao;
        set => SetProperty(ref _dataEmissao, value);
    }

    public string Referencia
    {
        get => _referencia;
        set => SetProperty(ref _referencia, value);
    }

    public ClienteItem? ClienteSelecionado
    {
        get => _clienteSelecionado;
        set
        {
            if (SetProperty(ref _clienteSelecionado, value))
                TextoCliente = value is null ? "Selecione ou adicione um cliente" : value.Nome;
        }
    }

    public string TextoCliente
    {
        get => _textoCliente;
        set => SetProperty(ref _textoCliente, value);
    }

    public bool TemCompromisso
    {
        get => _temCompromisso;
        set => SetProperty(ref _temCompromisso, value);
    }

    public DateTime DataCompromisso
    {
        get => _dataCompromisso;
        set => SetProperty(ref _dataCompromisso, value);
    }

    public TimeSpan HoraCompromisso
    {
        get => _horaCompromisso;
        set => SetProperty(ref _horaCompromisso, value);
    }

    public string DescontoTexto
    {
        get => _descontoTexto;
        set
        {
            if (SetProperty(ref _descontoTexto, value))
                RecalcularTotal();
        }
    }

    public string TaxaEntregaTexto
    {
        get => _taxaEntregaTexto;
        set
        {
            if (SetProperty(ref _taxaEntregaTexto, value))
                RecalcularTotal();
        }
    }

    public string OutrasTaxasTexto
    {
        get => _outrasTaxasTexto;
        set
        {
            if (SetProperty(ref _outrasTaxasTexto, value))
                RecalcularTotal();
        }
    }

    public string TotalFormatado
    {
        get => _totalFormatado;
        set => SetProperty(ref _totalFormatado, value);
    }

    public string CondicoesPagamento
    {
        get => _condicoesPagamento;
        set => SetProperty(ref _condicoesPagamento, value);
    }

    public string MeioPagamento
    {
        get => _meioPagamento;
        set => SetProperty(ref _meioPagamento, value);
    }

    public string Garantia
    {
        get => _garantia;
        set => SetProperty(ref _garantia, value);
    }

    public string Anotacoes
    {
        get => _anotacoes;
        set => SetProperty(ref _anotacoes, value);
    }

    public string? CaminhoFoto
    {
        get => _caminhoFoto;
        set => SetProperty(ref _caminhoFoto, value);
    }

    public ObservableCollection<string> ItensResumo { get; } = new();

    public CriarPedidoViewModel(LocalDataService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
    }

    public void AdicionarItem(string nome, decimal valor)
    {
        _valoresItens.Add(valor);
        ItensResumo.Add($"{nome} — R$ {valor:F2}");
        RecalcularTotal();
    }

    public decimal CalcularTotal()
    {
        var subtotal = _valoresItens.Sum();
        TryParseDecimal(DescontoTexto, out var desconto);
        TryParseDecimal(TaxaEntregaTexto, out var entrega);
        TryParseDecimal(OutrasTaxasTexto, out var outras);

        var total = subtotal - desconto + entrega + outras;
        return total < 0 ? 0 : total;
    }

    public void RecalcularTotal()
    {
        TotalFormatado = $"R$ {CalcularTotal():F2}";
    }

    [RelayCommand]
    private async Task SalvarAsync()
    {
        var total = CalcularTotal();
        var descricao = ItensResumo.Count > 0
            ? string.Join(", ", ItensResumo)
            : (string.IsNullOrWhiteSpace(Referencia) ? NumeroPedido : Referencia.Trim());

        await _service.SalvarRecebimentoAsync(
            ClienteSelecionado?.Id,
            descricao,
            total,
            DateTime.Now,
            MeioPagamento,
            "A receber");

        await Shell.Current.GoToAsync("..");
    }

    private static bool TryParseDecimal(string? texto, out decimal valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto)) return false;
        var limpo = texto.Trim().Replace("R$", "").Trim().Replace(",", ".");
        return decimal.TryParse(limpo, NumberStyles.Any, CultureInfo.InvariantCulture, out valor);
    }
}