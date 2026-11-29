namespace AgendaBoaAPK.Views;

public partial class PedidosPage : ContentPage
{
    public PedidosPage()
    {
        InitializeComponent();
    }

    private void OnAbaTodos(object? sender, TappedEventArgs e) => Mostrar(true);
    private void OnAbaStatus(object? sender, TappedEventArgs e) => Mostrar(false);

    // Troca de aba: mostra uma, esconde a outra e mexe no sublinhado roxo
    private void Mostrar(bool todos)
    {
        var roxo = (Color)Application.Current!.Resources["CorPrimaria"];
        var cinza = (Color)Application.Current!.Resources["CorCinza"];
        abaTodos.IsVisible = todos;
        abaStatus.IsVisible = !todos;
        abaTodosTxt.TextColor = todos ? roxo : cinza;
        abaStatusTxt.TextColor = todos ? cinza : roxo;
        abaTodosTxt.FontAttributes = todos ? FontAttributes.Bold : FontAttributes.None;
        abaStatusTxt.FontAttributes = todos ? FontAttributes.None : FontAttributes.Bold;
        linhaTodos.Color = todos ? roxo : Colors.Transparent;
        linhaStatus.Color = todos ? Colors.Transparent : roxo;
    }
}
