using AgendaBoaAPK.Services;

namespace AgendaBoaAPK.Views;

public partial class AparenciaPage : ContentPage
{
    public AparenciaPage()
    {
        InitializeComponent();
        AtualizarRadios(ThemeHelper.CurrentPreference);
    }

    private void AtualizarRadios(string modo)
    {
        var corAtiva = Application.Current?.Resources["CorPrimaria"] as Color ?? Color.FromArgb("#3F3A96");
        var corInativa = Application.Current?.Resources["CorCinza"] as Color ?? Color.FromArgb("#6B6B76");

        SetRadio(radioLightOuter, radioLightInner, modo == "light", corAtiva, corInativa);
        SetRadio(radioDarkOuter, radioDarkInner, modo == "dark", corAtiva, corInativa);
        SetRadio(radioSystemOuter, radioSystemInner, modo == "system", corAtiva, corInativa);
    }

    private static void SetRadio(Border outer, Border inner, bool selected, Color ativa, Color inativa)
    {
        outer.Stroke = new SolidColorBrush(selected ? ativa : inativa);
        inner.BackgroundColor = ativa;
        inner.IsVisible = selected;
    }

    private async void OnSelecionar(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string modo)
            return;

        ThemeHelper.SetTheme(modo);
        AtualizarRadios(modo);
        await Navigation.PopModalAsync(animated: false);
    }

    private async void OnFechar(object? sender, TappedEventArgs e)
        => await Navigation.PopModalAsync(animated: false);
}
