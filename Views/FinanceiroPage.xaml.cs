namespace AgendaBoaAPK.Views;

public partial class FinanceiroPage : ContentPage
{
    public FinanceiroPage()
    {
        InitializeComponent();
        pickerPeriodo.ItemsSource = new List<string> { "Mês atual", "Hoje", "Últimos 7 dias", "Mês passado", "Ano atual" };
        pickerPeriodo.SelectedIndex = 0;
    }

    private async void OnVerGraficos(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//gestao");
}
