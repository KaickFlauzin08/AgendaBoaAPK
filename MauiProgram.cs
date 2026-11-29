using AgendaBoaAPK.Services;
using AgendaBoaAPK.ViewModels;
using AgendaBoaAPK.Views;
using Microsoft.Extensions.Logging;

namespace AgendaBoaAPK
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Serviço do banco (um só, igual ao projeto da barbearia)
            builder.Services.AddSingleton<LocalDataService>();

            // ViewModels
            builder.Services.AddTransient<ClientesViewModel>();
            builder.Services.AddTransient<NovoClienteViewModel>();
            builder.Services.AddTransient<BackupViewModel>();
            builder.Services.AddTransient<PedidosPreferenciasViewModel>();

            // Páginas que recebem ViewModel no construtor
            builder.Services.AddTransient<ClientesPage>();
            builder.Services.AddTransient<NovoClientePage>();
            builder.Services.AddTransient<ConfiguracoesPage>();
            builder.Services.AddTransient<PedidosPreferenciasPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
