using AgendaBoaAPK.Models;
using AgendaBoaAPK.ViewModels;

namespace AgendaBoaAPK.Views;

public partial class ClientesPage : ContentPage
{
    private readonly ClientesViewModel _viewModel;

    public ClientesPage(ClientesViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.CarregarAsync();
    }

    private void OnEditarTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is ClienteItem cliente)
            _viewModel.EditarCommand.Execute(cliente);
    }

    private void OnExcluirTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is ClienteItem cliente)
            _viewModel.ExcluirCommand.Execute(cliente);
    }
}
