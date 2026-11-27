namespace AgendaBoaAPK.Views;

public partial class ConfiguracoesPage : ContentPage
{
    public ConfiguracoesPage()
    {
        InitializeComponent();
    }

    private async void OnIdioma(object? sender, TappedEventArgs e)
        => await DisplayAlertAsync("Idioma", "Idioma atual: Portuguese (BR).", "OK");

    private async void OnExportarDados(object? sender, TappedEventArgs e)
        => await DisplayAlertAsync("Exportar dados", "A exportação dos seus dados será disponibilizada em breve.", "OK");

    private async void OnImportarDados(object? sender, TappedEventArgs e)
    {
        try
        {
            var arquivo = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Selecione o arquivo para importar"
            });

            if (arquivo is null)
                return; // cancelou

            // Depois entra aqui a leitura (arquivo.OpenReadAsync()) e o salvamento no banco
            await DisplayAlertAsync("Importar dados",
                $"Arquivo selecionado: {arquivo.FileName}\n\nA importação será disponibilizada em breve.", "OK");
        }
        catch (Exception)
        {
            await DisplayAlertAsync("Importar dados", "Não foi possível abrir o seletor de arquivos.", "OK");
        }
    }

    private async void OnTermosUso(object? sender, TappedEventArgs e)
        => await DisplayAlertAsync("Termos de Uso", "Os Termos de Uso serão exibidos aqui.", "OK");

    private async void OnPoliticaPrivacidade(object? sender, TappedEventArgs e)
        => await DisplayAlertAsync("Política de Privacidade", "A Política de Privacidade será exibida aqui.", "OK");

    private async void OnMedidasIrreversiveis(object? sender, TappedEventArgs e)
        => await DisplayAlertAsync("Medidas irreversíveis", "Opções de exclusão de conta serão exibidas aqui.", "OK");
}