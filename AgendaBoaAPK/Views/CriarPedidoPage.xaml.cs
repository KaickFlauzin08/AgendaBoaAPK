namespace AgendaBoaAPK.Views;

public partial class CriarPedidoPage : ContentPage
{
    public CriarPedidoPage()
    {
        InitializeComponent();
        lblNumero.Text = $"Pedido n. 001-{DateTime.Now.Year}";
        lblData.Text = DateTime.Now.ToString("dd/MM/yyyy");
    }

    private async void OnFechar(object? sender, TappedEventArgs e) => await VoltarAsync();
    private async void OnSalvar(object? sender, EventArgs e) => await VoltarAsync();

    private static async Task VoltarAsync()
    {
        if (Shell.Current?.Navigation is { } nav && (nav.NavigationStack.Count > 1 || nav.ModalStack.Count > 0))
            await Shell.Current.GoToAsync("..");
    }

    private async void OnCliente(object? sender, TappedEventArgs e)
        => await DisplayAlertAsync("Cliente", "Aqui vai abrir a lista de clientes.", "OK");

    // Setinha ˄ / ˅ das seções: esconde ou mostra o conteúdo
    private void OnAlternar(object? sender, TappedEventArgs e)
    {
        switch (e.Parameter as string)
        {
            case "1": Alternar(corpoCompromissos, setaCompromissos); break;
            case "2": Alternar(corpoPedido, setaPedido); break;
            case "3": Alternar(corpoDetalhes, setaDetalhes); break;
        }
    }

    private static void Alternar(View corpo, Label seta)
    {
        corpo.IsVisible = !corpo.IsVisible;
        seta.Text = corpo.IsVisible ? "˄" : "˅";
    }
}