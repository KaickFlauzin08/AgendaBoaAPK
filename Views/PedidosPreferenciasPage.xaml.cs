using AgendaBoaAPK.Models;
using AgendaBoaAPK.ViewModels;

namespace AgendaBoaAPK.Views;

public partial class PedidosPreferenciasPage : ContentPage
{
    private readonly PedidosPreferenciasViewModel _vm;

    public PedidosPreferenciasPage(PedidosPreferenciasViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CarregarAsync();
    }

    // Toque numa linha da lista = marca / desmarca a caixinha
    private void OnItemTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is ItemCampo item)
            _vm.AlternarItemCommand.Execute(item);
    }
}
