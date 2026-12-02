using AgendaBoaAPK.Services;
using AgendaBoaAPK.ViewModels;
using AgendaBoaAPK.Views;
using Microsoft.Extensions.Logging;
using Plugin.LocalNotification;

namespace AgendaBoaAPK
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseLocalNotification()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            builder.Services.AddSingleton<LocalDataService>();

            builder.Services.AddTransient<BackupViewModel>();
            builder.Services.AddTransient<ClientesViewModel>();
            builder.Services.AddTransient<NovoClienteViewModel>();
            builder.Services.AddTransient<CriarPedidoViewModel>();
            builder.Services.AddTransient<PedidosPreferenciasViewModel>();

            builder.Services.AddTransient<ClientesPage>();
            builder.Services.AddTransient<NovoClientePage>();
            builder.Services.AddTransient<PedidosPage>();
            builder.Services.AddTransient<CriarPedidoPage>();
            builder.Services.AddTransient<PedidosPreferenciasPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}