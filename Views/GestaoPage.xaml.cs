namespace AgendaBoaAPK.Views;

public partial class GestaoPage : ContentPage
{
    public GestaoPage()
    {
        InitializeComponent();
        pickerPeriodo.ItemsSource = new List<string> { "Mês atual", "Hoje", "Últimos 7 dias", "Mês passado", "Ano atual" };
        pickerPeriodo.SelectedIndex = 0;
    }
}
