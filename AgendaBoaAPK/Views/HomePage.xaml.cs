namespace AgendaBoaAPK.Views;

public partial class HomePage : ContentPage
{
	public HomePage()
	{
		InitializeComponent();
	}
    private async void OnPedidosTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//PedidosPage");
    }

    private async void OnAgendaTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//AgendaPage");
    }

    private async void OnFinanceiroTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//FinanceiroPage");
    }

    private async void OnClientesTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//ClientesPage");
    }

    private async void OnPecasTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//PecasPage");
    }

    private async void OnServicosTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//ServicosPage");
    }

    private async void OnNovoCustoTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("NovoCustoPage");
    }

    private async void OnEmitirReciboTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("EmitirReciboPage");
    }

    private async void OnNovoClienteTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("NovoClientePage");
    }

    private async void OnNovoRecebimentoTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("NovoRecebimentoPage");
    }

    private async void OnNovoCompromissoTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("NovoCompromissoPage");
    }

    private async void OnResumoTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("ResumoPage");
    }

    private async void OnCriarNovoPedidoClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("CriarPedidoPage");
    }
}