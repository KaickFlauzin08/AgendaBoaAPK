namespace AgendaBoaAPK.Views;

public partial class HomePage : ContentPage
{
    public HomePage()
    {
        InitializeComponent();
    }

    // Toque num cartão/atalho: abre a tela da rota (se tiver)
    private async void OnIr(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string rota || string.IsNullOrWhiteSpace(rota))
            return;

        try
        {
            var destino = rota.Equals("pecas", StringComparison.OrdinalIgnoreCase)
                ? nameof(CatalogoPecaPage)
                : rota;

            await Shell.Current.GoToAsync(destino);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navegação", $"Não foi possível abrir '{rota}': {ex.Message}", "OK");
        }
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
}