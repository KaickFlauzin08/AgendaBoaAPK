using System.Diagnostics;
using System.Globalization;
using System.Text;
using AgendaBoaAPK.Models;

namespace AgendaBoaAPK.Views;

// Um recebimento que pode virar recibo (é o que aparece em cada linha da lista)
public sealed class ReciboOpcao
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public string Id { get; set; } = string.Empty;
    public string Cliente { get; set; } = "Cliente";
    public decimal Valor { get; set; }
    public DateTime Data { get; set; } = DateTime.Today;
    public string MeioPagamento { get; set; } = "Dinheiro";
    public string ReferenteA { get; set; } = string.Empty;
    public string InfoAdicionais { get; set; } = string.Empty;

    public string Inicial => string.IsNullOrWhiteSpace(Cliente) ? "?" : Cliente.Trim()[..1].ToUpperInvariant();
    public string ValorFormatado => string.Format(PtBr, "{0:C}", Valor);

    public string Detalhe
    {
        get
        {
            var texto = $"{Data.ToString("dd/MM/yyyy", PtBr)} • {(string.IsNullOrWhiteSpace(MeioPagamento) ? "Dinheiro" : MeioPagamento)}";
            if (!string.IsNullOrWhiteSpace(ReferenteA))
                texto += $" • {ReferenteA.Trim()}";
            return texto;
        }
    }
}

public partial class ReciboPage : ContentPage
{
    private readonly List<ReciboOpcao> _todas;
    private bool _abrindo;

    public ReciboPage() : this(Array.Empty<ReciboOpcao>())
    {
    }

    public ReciboPage(IEnumerable<ReciboOpcao> opcoes)
    {
        InitializeComponent();
        _todas = opcoes?.ToList() ?? new List<ReciboOpcao>();

        // tira o risquinho de baixo do campo de pesquisa no Android
        entPesquisa.HandlerChanged += (_, _) =>
        {
#if ANDROID
            if (entPesquisa.Handler?.PlatformView is global::Android.Widget.EditText campo)
                campo.Background = null;
#endif
        };

        AplicarFiltro();
    }

    // ---------------- pesquisa ----------------

    private void OnPesquisaAlterada(object? sender, TextChangedEventArgs e) => AplicarFiltro();

    private void OnLimparPesquisa(object? sender, TappedEventArgs e)
    {
        entPesquisa.Text = string.Empty;
        entPesquisa.Focus();
    }

    // Esconde o teclado quando começa a rolar a lista
    private void OnListaRolada(object? sender, ItemsViewScrolledEventArgs e)
    {
        if (entPesquisa.IsFocused)
            entPesquisa.Unfocus();
    }

    // Tira acentos e maiúsculas: "José" é encontrado ao digitar "jose"
    private static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;

        var decomposto = texto.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in decomposto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString().ToLowerInvariant();
    }

    private void AplicarFiltro()
    {
        var digitado = entPesquisa.Text ?? string.Empty;
        var termo = Normalizar(digitado);
        var temBusca = termo.Length > 0;

        var lista = temBusca
            ? _todas.Where(o => Normalizar(o.Cliente).Contains(termo)).ToList()
            : _todas;

        cvRecibos.ItemsSource = lista;
        cvRecibos.IsVisible = lista.Count > 0;
        layoutVazio.IsVisible = lista.Count == 0;
        btnLimpar.IsVisible = digitado.Length > 0;
        areaPesquisa.IsVisible = _todas.Count > 0;

        var plural = _todas.Count == 1 ? "recebimento" : "recebimentos";
        lblContagem.Text = temBusca
            ? $"{lista.Count} de {_todas.Count} {plural}"
            : $"{_todas.Count} {plural}";

        if (_todas.Count == 0)
        {
            lblTituloVazio.Text = "Nenhum recibo para emitir";
            lblSubtituloVazio.Text = "Salve um recebimento com status Recebido e ele aparece aqui.";
        }
        else if (lista.Count == 0)
        {
            lblTituloVazio.Text = "Nenhum resultado";
            lblSubtituloVazio.Text = $"Não achei ninguém com “{digitado.Trim()}”.";
        }
    }

    // ---------------- ações ----------------

    private async void OnItemTapped(object? sender, TappedEventArgs e)
    {
        if (_abrindo || e.Parameter is not ReciboOpcao opcao)
            return;

        _abrindo = true;
        try
        {
            if (entPesquisa.IsFocused)
                entPesquisa.Unfocus();

            var modelo = DocumentoModel.NovoRecibo(
                opcao.Cliente,
                opcao.Valor,
                opcao.Data,
                opcao.MeioPagamento,
                opcao.ReferenteA,
                opcao.InfoAdicionais,
                opcao.Id);

            // esta tela foi aberta como modal: fecha antes de abrir o documento
            if (Navigation.ModalStack.Count > 0)
                await Navigation.PopModalAsync();

            // garante que a rota existe (se você já registrou no AppShell, o erro é ignorado)
            try { Routing.RegisterRoute("documento", typeof(DocumentoPage)); }
            catch (ArgumentException) { }

            await Shell.Current.GoToAsync("documento", new Dictionary<string, object>
            {
                ["Documento"] = modelo
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao abrir o recibo: {ex.Message}");
            if (Shell.Current is not null)
                await Shell.Current.DisplayAlertAsync("Erro", $"Não foi possível abrir o recibo: {ex.Message}", "OK");
        }
        finally
        {
            _abrindo = false;
        }
    }

    private async void OnVoltarClicked(object? sender, TappedEventArgs e)
    {
        try
        {
            if (Navigation.ModalStack.Count > 0)
                await Navigation.PopModalAsync();
            else if (Navigation.NavigationStack.Count > 1)
                await Navigation.PopAsync();
            else
                await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao voltar da tela de emitir recibo: {ex.Message}");
        }
    }
}
