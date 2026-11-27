using AgendaBoaAPK.Views;

namespace AgendaBoaAPK;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // "nome da rota" -> "tela que abre"
        Routing.RegisterRoute("pedidos", typeof(PedidosPage));
        Routing.RegisterRoute("agenda", typeof(AgendaPage));
        Routing.RegisterRoute("financeiro", typeof(FinanceiroPage));
        Routing.RegisterRoute("clientes", typeof(ClientesPage));
        Routing.RegisterRoute("servicos", typeof(ServicosPage));
        Routing.RegisterRoute("pecas", typeof(PecasPage));
        Routing.RegisterRoute("pecasservicos", typeof(PecasServicosPage));

        // Linhas do menu lateral: ícone, texto, rota (vazia = só o visual)
        (string icone, string texto, string rota)[] prefs =
        {
            ("📋", "Pedidos", "pedidos"),
            ("📄", "Documentos", ""),
            ("💲", "Finanças & pagamentos", "financeiro"),
            ("📅", "Agenda", "agenda"),
            ("📦", "Peças & serviços", "pecasservicos"),
            ("👤", "Clientes", "clientes"),
        };
        (string icone, string texto, string rota)[] outros =
        {
            ("⚙️", "Outras configurações", ""),
            ("🌙", "Modo escuro", "")
        };
        foreach (var p in prefs) menuPreferencias.Children.Add(Linha(p.icone, p.texto, p.rota));
        foreach (var o in outros) menuOutros.Children.Add(Linha(o.icone, o.texto, o.rota));
    }

    private View Linha(string icone, string texto, string rota)
    {
        var g = new Grid
        {
            Padding = new Thickness(20, 13),
            ColumnSpacing = 16,
            ColumnDefinitions =
            {
                new ColumnDefinition(34), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)
            }
        };
        g.Add(new Label { Text = icone, FontSize = 22, VerticalOptions = LayoutOptions.Center }, 0, 0);
        g.Add(new Label { Text = texto, FontSize = 16, TextColor = Color.FromArgb("#3F3A96"), VerticalOptions = LayoutOptions.Center }, 1, 0);
        g.Add(new Label { Text = "›", FontSize = 26, TextColor = Color.FromArgb("#3F3A96"), VerticalOptions = LayoutOptions.Center }, 2, 0);

        var toque = new TapGestureRecognizer();
        toque.Tapped += async (_, _) =>
        {
            FlyoutIsPresented = false;
            if (!string.IsNullOrEmpty(rota)) await GoToAsync(rota);
        };
        g.GestureRecognizers.Add(toque);
        return g;
    }
}
