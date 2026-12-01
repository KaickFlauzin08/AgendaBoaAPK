using System.Collections.ObjectModel;
using System.Globalization;
using AgendaBoaAPK.Models;
using AgendaBoaAPK.Services;

namespace AgendaBoaAPK.Views;

public partial class CatalogoPecaPage : ContentPage
{
    private static readonly CultureInfo CulturaPtBr = new("pt-BR");

    public sealed class PecaCatalogoViewItem
    {
        public PecaCatalogoViewItem(PecaItem item)
        {
            Item = item;
        }

        public PecaItem Item { get; }
        public int Id => Item.Id;
        public string Nome => Item.Nome;
        public string Subtitulo => $"Estoque: {Item.Estoque.ToString("N2", CulturaPtBr)}";
        public string Unidade => string.IsNullOrWhiteSpace(Item.Unidade) ? "unidade" : Item.Unidade;
        public decimal Valor => Item.Valor;
        public decimal Estoque => Item.Estoque;

        public string RotuloPreco => Unidade.ToLowerInvariant() switch
        {
            "km²" => "Preço por quilômetro quadrado:",
            "m²" => "Preço por metro quadrado:",
            "un." or "unidade" or "unidades" => "Preço por unidade:",
            _ => $"Preço por {Unidade}:"
        };

        public string PrecoFormatado => $"R$ {Valor.ToString("N2", CulturaPtBr)}";
    }

    private readonly List<PecaItem> _todasPecas = new();
    private bool _ordenarPorNome;
    private LocalDataService? _service;

    public ObservableCollection<PecaCatalogoViewItem> PecasExibidas { get; } = new();

    public CatalogoPecaPage()
    {
        InitializeComponent();
        BindingContext = this;
    }

    public CatalogoPecaPage(LocalDataService service) : this()
    {
        _service = service;
    }

    private LocalDataService? ObterServico() =>
        _service ??= Handler?.MauiContext?.Services.GetService<LocalDataService>()
            ?? Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CarregarPecasAsync();
    }

    private async Task CarregarPecasAsync()
    {
        var servico = ObterServico();
        if (servico is not null)
        {
            var itens = await servico.GetPecasAsync();
            _todasPecas.Clear();
            _todasPecas.AddRange(itens);
        }

        AplicarFiltroEOrdem();
    }

    private void OnBuscarAlterado(object? sender, TextChangedEventArgs e) => AplicarFiltroEOrdem();

    private void OnOrdenar(object? sender, TappedEventArgs e)
    {
        _ordenarPorNome = !_ordenarPorNome;
        AplicarFiltroEOrdem();
    }

    private void AplicarFiltroEOrdem()
    {
        var termo = (this.FindByName("txtBuscar") as Entry)?.Text?.Trim() ?? string.Empty;

        var consulta = _todasPecas.Where(p =>
            string.IsNullOrWhiteSpace(termo)
            || p.Nome.Contains(termo, StringComparison.OrdinalIgnoreCase)
            || p.Unidade.Contains(termo, StringComparison.OrdinalIgnoreCase));

        consulta = _ordenarPorNome
            ? consulta.OrderBy(p => p.Nome, StringComparer.CurrentCultureIgnoreCase)
            : consulta.OrderByDescending(p => p.Id);

        var lista = consulta.Select(p => new PecaCatalogoViewItem(p)).ToList();

        PecasExibidas.Clear();
        foreach (var item in lista)
            PecasExibidas.Add(item);

        if (this.FindByName("lblVazio") is View vazio)
            vazio.IsVisible = PecasExibidas.Count == 0;
    }

    private async void OnModoEstoque(object? sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Modo estoque", "Toque em uma peça para ajustar o estoque.", "OK");
    }

    private async void OnItemClicado(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not PecaCatalogoViewItem item) return;

        var novaQtdTexto = await DisplayPromptAsync(
            item.Nome,
            $"Estoque atual: {item.Estoque.ToString("N2", CulturaPtBr)} ({item.Unidade}). Nova quantidade:",
            "Salvar",
            "Cancelar",
            initialValue: item.Estoque.ToString("0.##", CulturaPtBr),
            keyboard: Keyboard.Numeric);

        if (string.IsNullOrWhiteSpace(novaQtdTexto)) return;
        var limpo = novaQtdTexto.Trim().Replace(".", "").Replace(",", ".");
        if (!decimal.TryParse(limpo, NumberStyles.Any, CultureInfo.InvariantCulture, out var novaQtd)) return;

        var servico = ObterServico();
        if (servico is not null)
        {
            var (ok, erro) = await servico.AtualizarPecaAsync(item.Id, item.Nome, item.Unidade, item.Valor, novaQtd);
            if (!ok && !string.IsNullOrWhiteSpace(erro))
            {
                await DisplayAlertAsync("Estoque", erro, "OK");
                return;
            }

            await CarregarPecasAsync();
        }
    }

    private async void OnCadastrarPeca(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(nameof(PecasPedidoPage));
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Peças", $"Não foi possível abrir PecasPedidoPage: {ex.Message}", "OK");
        }
    }

    private async void OnAcaoTopo(object? sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Catálogo de Peça", "Toque em uma peça para ajustar o estoque ou em cadastrar peça para abrir as peças do pedido.", "OK");
    }

    private async void OnVoltar(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
}