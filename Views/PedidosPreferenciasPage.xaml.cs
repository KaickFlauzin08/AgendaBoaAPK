using System.Text.Json;
using AgendaBoaAPK.Models;
using AgendaBoaAPK.ViewModels;

namespace AgendaBoaAPK.Views;

public partial class PedidosPreferenciasPage : ContentPage
{
    private const string ChaveItensCustomPrefs = "AgendaBoa_PedidosPref_CustomItens_v1";
    public const string ChaveSituacoesAtivasPrefs = "AgendaBoa_SituacoesPedidoAtivas_v1";

    private readonly PedidosPreferenciasViewModel _vm;

    public PedidosPreferenciasPage(PedidosPreferenciasViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        BindingContext = vm;

        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PedidosPreferenciasViewModel.FolhaAberta) && _vm.FolhaAberta)
            {
                MainThread.BeginInvokeOnMainThread(MesclarItensCustomizadosNaFolha);
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CarregarAsync();
        MesclarItensCustomizadosNaFolha();
    }

    private void OnItemTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is ItemCampo item)
        {
            _vm.AlternarItemCommand.Execute(item);
            SalvarEstadoItensCustomizados();
            SincronizarSituacoesAtivas();
        }
    }

    private async void OnSugerirNovoItemClicked(object? sender, EventArgs e)
    {
        var textoNovo = (_vm.Sugestao ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(textoNovo))
        {
            await DisplayAlert("Aviso", "Digite o nome do item antes de adicionar.", "OK");
            return;
        }

        var secaoAtual = ObterSecaoAtual();
        var listaCustom = CarregarCustomizadosPorSecao(secaoAtual);

        if (!listaCustom.Any(x => x.Texto.Equals(textoNovo, StringComparison.OrdinalIgnoreCase)))
        {
            listaCustom.Add(new CustomItemDto
            {
                Texto = textoNovo,
                Marcado = true
            });
            SalvarCustomizadosPorSecao(secaoAtual, listaCustom);
        }

        if (_vm.Itens is IList<ItemCampo> listaObservavel &&
            !listaObservavel.Any(i => i.Texto.Equals(textoNovo, StringComparison.OrdinalIgnoreCase)))
        {
            listaObservavel.Add(new ItemCampo
            {
                Texto = textoNovo,
                Marcado = true
            });
        }

        SincronizarSituacoesAtivas();

        _vm.Sugestao = string.Empty;
        _vm.IdeiaAberta = false;
    }

    private void MesclarItensCustomizadosNaFolha()
    {
        if (_vm.Itens is not IList<ItemCampo> listaObservavel)
            return;

        var secaoAtual = ObterSecaoAtual();
        var salvos = CarregarCustomizadosPorSecao(secaoAtual);
        foreach (var dto in salvos)
        {
            if (!listaObservavel.Any(i => i.Texto.Equals(dto.Texto, StringComparison.OrdinalIgnoreCase)))
            {
                listaObservavel.Add(new ItemCampo
                {
                    Texto = dto.Texto,
                    Marcado = dto.Marcado
                });
            }
        }

        SincronizarSituacoesAtivas();
    }

    private void SincronizarSituacoesAtivas()
    {
        if (ObterSecaoAtual() != "status" || _vm.Itens is not IEnumerable<ItemCampo> itensAtuais)
            return;

        var ativos = itensAtuais
            .Where(i => i.Marcado && !string.IsNullOrWhiteSpace(i.Texto))
            .Select(i => i.Texto.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        Preferences.Default.Set(ChaveSituacoesAtivasPrefs, JsonSerializer.Serialize(ativos));
    }

    private void SalvarEstadoItensCustomizados()
    {
        if (_vm.Itens is not IEnumerable<ItemCampo> itensAtuais)
            return;

        var secaoAtual = ObterSecaoAtual();
        var salvos = CarregarCustomizadosPorSecao(secaoAtual);
        if (salvos.Count == 0)
            return;

        foreach (var dto in salvos)
        {
            var encontrado = itensAtuais.FirstOrDefault(i => i.Texto.Equals(dto.Texto, StringComparison.OrdinalIgnoreCase));
            if (encontrado is not null)
                dto.Marcado = encontrado.Marcado;
        }

        SalvarCustomizadosPorSecao(secaoAtual, salvos);
    }

    private string ObterSecaoAtual()
    {
        var destaque = (_vm.TituloDestaque ?? string.Empty).ToLowerInvariant();
        if (destaque.Contains("status") || destaque.Contains("situa"))
            return "status";
        if (destaque.Contains("princip"))
            return "principais";
        return "segmento";
    }

    public static List<string> ObterSituacoesCustomizadasSalvas()
    {
        var lista = new List<string>();

        var ativosJson = Preferences.Default.Get(ChaveSituacoesAtivasPrefs, string.Empty);
        if (!string.IsNullOrWhiteSpace(ativosJson))
        {
            try
            {
                var ativos = JsonSerializer.Deserialize<List<string>>(ativosJson);
                if (ativos is not null)
                    lista.AddRange(ativos);
            }
            catch { }
        }

        var customStatus = CarregarCustomizadosPorSecao("status");
        foreach (var item in customStatus.Where(x => x.Marcado && !string.IsNullOrWhiteSpace(x.Texto)))
        {
            if (!lista.Any(x => x.Equals(item.Texto, StringComparison.OrdinalIgnoreCase)))
                lista.Add(item.Texto.Trim());
        }

        return lista;
    }

    private static List<CustomItemDto> CarregarCustomizadosPorSecao(string secao)
    {
        try
        {
            var json = Preferences.Default.Get($"{ChaveItensCustomPrefs}_{secao}", string.Empty);
            if (string.IsNullOrWhiteSpace(json))
                return new List<CustomItemDto>();

            return JsonSerializer.Deserialize<List<CustomItemDto>>(json) ?? new List<CustomItemDto>();
        }
        catch
        {
            return new List<CustomItemDto>();
        }
    }

    private static void SalvarCustomizadosPorSecao(string secao, List<CustomItemDto> itens)
    {
        try
        {
            var json = JsonSerializer.Serialize(itens);
            Preferences.Default.Set($"{ChaveItensCustomPrefs}_{secao}", json);
        }
        catch { }
    }

    private sealed class CustomItemDto
    {
        public string Texto { get; set; } = string.Empty;
        public bool Marcado { get; set; } = true;
    }
}