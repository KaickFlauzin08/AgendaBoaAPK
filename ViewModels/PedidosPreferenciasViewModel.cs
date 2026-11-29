using AgendaBoaAPK.Models;
using AgendaBoaAPK.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Text.Json;

namespace AgendaBoaAPK.ViewModels;

public partial class PedidosPreferenciasViewModel : ObservableObject
{
    private readonly LocalDataService _service;

    // chaves usadas no banco
    private const string ChaveStatus = "pedido_status";
    private const string ChavePrincipais = "pedido_campos_principais";
    private const string ChaveSegmento = "pedido_campos_segmento";
    private const string ChaveCatServicos = "pedido_catalogo_servicos";
    private const string ChaveCatPecas = "pedido_catalogo_pecas";

    private string _folhaAtual = "";   // "status", "principais" ou "segmento"

    // ---- A folha (janela que sobe de baixo) ----
    public ObservableCollection<ItemCampo> Itens { get; } = new();

    [ObservableProperty] private bool _folhaAberta;
    [ObservableProperty] private string _tituloAntes = "";
    [ObservableProperty] private string _tituloDestaque = "";
    [ObservableProperty] private string _tituloDepois = "";
    [ObservableProperty] private string _textoBotaoSalvar = "";
    [ObservableProperty] private bool _mostrarIdeia;

    // ---- Janelinha "O que vc quer que a gente inclua?" ----
    [ObservableProperty] private bool _ideiaAberta;
    [ObservableProperty] private string _sugestao = "";
    [ObservableProperty] private string _contador = "0/25";

    partial void OnSugestaoChanged(string value) => Contador = $"{(value ?? "").Length}/25";

    // ---- Uso padrão de peças e serviços ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UsoFechado))]
    private bool _usoAberto;
    public bool UsoFechado => !UsoAberto;
    [ObservableProperty] private bool _catalogoServicos;
    [ObservableProperty] private bool _catalogoPecas;
    [ObservableProperty] private string _resumoUso = "Não informado";
    private bool _salvoServicos, _salvoPecas;

    public PedidosPreferenciasViewModel(LocalDataService service) => _service = service;

    // ---------------------------------------------------------------
    // Listas de fábrica (igual ao Agenda Boa)
    // ---------------------------------------------------------------
    private static List<ItemCampo> PadraoStatus() => new()
    {
        new("Pendente", true), new("Aguardando aprovação", true), new("Aprovado", true),
        new("Em andamento", true), new("Aguardando pagamento", true), new("Enviado", true),
        new("Contrato de manutenção", false, esmaecido: true), new("Concluído", true),
        new("Garantia", true), new("Cancelado", true),
    };

    private static List<ItemCampo> PadraoPrincipais() => new()
    {
        new("Cliente", true), new("Referência", true), new("Serviços", true), new("Peças", true),
        new("Desconto", true), new("Taxa de entrega", true), new("Frete", false), new("Outras taxas", true),
        new("Tributos", false, esmaecido: true), new("Condições de pagamento", true),
        new("Meio de pagamento", true), new("Garantia", true),
        new("Cláusulas contratuais", true, badge: "Top"), new("Informações adicionais", true),
        new("Relatório", true, badge: "Pro"), new("Membros da equipe", false, esmaecido: true),
        new("Fotos", true, badge: "Pro"), new("Arquivos", false, esmaecido: true),
    };

    private static List<ItemCampo> PadraoSegmento() => new()
    {
        new("Validade do orçamento", false, "data"), new("Validade do orçamento", false, "texto"),
        new("Horário de início", false, "hora"), new("Duração do serviço", false, "texto"),
        new("Observações", false, "texto"),
    };

    private static string ChaveDe(string folha) => folha switch
    {
        "status" => ChaveStatus,
        "principais" => ChavePrincipais,
        _ => ChaveSegmento
    };

    private static List<ItemCampo> PadraoDe(string folha) => folha switch
    {
        "status" => PadraoStatus(),
        "principais" => PadraoPrincipais(),
        _ => PadraoSegmento()
    };

    // ---------------------------------------------------------------
    // Ler / gravar no banco
    // ---------------------------------------------------------------
    private async Task<List<ItemCampo>> LerListaAsync(string folha)
    {
        try
        {
            var json = await _service.LerConfigAsync(ChaveDe(folha));
            if (!string.IsNullOrWhiteSpace(json))
            {
                var salvos = JsonSerializer.Deserialize<List<ItemCampoSalvo>>(json);
                if (salvos is { Count: > 0 })
                    return salvos.Select(s => new ItemCampo(s.Texto, s.Marcado, s.Subtexto, s.Badge, s.Esmaecido)
                    { Personalizado = s.Personalizado }).ToList();
            }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Erro ao ler lista: " + ex.Message); }
        return PadraoDe(folha);
    }

    private async Task GravarListaAsync(string folha)
    {
        var salvos = Itens.Select(i => new ItemCampoSalvo
        {
            Texto = i.Texto, Subtexto = i.Subtexto, Badge = i.Badge,
            Esmaecido = i.Esmaecido, Personalizado = i.Personalizado, Marcado = i.Marcado
        }).ToList();
        await _service.SalvarConfigAsync(ChaveDe(folha), JsonSerializer.Serialize(salvos));
    }

    private async Task CarregarItensAsync(string folha)
    {
        var lista = await LerListaAsync(folha);
        Itens.Clear();
        foreach (var i in lista) Itens.Add(i);
    }

    // Chamado quando a tela aparece
    public async Task CarregarAsync()
    {
        try
        {
            _salvoServicos = (await _service.LerConfigAsync(ChaveCatServicos)) == "1";
            _salvoPecas = (await _service.LerConfigAsync(ChaveCatPecas)) == "1";
            CatalogoServicos = _salvoServicos;
            CatalogoPecas = _salvoPecas;
            AtualizarResumoUso();
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Erro ao carregar preferências: " + ex.Message); }
    }

    private void AtualizarResumoUso()
    {
        ResumoUso = (_salvoServicos, _salvoPecas) switch
        {
            (true, true) => "Serviços e peças do catálogo",
            (true, false) => "Serviços do catálogo",
            (false, true) => "Peças do catálogo",
            _ => "Não informado"
        };
    }

    // ---------------------------------------------------------------
    // Abrir / fechar a folha
    // ---------------------------------------------------------------
    [RelayCommand]
    private async Task AbrirFolha(string? folha)
    {
        if (string.IsNullOrEmpty(folha)) return;
        _folhaAtual = folha;
        await CarregarItensAsync(folha);

        switch (folha)
        {
            case "status":
                TituloAntes = "Escolha quais "; TituloDestaque = "status"; TituloDepois = " seus pedidos podem ter:";
                TextoBotaoSalvar = "salvar status"; MostrarIdeia = true; break;
            case "principais":
                TituloAntes = "Escolha os "; TituloDestaque = "campos principais"; TituloDepois = " que deseja usar nos pedidos:";
                TextoBotaoSalvar = "salvar campos principais"; MostrarIdeia = false; break;
            default:
                TituloAntes = "Escolha quais "; TituloDestaque = "campos do seu segmento"; TituloDepois = " deseja usar nos seus pedidos:";
                TextoBotaoSalvar = "salvar campos do segmento"; MostrarIdeia = true; break;
        }
        FolhaAberta = true;
    }

    // ✕ : fecha sem salvar (o que foi marcado e não salvo é descartado)
    [RelayCommand]
    private void FecharFolha()
    {
        FolhaAberta = false;
        IdeiaAberta = false;
        Itens.Clear();
    }

    [RelayCommand]
    private async Task SalvarFolha()
    {
        await GravarListaAsync(_folhaAtual);
        FolhaAberta = false;
        Itens.Clear();
    }

    [RelayCommand]
    private void AlternarItem(ItemCampo? item)
    {
        if (item is not null) item.Marcado = !item.Marcado;
    }

    // ---------------------------------------------------------------
    // Botão de ideia (lâmpada): adiciona mais um campo na lista
    // ---------------------------------------------------------------
    [RelayCommand]
    private void AbrirIdeia()
    {
        Sugestao = "";
        IdeiaAberta = true;
    }

    [RelayCommand]
    private void CancelarIdeia()
    {
        IdeiaAberta = false;
        Sugestao = "";
    }

    [RelayCommand]
    private async Task Sugerir()
    {
        var texto = (Sugestao ?? "").Trim();
        if (texto.Length < 2)
        {
            await Shell.Current.DisplayAlertAsync("Sugestão", "Escreva o nome do campo (mínimo 2 letras).", "OK");
            return;
        }

        if (Itens.Any(i => string.Equals(i.Texto, texto, StringComparison.OrdinalIgnoreCase)))
        {
            await Shell.Current.DisplayAlertAsync("Sugestão", "Esse campo já está na lista.", "OK");
            return;
        }

        Itens.Add(new ItemCampo(texto, true, _folhaAtual == "segmento" ? "texto" : "") { Personalizado = true });
        await GravarListaAsync(_folhaAtual);   // o campo novo já fica guardado

        IdeiaAberta = false;
        Sugestao = "";
    }

    // ---------------------------------------------------------------
    // Uso padrão de peças e serviços
    // ---------------------------------------------------------------
    [RelayCommand]
    private void AlternarUso() => UsoAberto = !UsoAberto;

    [RelayCommand]
    private async Task SalvarUso()
    {
        _salvoServicos = CatalogoServicos;
        _salvoPecas = CatalogoPecas;
        await _service.SalvarConfigAsync(ChaveCatServicos, _salvoServicos ? "1" : "0");
        await _service.SalvarConfigAsync(ChaveCatPecas, _salvoPecas ? "1" : "0");
        AtualizarResumoUso();
        UsoAberto = false;
    }

    [RelayCommand]
    private void CancelarUso()
    {
        CatalogoServicos = _salvoServicos;
        CatalogoPecas = _salvoPecas;
        UsoAberto = false;
    }

    [RelayCommand]
    private async Task IrParaPedidos() => await Shell.Current.GoToAsync("listapedidos");
}
