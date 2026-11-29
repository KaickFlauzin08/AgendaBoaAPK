using AgendaBoaAPK.Models;
using AgendaBoaAPK.Services;
using AgendaBoaAPK.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace AgendaBoaAPK.ViewModels;

public partial class ClientesViewModel : ObservableObject
{
    private readonly LocalDataService _service;
    private List<ClienteItem> _todos = new();

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _textoPesquisa = string.Empty;

    public ObservableCollection<ClienteItem> Clientes { get; } = new();

    public bool TemClientes => Clientes.Count > 0;
    public bool SemClientes => !IsBusy && Clientes.Count == 0;
    public string TextoQuantidade => Clientes.Count == 1 ? "1 cliente" : $"{Clientes.Count} clientes";

    public ClientesViewModel(LocalDataService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
    }

    partial void OnTextoPesquisaChanged(string value) => Filtrar();
    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(SemClientes));

    [RelayCommand]
    public async Task CarregarAsync()
    {
        try
        {
            IsBusy = true;
            _todos = await _service.GetClientesAsync();
            Filtrar();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao carregar clientes: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Filtrar()
    {
        Clientes.Clear();

        var busca = TextoPesquisa?.Trim() ?? "";
        var itens = busca.Length == 0
            ? _todos
            : _todos.Where(c => c.Nome.Contains(busca, StringComparison.OrdinalIgnoreCase)
                             || (c.Telefone ?? "").Contains(busca));

        foreach (var c in itens) Clientes.Add(c);

        OnPropertyChanged(nameof(TemClientes));
        OnPropertyChanged(nameof(SemClientes));
        OnPropertyChanged(nameof(TextoQuantidade));
    }

    [RelayCommand]
    private async Task Novo() => await Shell.Current.GoToAsync(nameof(NovoClientePage));

    [RelayCommand]
    private async Task Editar(ClienteItem? item)
    {
        if (item is null) return;
        await Shell.Current.GoToAsync(nameof(NovoClientePage),
            new Dictionary<string, object> { ["Cliente"] = item });
    }

    [RelayCommand]
    private async Task Excluir(ClienteItem? item)
    {
        if (item is null) return;

        bool confirmar = await Shell.Current.DisplayAlertAsync(
            "Excluir cliente",
            $"Deseja excluir \"{item.Nome}\"? Isso não pode ser desfeito.",
            "Excluir", "Cancelar");
        if (!confirmar) return;

        var (sucesso, erro) = await _service.ExcluirClienteAsync(item.Id);
        if (sucesso)
        {
            _todos.RemoveAll(c => c.Id == item.Id);
            Filtrar();
        }
        else
        {
            await Shell.Current.DisplayAlertAsync("Não foi possível excluir", erro ?? "Erro desconhecido.", "OK");
        }
    }
}
