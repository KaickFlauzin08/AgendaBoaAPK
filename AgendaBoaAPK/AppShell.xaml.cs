using AgendaBoaAPK.Views;

namespace AgendaBoaAPK
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Registro das rotas dos atalhos horizontais e ações
            Routing.RegisterRoute("NovoCustoPage", typeof(Views.NovoCustoPage));
            Routing.RegisterRoute("EmitirReciboPage", typeof(Views.EmitirReciboPage));
            Routing.RegisterRoute("NovoClientePage", typeof(Views.NovoClientePage));
            Routing.RegisterRoute("CriarPedidoPage", typeof(Views.CriarPedidoPage));
            Routing.RegisterRoute("NovoRecebimentoPage", typeof(Views.NovoRecebimentoPage));
            Routing.RegisterRoute("NovoCompromissoPage", typeof(Views.NovoCompromissoPage));
            Routing.RegisterRoute("ResumoPage", typeof(Views.ResumoPage));
        }
    }
}
