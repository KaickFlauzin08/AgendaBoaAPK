using Microsoft.Maui.Layouts;

namespace AgendaBoaAPK.Views;

public partial class AgendaPage : ContentPage
{
    public AgendaPage()
    {
        InitializeComponent();
        Iniciar();
    }

    private bool _calendarioAberto;

    private void Iniciar()
    {
        pickerStatus.ItemsSource = new List<string> { "Agendado", "Concluído", "Cancelado", "Todos" };
        pickerStatus.SelectedIndex = 0;
        MontarMes(DateTime.Today);
    }

    private void OnCalendario(object? sender, TappedEventArgs e)
    {
        _calendarioAberto = !_calendarioAberto;
        painelCalendario.IsVisible = _calendarioAberto;
        listaVazia.IsVisible = !_calendarioAberto;
        var roxo = (Color)Application.Current!.Resources["CorPrimaria"];
        botaoCalendario.Stroke = _calendarioAberto ? roxo : (Color)Application.Current!.Resources["CorBorda"];
        botaoCalendario.StrokeThickness = _calendarioAberto ? 1.5 : 1;
        boxStatus.Stroke = _calendarioAberto ? (Color)Application.Current!.Resources["CorBorda"] : roxo;
        boxStatus.StrokeThickness = _calendarioAberto ? 1 : 1.5;
    }

    // Desenha os dias do mês (só visual): o dia de hoje fica numa bolinha roxa
    private void MontarMes(DateTime mes)
    {
        var pt = new System.Globalization.CultureInfo("pt-BR");
        lblMes.Text = new DateTime(mes.Year, mes.Month, 1).ToString("MMMM 'de' yyyy", pt) + "  ▾";
        diasMes.Children.Clear();

        int vazios = (int)new DateTime(mes.Year, mes.Month, 1).DayOfWeek;   // domingo = 0
        for (int i = 0; i < vazios; i++) diasMes.Children.Add(Celula(""));
        int total = DateTime.DaysInMonth(mes.Year, mes.Month);
        for (int d = 1; d <= total; d++)
            diasMes.Children.Add(Celula(d.ToString(), d == DateTime.Today.Day && mes.Month == DateTime.Today.Month));
    }

    private static View Celula(string texto, bool hoje = false)
    {
        var celula = new Grid { HeightRequest = 52 };
        FlexLayout.SetBasis(celula, new FlexBasis(1f / 7f, true));
        var roxo = Color.FromArgb("#3F3A96");
        if (hoje)
        {
            celula.Children.Add(new Border
            {
                BackgroundColor = roxo, Stroke = Colors.Transparent,
                WidthRequest = 46, HeightRequest = 46,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 23 }
            });
        }
        celula.Children.Add(new Label
        {
            Text = texto, FontSize = 17,
            TextColor = hoje ? Colors.White : Color.FromArgb("#6B6B76"),
            HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center
        });
        return celula;
    }
}
