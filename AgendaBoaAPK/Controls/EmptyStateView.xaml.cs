namespace AgendaBoaAPK.Controls;

// Tela "vazia": círculo cinza com ícone, título e subtítulo.
public partial class EmptyStateView : ContentView
{
    public EmptyStateView() { InitializeComponent(); }

    public string Icone { set => lblIcone.Text = value; }
    public string Titulo { set => lblTitulo.Text = value; }
    public string Subtitulo { set => lblSubtitulo.Text = value; }
}
