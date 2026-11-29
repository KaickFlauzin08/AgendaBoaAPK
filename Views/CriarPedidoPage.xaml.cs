namespace AgendaBoaAPK.Views;

public partial class CriarPedidoPage : ContentPage
{
    public CriarPedidoPage()
    {
        InitializeComponent();
        Escrever("lblNumero", $"Pedido n. 001-{DateTime.Now.Year}");
        Escrever("lblData", DateTime.Now.ToString("dd/MM/yyyy"));
    }

    private async void OnFechar(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");
    private async void OnSalvar(object? sender, EventArgs e) => await Shell.Current.GoToAsync("..");

    private async void OnCliente(object? sender, TappedEventArgs e)
        => await DisplayAlertAsync("Cliente", "Aqui vai abrir a lista de clientes.", "OK");

    // Procura um texto da tela pelo nome (x:Name) e troca o conteúdo.
    // Assim o código não depende dos nomes existirem na hora de compilar.
    private void Escrever(string nome, string texto)
    {
        if (this.FindByName(nome) is Label etiqueta)
            etiqueta.Text = texto;
    }

    // Setinha ˄ / ˅ das seções: esconde ou mostra o conteúdo
    private void OnAlternar(object? sender, TappedEventArgs e)
    {
        switch (e.Parameter as string)
        {
            case "1": Alternar("corpoCompromissos", "setaCompromissos"); break;
            case "2": Alternar("corpoPedido", "setaPedido"); break;
            case "3": Alternar("corpoDetalhes", "setaDetalhes"); break;
        }
    }

    private void Alternar(string nomeCorpo, string nomeSeta)
    {
        if (this.FindByName(nomeCorpo) is not View corpo) return;
        corpo.IsVisible = !corpo.IsVisible;
        if (this.FindByName(nomeSeta) is Label seta)
            seta.Text = corpo.IsVisible ? "˄" : "˅";
    }
}