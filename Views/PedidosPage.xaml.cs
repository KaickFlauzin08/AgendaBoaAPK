using AgendaBoaAPK.Models;
using AgendaBoaAPK.Services;

namespace AgendaBoaAPK.Views;

public partial class PedidosPage : ContentPage
{
    private LocalDataService? _service;
    private List<PedidoItem> _todosPedidos = new();

    public PedidosPage()
    {
        InitializeComponent();
    }

    public PedidosPage(LocalDataService service) : this()
    {
        _service = service;
    }

    private LocalDataService? ObterServico() =>
        _service ??= Handler?.MauiContext?.Services.GetService<LocalDataService>()
            ?? Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CarregarPedidosAsync();
    }

    private async Task CarregarPedidosAsync(string? filtroStatus = null)
    {
        var servico = ObterServico();
        if (servico is null) return;

        _todosPedidos = await servico.GetPedidosAsync();

        var exibidos = string.IsNullOrWhiteSpace(filtroStatus)
            ? _todosPedidos
            : _todosPedidos.Where(p => string.Equals(p.Status, filtroStatus, StringComparison.OrdinalIgnoreCase)).ToList();

        if (this.FindByName("listaPedidos") is CollectionView lista)
        {
            lista.ItemsSource = null;
            lista.ItemsSource = exibidos;
            lista.IsVisible = exibidos.Count > 0;
        }

        if (this.FindByName("vazioTodos") is View vazio)
            vazio.IsVisible = exibidos.Count == 0;

        AtualizarContadores();
    }

    private void DefinirContador(string nomeLabel, string status)
    {
        if (this.FindByName(nomeLabel) is Label lbl)
            lbl.Text = _todosPedidos.Count(p => string.Equals(p.Status, status, StringComparison.OrdinalIgnoreCase)).ToString();
    }

    private void AtualizarContadores()
    {
        DefinirContador("cntPendente", "Pendente");
        DefinirContador("cntAguardandoAprovacao", "Aguardando aprovação");
        DefinirContador("cntAprovado", "Aprovado");
        DefinirContador("cntEmAndamento", "Em andamento");
        DefinirContador("cntAguardandoPagamento", "Aguardando pagamento");
        DefinirContador("cntEnviado", "Enviado");
        DefinirContador("cntConcluido", "Concluído");
        DefinirContador("cntGarantia", "Garantia");
        DefinirContador("cntCancelado", "Cancelado");
    }

    private async void OnNovoPedido(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(nameof(CriarPedidoPage));
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navegação", $"Não foi possível abrir CriarPedidoPage: {ex.Message}", "OK");
        }
    }

    private async void OnFiltrarPorStatus(object? sender, TappedEventArgs e)
    {
        var status = e.Parameter as string;
        if (string.IsNullOrWhiteSpace(status)) return;

        Mostrar(true);
        await CarregarPedidosAsync(status);
    }

    private async void OnPedidoTocado(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not PedidoItem pedido) return;

        var numero = $"Pedido n. {pedido.Id:000}-{DateTime.Now.Year}";
        var data = DateTime.Now.ToString("dd/MM/yyyy");
        var situacao = string.IsNullOrWhiteSpace(pedido.Status)
            ? "Pendente"
            : pedido.Status;

        try
        {
            await Shell.Current.GoToAsync(nameof(DetalhePedidoPage), new Dictionary<string, object>
            {
                ["NumeroPedido"] = numero,
                ["DataEmissao"] = data,
                ["SituacaoPedido"] = situacao,
                ["ValorTotal"] = pedido.Valor,
                ["ValorPecas"] = pedido.Valor
            });
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Pedido", $"Não foi possível abrir os detalhes: {ex.Message}", "OK");
        }
    }

    private async void OnAbaTodos(object? sender, TappedEventArgs e)
    {
        Mostrar(true);
        await CarregarPedidosAsync();
    }

    private void OnAbaStatus(object? sender, TappedEventArgs e) => Mostrar(false);

    private void Mostrar(bool todos)
    {
        var roxo = (Color)Application.Current!.Resources["CorPrimaria"];
        var cinza = (Color)Application.Current!.Resources["CorCinza"];

        if (this.FindByName("abaTodos") is View vTodos) vTodos.IsVisible = todos;
        if (this.FindByName("abaStatus") is View vStatus) vStatus.IsVisible = !todos;

        if (this.FindByName("abaTodosTxt") is Label tTodos)
        {
            tTodos.TextColor = todos ? roxo : cinza;
            tTodos.FontAttributes = todos ? FontAttributes.Bold : FontAttributes.None;
        }

        if (this.FindByName("abaStatusTxt") is Label tStatus)
        {
            tStatus.TextColor = todos ? cinza : roxo;
            tStatus.FontAttributes = todos ? FontAttributes.None : FontAttributes.Bold;
        }

        if (this.FindByName("linhaTodos") is BoxView lTodos)
            lTodos.Color = todos ? roxo : Colors.Transparent;

        if (this.FindByName("linhaStatus") is BoxView lStatus)
            lStatus.Color = todos ? Colors.Transparent : roxo;
    }
}