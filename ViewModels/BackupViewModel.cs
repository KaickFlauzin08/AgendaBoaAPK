using AgendaBoaAPK.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgendaBoaAPK.ViewModels;

public partial class BackupViewModel : ObservableObject
{
    private readonly LocalDataService _dataService;

    public BackupViewModel(LocalDataService dataService) => _dataService = dataService;

    [RelayCommand]
    private async Task ExportarBackup()
    {
        try
        {
            string caminhoCopia = await _dataService.CriarBackupAsync();

            // Abre o compartilhar do celular (WhatsApp, Drive, Salvar nos Arquivos...)
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Salvar backup do Agenda Boa",
                File = new ShareFile(caminhoCopia, "application/octet-stream")
            });
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Erro ao gerar backup", ex.Message, "OK");
        }
    }

    [RelayCommand]
    private async Task ImportarBackup()
    {
        bool confirmar = await Shell.Current.DisplayAlertAsync(
            "Restaurar dados",
            "Ao carregar um arquivo de backup, os dados atuais do app serão substituídos. Deseja continuar?",
            "Sim, restaurar", "Cancelar");
        if (!confirmar) return;

        try
        {
            var resultado = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Selecione o arquivo de backup (.db3)"
            });
            if (resultado is null) return;

            var (sucesso, erro) = await _dataService.RestaurarBackupAsync(resultado);

            if (sucesso)
                await Shell.Current.DisplayAlertAsync("Sucesso!", "Seus dados foram restaurados com sucesso no app.", "OK");
            else
                await Shell.Current.DisplayAlertAsync("Erro ao restaurar", erro ?? "Erro desconhecido.", "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Erro ao importar", ex.Message, "OK");
        }
    }
}
