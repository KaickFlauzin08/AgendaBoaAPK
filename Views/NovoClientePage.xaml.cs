using AgendaBoaAPK.ViewModels;

namespace AgendaBoaAPK.Views;

public partial class NovoClientePage : ContentPage
{
    public NovoClientePage(NovoClienteViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
