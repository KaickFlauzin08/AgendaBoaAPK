using AgendaBoaAPK.Services;

namespace AgendaBoaAPK;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
        ThemeHelper.Initialize();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }
}
