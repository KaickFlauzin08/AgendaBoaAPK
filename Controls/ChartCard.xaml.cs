namespace AgendaBoaAPK.Controls;

// Cartão de gráfico da tela Gestão (só o visual).
public partial class ChartCard : ContentView
{
    public ChartCard() { InitializeComponent(); }

    public string Titulo { set => lblTitulo.Text = value; }
    public string Subtitulo { set { lblSub.Text = value; lblSub.IsVisible = !string.IsNullOrEmpty(value); } }
    public string Icone { set => lblIcone.Text = value; }
    public bool MostrarInfo { set => info.IsVisible = value; }
}
