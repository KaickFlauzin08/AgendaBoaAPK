namespace AgendaBoaAPK.Views;

public partial class PecasServicosPage : ContentPage
{
    public PecasServicosPage()
    {
        InitializeComponent();
    }

    private async void OnIrPecas(object? sender, EventArgs e) => await Shell.Current.GoToAsync("pecas");
    private async void OnIrServicos(object? sender, EventArgs e) => await Shell.Current.GoToAsync("servicos");
}
