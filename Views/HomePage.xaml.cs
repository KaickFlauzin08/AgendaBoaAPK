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
        if (e.Parameter is string rota && rota != "")
            await Shell.Current.GoToAsync(rota);
    }
}
