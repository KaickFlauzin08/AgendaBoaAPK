using AgendaBoaAPK.Views;

namespace AgendaBoaAPK;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute("pedidos", typeof(PedidosPreferenciasPage));   // tela principal (Preferências)
        Routing.RegisterRoute(nameof(PedidosPreferenciasPage), typeof(PedidosPreferenciasPage));
        Routing.RegisterRoute("listapedidos", typeof(PedidosPage));          // lista de pedidos
        Routing.RegisterRoute(nameof(PedidosPage), typeof(PedidosPage));
        Routing.RegisterRoute("agenda", typeof(AgendaPage));
        Routing.RegisterRoute("financeiro", typeof(FinanceiroPage));
        Routing.RegisterRoute("clientes", typeof(ClientesPage));
        Routing.RegisterRoute("servicos", typeof(ServicosPage));
        Routing.RegisterRoute(nameof(ServicosPage), typeof(ServicosPage));
        Routing.RegisterRoute("pecas", typeof(PecasPage));
        Routing.RegisterRoute(nameof(PecasPage), typeof(PecasPage));
        Routing.RegisterRoute("pecasservicos", typeof(PecasServicosPage));
        Routing.RegisterRoute("configuracoes", typeof(ConfiguracoesPage));
        Routing.RegisterRoute("aparencia", typeof(AparenciaPage));
        Routing.RegisterRoute(nameof(NovoClientePage), typeof(NovoClientePage));
        Routing.RegisterRoute(nameof(CriarPedidoPage), typeof(CriarPedidoPage));
        Routing.RegisterRoute(nameof(ServicosPedidoPage), typeof(ServicosPedidoPage));
        Routing.RegisterRoute(nameof(ServicosPage), typeof(ServicosPage));
        Routing.RegisterRoute(nameof(PecasPedidoPage), typeof(PecasPedidoPage));
        Routing.RegisterRoute(nameof(CatalogoPecaPage), typeof(CatalogoPecaPage));
        Routing.RegisterRoute(nameof(DetalhePedidoPage), typeof(DetalhePedidoPage));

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
            ("⚙️", "Outras configurações", "configuracoes"),
            ("🌙", "Modo escuro", "aparencia")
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

        var lblTexto = new Label { Text = texto, FontSize = 16, VerticalOptions = LayoutOptions.Center };
        lblTexto.SetDynamicResource(Label.TextColorProperty, "CorPrimaria");
        var lblSeta = new Label { Text = "›", FontSize = 26, VerticalOptions = LayoutOptions.Center };
        lblSeta.SetDynamicResource(Label.TextColorProperty, "CorPrimaria");

        g.Add(new Label { Text = icone, FontSize = 22, VerticalOptions = LayoutOptions.Center }, 0, 0);
        g.Add(lblTexto, 1, 0);
        g.Add(lblSeta, 2, 0);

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