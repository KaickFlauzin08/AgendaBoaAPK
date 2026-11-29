using AgendaBoaAPK.ViewModels;

namespace AgendaBoaAPK.Views;

public partial class ConfiguracoesPage : ContentPage
{
    private readonly BackupViewModel _vm;

    public ConfiguracoesPage(BackupViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    private async void OnIdioma(object? sender, TappedEventArgs e)
        => await DisplayAlertAsync("Idioma", "Idioma atual: Portuguese (BR).", "OK");

    private void OnExportarDados(object? sender, TappedEventArgs e) => _vm.ExportarBackupCommand.Execute(null);
    private void OnImportarDados(object? sender, TappedEventArgs e) => _vm.ImportarBackupCommand.Execute(null);

    private async void OnTermosUso(object? sender, TappedEventArgs e)
        => await DisplayAlertAsync("Termos de Uso", "Os Termos de Uso serão exibidos aqui.", "OK");

    private async void OnPoliticaPrivacidade(object? sender, TappedEventArgs e)
        => await DisplayAlertAsync("Política de Privacidade", "A Política de Privacidade será exibida aqui.", "OK");

    private async void OnMedidasIrreversiveis(object? sender, TappedEventArgs e)
        => await DisplayAlertAsync("Medidas irreversíveis", "Opções de exclusão de conta serão exibidas aqui.", "OK");
}
