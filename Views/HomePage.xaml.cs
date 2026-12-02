using System.Globalization;
using System.Reflection;
using System.Text.Json;
using AgendaBoaAPK.Services;
using Microsoft.Maui.Controls.Shapes;

namespace AgendaBoaAPK.Views;

public partial class HomePage : ContentPage
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    private const string ChaveConfigResumoPrefs = "AgendaBoa_HomeResumo_Config_v1";
    private const string ChaveOcultarTodosResumoPrefs = "AgendaBoa_HomeResumo_OcultarTodos_v1";
    private const string ChaveOlhoOcultoResumoPrefs = "AgendaBoa_HomeResumo_OlhoOculto_v1";
    private const string ChaveCompromissosPrefs = "AgendaBoa_Compromissos_Salvos_v1";

    private sealed class OpcaoResumoItem
    {
        public string Id { get; set; } = string.Empty;
        public string Titulo { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public bool Selecionado { get; set; }
    }

    private sealed class ResumoCalculado
    {
        public int Qtd { get; set; }
        public decimal Valor { get; set; }
        public bool TemValorMonetario { get; set; } = true;
        public bool TemQuantidade { get; set; }
    }

    private List<OpcaoResumoItem> _opcoes = new();
    private List<OpcaoResumoItem> _opcoesEdicao = new();
    private bool _ocultarTodasOpcoes;
    private bool _ocultarTodasEdicao;
    private bool _valoresMascarados = true;
    private readonly Dictionary<string, ResumoCalculado> _dadosCalculados = new();

    public HomePage()
    {
        InitializeComponent();
        CarregarConfiguracoesResumo();
        AtualizarIconeOlho();
        RenderizarCartoesResumo();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RecalcularDadosResumoAsync();
    }

    private T? ObterControlo<T>(string nome) where T : class =>
        this.FindByName(nome) as T;

    private static List<OpcaoResumoItem> CriarOpcoesPadrao() =>
    [
        new() { Id = "compromissos_hoje", Titulo = "Compromissos hoje", Categoria = "Agenda", Selecionado = false },
        new() { Id = "concluido_hoje", Titulo = "Concluído hoje", Categoria = "Pedidos", Selecionado = false },
        new() { Id = "cancelado_hoje", Titulo = "Cancelado hoje", Categoria = "Pedidos", Selecionado = false },
        new() { Id = "todos_aprovado", Titulo = "Todos os pedidos aprovado", Categoria = "Pedidos", Selecionado = false },
        new() { Id = "todos_pendente", Titulo = "Todos os pedidos pendente", Categoria = "Pedidos", Selecionado = false },
        new() { Id = "todos_cancelado", Titulo = "Todos os pedidos cancelado", Categoria = "Pedidos", Selecionado = false },
        new() { Id = "todos_andamento", Titulo = "Todos os pedidos em andamento", Categoria = "Pedidos", Selecionado = false },
        new() { Id = "todos_aguardando_aprov", Titulo = "Todos os pedidos aguardando aprovação", Categoria = "Pedidos", Selecionado = false },
        new() { Id = "todos_aguardando_pag", Titulo = "Todos os pedidos aguardando pagamento", Categoria = "Pedidos", Selecionado = false },
        new() { Id = "todos_enviado", Titulo = "Todos os pedidos enviado", Categoria = "Pedidos", Selecionado = false },
        new() { Id = "todos_garantia", Titulo = "Todos os pedidos garantia", Categoria = "Pedidos", Selecionado = false },
        new() { Id = "receber_hoje", Titulo = "Valores a receber hoje", Categoria = "Financeiro", Selecionado = false },
        new() { Id = "recebidos_hoje", Titulo = "Valores recebidos hoje", Categoria = "Financeiro", Selecionado = false },
        new() { Id = "valores_atraso", Titulo = "Todos os valores em atraso", Categoria = "Financeiro", Selecionado = false },
        new() { Id = "custos_hoje", Titulo = "Custos vencendo hoje", Categoria = "Financeiro", Selecionado = false },
        new() { Id = "custos_atraso", Titulo = "Todos os custos em atraso", Categoria = "Financeiro", Selecionado = false },
        new() { Id = "aniversariantes_hoje", Titulo = "Aniversariantes hoje", Categoria = "Clientes", Selecionado = false }
    ];

    private void CarregarConfiguracoesResumo()
    {
        _ocultarTodasOpcoes = Preferences.Default.Get(ChaveOcultarTodosResumoPrefs, false);
        _valoresMascarados = Preferences.Default.Get(ChaveOlhoOcultoResumoPrefs, true);

        var padrao = CriarOpcoesPadrao();
        var json = Preferences.Default.Get(ChaveConfigResumoPrefs, string.Empty);

        if (string.IsNullOrWhiteSpace(json))
        {
            _opcoes = padrao;
            return;
        }

        try
        {
            var salvas = JsonSerializer.Deserialize<List<OpcaoResumoItem>>(json);
            if (salvas is null || salvas.Count == 0)
            {
                _opcoes = padrao;
                return;
            }

            var resultado = new List<OpcaoResumoItem>();
            foreach (var itemSalvo in salvas)
            {
                var def = padrao.FirstOrDefault(p => p.Id == itemSalvo.Id);
                if (def is not null)
                {
                    resultado.Add(new OpcaoResumoItem
                    {
                        Id = def.Id,
                        Titulo = def.Titulo,
                        Categoria = def.Categoria,
                        Selecionado = itemSalvo.Selecionado
                    });
                }
            }

            foreach (var def in padrao)
            {
                if (!resultado.Any(r => r.Id == def.Id))
                    resultado.Add(def);
            }

            _opcoes = resultado;
        }
        catch
        {
            _opcoes = padrao;
        }
    }

    private void SalvarConfiguracoesResumo()
    {
        Preferences.Default.Set(ChaveOcultarTodosResumoPrefs, _ocultarTodasOpcoes);
        Preferences.Default.Set(ChaveOlhoOcultoResumoPrefs, _valoresMascarados);
        Preferences.Default.Set(ChaveConfigResumoPrefs, JsonSerializer.Serialize(_opcoes));
    }

    private LocalDataService? ObterServico() =>
        Handler?.MauiContext?.Services.GetService<LocalDataService>()
        ?? Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();

    private static DateTime ExtrairDataPedido(object pedido)
    {
        string[] candidatos = ["Data", "DataEmissao", "DataPedido", "DataCriacao", "CriadoEm"];
        foreach (var nome in candidatos)
        {
            var prop = pedido.GetType().GetProperty(nome, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            var val = prop?.GetValue(pedido);
            if (val is DateTime dt)
                return dt;
            if (val is DateTimeOffset dto)
                return dto.DateTime;
            if (val is string s && DateTime.TryParse(s, PtBr, DateTimeStyles.None, out var parsed))
                return parsed;
        }
        return DateTime.Today;
    }

    private static decimal ExtrairValorPedido(object pedido)
    {
        string[] candidatos = ["ValorTotal", "Total", "Valor", "ValorServicos", "Preco"];
        foreach (var nome in candidatos)
        {
            var prop = pedido.GetType().GetProperty(nome, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            var val = prop?.GetValue(pedido);
            if (val is decimal dec)
                return dec;
            if (val is double dbl)
                return (decimal)dbl;
            if (val is float flt)
                return (decimal)flt;
            if (val is int i)
                return i;
            if (val is string s)
            {
                var limpo = s.Replace("R$", "").Trim().Replace(".", "").Replace(",", ".");
                if (decimal.TryParse(limpo, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                    return parsed;
            }
        }
        return 0m;
    }

    private static string ExtrairStatusPedido(object pedido)
    {
        string[] candidatos = ["Status", "Situacao", "SituacaoPedido", "Estado"];
        foreach (var nome in candidatos)
        {
            var prop = pedido.GetType().GetProperty(nome, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            var val = prop?.GetValue(pedido)?.ToString();
            if (!string.IsNullOrWhiteSpace(val))
                return val;
        }
        return string.Empty;
    }

    private async Task RecalcularDadosResumoAsync()
    {
        var hoje = DateTime.Today;
        var hojeStr = hoje.ToString("dd/MM/yyyy", PtBr);

        int compromissosHoje = 0;
        try
        {
            var compJson = Preferences.Default.Get(ChaveCompromissosPrefs, "[]");
            using var doc = JsonDocument.Parse(compJson);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    if (el.TryGetProperty("Data", out var dtProp) &&
                        string.Equals(dtProp.GetString()?.Trim(), hojeStr, StringComparison.Ordinal))
                    {
                        compromissosHoje++;
                    }
                }
            }
        }
        catch { }

        int concHojeQtd = 0; decimal concHojeVal = 0m;
        int cancHojeQtd = 0; decimal cancHojeVal = 0m;
        int aprovQtd = 0; decimal aprovVal = 0m;
        int pendQtd = 0; decimal pendVal = 0m;
        int cancQtd = 0; decimal cancVal = 0m;
        int andamQtd = 0; decimal andamVal = 0m;
        int agAprovQtd = 0; decimal agAprovVal = 0m;
        int agPagQtd = 0; decimal agPagVal = 0m;
        int envQtd = 0; decimal envVal = 0m;
        int garQtd = 0; decimal garVal = 0m;

        decimal receberHoje = 0m;
        decimal recebidosHoje = 0m;
        decimal valoresAtraso = 0m;
        decimal custosHoje = 0m;
        decimal custosAtraso = 0m;
        int aniversariantesHoje = 0;

        var servico = ObterServico();
        if (servico is not null)
        {
            try
            {
                var pedidos = await servico.GetPedidosAsync();
                foreach (var p in pedidos)
                {
                    var sit = ExtrairStatusPedido(p).Trim().ToLowerInvariant();
                    var dataPedido = ExtrairDataPedido(p);
                    var valorPedido = ExtrairValorPedido(p);
                    var ehHoje = dataPedido.Date == hoje;

                    if (sit.Contains("conclu"))
                    {
                        if (ehHoje) { concHojeQtd++; concHojeVal += valorPedido; }
                    }
                    else if (sit.Contains("cancel"))
                    {
                        cancQtd++; cancVal += valorPedido;
                        if (ehHoje) { cancHojeQtd++; cancHojeVal += valorPedido; }
                    }
                    else if (sit.Contains("aguardando aprova"))
                    {
                        agAprovQtd++; agAprovVal += valorPedido;
                    }
                    else if (sit.Contains("aguardando pag"))
                    {
                        agPagQtd++; agPagVal += valorPedido;
                    }
                    else if (sit.Contains("aprov"))
                    {
                        aprovQtd++; aprovVal += valorPedido;
                    }
                    else if (sit.Contains("andamento"))
                    {
                        andamQtd++; andamVal += valorPedido;
                    }
                    else if (sit.Contains("enviado"))
                    {
                        envQtd++; envVal += valorPedido;
                    }
                    else if (sit.Contains("garantia"))
                    {
                        garQtd++; garVal += valorPedido;
                    }
                    else
                    {
                        pendQtd++; pendVal += valorPedido;
                    }
                }
            }
            catch { }

            try
            {
                var clientes = await servico.GetClientesAsync();
                foreach (var c in clientes)
                {
                    var propNasc = c.GetType().GetProperty("DataNascimento") ?? c.GetType().GetProperty("Nascimento");
                    if (propNasc?.GetValue(c) is DateTime dtNasc && dtNasc.Day == hoje.Day && dtNasc.Month == hoje.Month)
                        aniversariantesHoje++;
                }
            }
            catch { }
        }

        _dadosCalculados["compromissos_hoje"] = new ResumoCalculado { Qtd = compromissosHoje, TemQuantidade = true, TemValorMonetario = false };
        _dadosCalculados["concluido_hoje"] = new ResumoCalculado { Qtd = concHojeQtd, Valor = concHojeVal, TemQuantidade = true, TemValorMonetario = true };
        _dadosCalculados["cancelado_hoje"] = new ResumoCalculado { Qtd = cancHojeQtd, Valor = cancHojeVal, TemQuantidade = true, TemValorMonetario = true };
        _dadosCalculados["todos_aprovado"] = new ResumoCalculado { Qtd = aprovQtd, Valor = aprovVal, TemQuantidade = true, TemValorMonetario = true };
        _dadosCalculados["todos_pendente"] = new ResumoCalculado { Qtd = pendQtd, Valor = pendVal, TemQuantidade = true, TemValorMonetario = true };
        _dadosCalculados["todos_cancelado"] = new ResumoCalculado { Qtd = cancQtd, Valor = cancVal, TemQuantidade = true, TemValorMonetario = true };
        _dadosCalculados["todos_andamento"] = new ResumoCalculado { Qtd = andamQtd, Valor = andamVal, TemQuantidade = true, TemValorMonetario = true };
        _dadosCalculados["todos_aguardando_aprov"] = new ResumoCalculado { Qtd = agAprovQtd, Valor = agAprovVal, TemQuantidade = true, TemValorMonetario = true };
        _dadosCalculados["todos_aguardando_pag"] = new ResumoCalculado { Qtd = agPagQtd, Valor = agPagVal, TemQuantidade = true, TemValorMonetario = true };
        _dadosCalculados["todos_enviado"] = new ResumoCalculado { Qtd = envQtd, Valor = envVal, TemQuantidade = true, TemValorMonetario = true };
        _dadosCalculados["todos_garantia"] = new ResumoCalculado { Qtd = garQtd, Valor = garVal, TemQuantidade = true, TemValorMonetario = true };
        _dadosCalculados["receber_hoje"] = new ResumoCalculado { Valor = receberHoje, TemQuantidade = false, TemValorMonetario = true };
        _dadosCalculados["recebidos_hoje"] = new ResumoCalculado { Valor = recebidosHoje, TemQuantidade = false, TemValorMonetario = true };
        _dadosCalculados["valores_atraso"] = new ResumoCalculado { Valor = valoresAtraso, TemQuantidade = false, TemValorMonetario = true };
        _dadosCalculados["custos_hoje"] = new ResumoCalculado { Valor = custosHoje, TemQuantidade = false, TemValorMonetario = true };
        _dadosCalculados["custos_atraso"] = new ResumoCalculado { Valor = custosAtraso, TemQuantidade = false, TemValorMonetario = true };
        _dadosCalculados["aniversariantes_hoje"] = new ResumoCalculado { Qtd = aniversariantesHoje, TemQuantidade = true, TemValorMonetario = false };

        RenderizarCartoesResumo();
    }

    private void RenderizarCartoesResumo()
    {
        var container = ObterControlo<VerticalStackLayout>("containerCartoesResumo");
        var cardVazio = ObterControlo<View>("cardResumoVazio");
        var secaoAtiva = ObterControlo<View>("secaoResumoAtivo");

        if (container is null)
            return;

        container.Children.Clear();

        var ativas = _ocultarTodasOpcoes
            ? new List<OpcaoResumoItem>()
            : _opcoes.Where(o => o.Selecionado).ToList();

        var temAtivas = ativas.Count > 0;
        if (cardVazio is not null) cardVazio.IsVisible = !temAtivas;
        if (secaoAtiva is not null) secaoAtiva.IsVisible = temAtivas;

        if (!temAtivas)
            return;

        foreach (var opcao in ativas)
        {
            _dadosCalculados.TryGetValue(opcao.Id, out var dado);
            dado ??= new ResumoCalculado();

            var (corIcone, emojiIcone) = opcao.Categoria switch
            {
                "Pedidos" => (Color.FromArgb("#6B62B8"), "📋"),
                "Agenda" => (Color.FromArgb("#36B9B0"), "📅"),
                "Clientes" => (Color.FromArgb("#F2A32C"), "👤"),
                _ => (Color.FromArgb("#5AC467"), "💲")
            };

            var iconeBox = new Border
            {
                WidthRequest = 38,
                HeightRequest = 38,
                BackgroundColor = corIcone,
                Stroke = Colors.Transparent,
                VerticalOptions = LayoutOptions.Center,
                StrokeShape = new RoundRectangle { CornerRadius = 8 },
                Content = new Label
                {
                    Text = emojiIcone,
                    FontSize = 18,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };

            var textosEsquerda = new VerticalStackLayout
            {
                Spacing = 2,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new Label
                    {
                        Text = opcao.Categoria,
                        FontSize = 16,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Color.FromArgb("#23222B")
                    },
                    new Label
                    {
                        Text = opcao.Titulo,
                        FontSize = 15,
                        TextColor = Color.FromArgb("#4E4D5C")
                    }
                }
            };

            var textosDireita = new VerticalStackLayout
            {
                Spacing = 2,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.End
            };

            if (dado.TemQuantidade)
            {
                textosDireita.Children.Add(new Label
                {
                    Text = dado.Qtd.ToString(PtBr),
                    FontSize = 14,
                    TextColor = Color.FromArgb("#6E6D7C"),
                    HorizontalTextAlignment = TextAlignment.End
                });
            }

            if (dado.TemValorMonetario)
            {
                var textoMoeda = _valoresMascarados
                    ? "R$••••••••"
                    : string.Format(PtBr, "R$ {0:N2}", dado.Valor);

                textosDireita.Children.Add(new Label
                {
                    Text = textoMoeda,
                    FontSize = 14.5,
                    TextColor = Color.FromArgb("#6E6D7C"),
                    HorizontalTextAlignment = TextAlignment.End
                });
            }

            var seta = new Label
            {
                Text = "›",
                FontSize = 24,
                TextColor = Color.FromArgb("#5E5D6B"),
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.End
            };

            var grid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(new GridLength(42)),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(new GridLength(18))
                },
                ColumnSpacing = 12
            };

            grid.Add(iconeBox, 0, 0);
            grid.Add(textosEsquerda, 1, 0);
            grid.Add(textosDireita, 2, 0);
            grid.Add(seta, 3, 0);

            var card = new Border
            {
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#EAE8F2"),
                StrokeThickness = 1,
                Padding = new Thickness(14, 14),
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = grid
            };

            var catDestino = opcao.Categoria;
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await NavegarPorCategoriaResumoAsync(catDestino);
            card.GestureRecognizers.Add(tap);

            container.Children.Add(card);
        }
    }

    private async Task NavegarPorCategoriaResumoAsync(string categoria)
    {
        switch (categoria)
        {
            case "Pedidos":
                await AbrirPedidosPageDiretoAsync();
                break;
            case "Agenda":
                await Shell.Current.GoToAsync(nameof(AgendaPage));
                break;
            case "Clientes":
                await Shell.Current.GoToAsync(nameof(ClientesPage));
                break;
            default:
                await Shell.Current.GoToAsync(nameof(FinanceiroPage));
                break;
        }
    }

    private void AtualizarIconeOlho()
    {
        if (ObterControlo<Label>("lblOlhoResumo") is Label lblOlho)
            lblOlho.Text = _valoresMascarados ? "👁️" : "🙈";
    }

    private void OnAlternarVisibilidadeValoresResumo(object? sender, TappedEventArgs e)
    {
        _valoresMascarados = !_valoresMascarados;
        AtualizarIconeOlho();
        SalvarConfiguracoesResumo();
        RenderizarCartoesResumo();
    }

    private async void OnAtualizarResumoClicked(object? sender, TappedEventArgs e)
    {
        if (ObterControlo<Label>("lblSubtituloAtualizar") is Label lblSub)
            lblSub.Text = "Atualizando informações...";

        await RecalcularDadosResumoAsync();
        await Task.Delay(250);

        if (ObterControlo<Label>("lblSubtituloAtualizar") is Label lblSubFim)
            lblSubFim.Text = $"Atualizado agora ({DateTime.Now:HH:mm}).";
    }

    private void OnAbrirConfigResumo(object? sender, TappedEventArgs e)
    {
        _ocultarTodasEdicao = _ocultarTodasOpcoes;
        _opcoesEdicao = _opcoes.Select(o => new OpcaoResumoItem
        {
            Id = o.Id,
            Titulo = o.Titulo,
            Categoria = o.Categoria,
            Selecionado = o.Selecionado
        }).ToList();

        AtualizarRadiosModal();
        RenderizarListaOpcoesModal();

        if (ObterControlo<View>("painelConfigResumo") is View painel)
            painel.IsVisible = true;
    }

    private void OnFecharConfigResumo(object? sender, TappedEventArgs e)
    {
        if (ObterControlo<View>("painelConfigResumo") is View painel)
            painel.IsVisible = false;
    }

    private void OnSelecionarModoMostrar(object? sender, TappedEventArgs e)
    {
        _ocultarTodasEdicao = false;
        AtualizarRadiosModal();
        RenderizarListaOpcoesModal();
    }

    private void OnSelecionarModoOcultar(object? sender, TappedEventArgs e)
    {
        _ocultarTodasEdicao = true;
        AtualizarRadiosModal();
        RenderizarListaOpcoesModal();
    }

    private void AtualizarRadiosModal()
    {
        if (ObterControlo<View>("pontoRadioMostrar") is View pMostrar)
            pMostrar.IsVisible = !_ocultarTodasEdicao;
        if (ObterControlo<Border>("radioMostrar") is Border rMostrar)
            rMostrar.Stroke = !_ocultarTodasEdicao ? Color.FromArgb("#3D3185") : Color.FromArgb("#8A8999");

        if (ObterControlo<View>("pontoRadioOcultar") is View pOcultar)
            pOcultar.IsVisible = _ocultarTodasEdicao;
        if (ObterControlo<Border>("radioOcultar") is Border rOcultar)
            rOcultar.Stroke = _ocultarTodasEdicao ? Color.FromArgb("#3D3185") : Color.FromArgb("#8A8999");
    }

    private void RenderizarListaOpcoesModal()
    {
        var lista = ObterControlo<VerticalStackLayout>("listaOpcoesReorganizar");
        if (lista is null)
            return;

        lista.Children.Clear();
        lista.Opacity = _ocultarTodasEdicao ? 0.45 : 1.0;

        for (int i = 0; i < _opcoesEdicao.Count; i++)
        {
            var indice = i;
            var item = _opcoesEdicao[i];

            var chkBox = new Border
            {
                WidthRequest = 24,
                HeightRequest = 24,
                BackgroundColor = item.Selecionado ? Color.FromArgb("#3D3185") : Colors.White,
                Stroke = item.Selecionado ? Color.FromArgb("#3D3185") : Color.FromArgb("#8A8999"),
                StrokeThickness = 1.8,
                VerticalOptions = LayoutOptions.Center,
                StrokeShape = new RoundRectangle { CornerRadius = 4 },
                Content = new Label
                {
                    Text = item.Selecionado ? "✓" : string.Empty,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };

            var textos = new VerticalStackLayout
            {
                Spacing = 1,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new Label
                    {
                        Text = item.Titulo,
                        FontSize = 16,
                        TextColor = Color.FromArgb("#23222B")
                    },
                    new Label
                    {
                        Text = item.Categoria,
                        FontSize = 13.5,
                        TextColor = Color.FromArgb("#6E6D7C")
                    }
                }
            };

            var btnSubir = new Label
            {
                Text = "⌃",
                FontSize = 17,
                TextColor = indice > 0 ? Color.FromArgb("#4A4954") : Color.FromArgb("#C8C7D4"),
                HorizontalOptions = LayoutOptions.Center,
                Padding = new Thickness(8, 0)
            };
            var tapSubir = new TapGestureRecognizer();
            tapSubir.Tapped += (_, _) => MoverOpcaoModal(indice, -1);
            btnSubir.GestureRecognizers.Add(tapSubir);

            var btnDescer = new Label
            {
                Text = "⌄",
                FontSize = 17,
                TextColor = indice < _opcoesEdicao.Count - 1 ? Color.FromArgb("#4A4954") : Color.FromArgb("#C8C7D4"),
                HorizontalOptions = LayoutOptions.Center,
                Padding = new Thickness(8, 0)
            };
            var tapDescer = new TapGestureRecognizer();
            tapDescer.Tapped += (_, _) => MoverOpcaoModal(indice, +1);
            btnDescer.GestureRecognizers.Add(tapDescer);

            var setas = new VerticalStackLayout
            {
                Spacing = -4,
                VerticalOptions = LayoutOptions.Center,
                Children = { btnSubir, btnDescer }
            };

            var linha = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(new GridLength(32)),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(new GridLength(36))
                },
                ColumnSpacing = 12,
                Padding = new Thickness(0, 10)
            };

            linha.Add(chkBox, 0, 0);
            linha.Add(textos, 1, 0);
            linha.Add(setas, 2, 0);

            var tapLinha = new TapGestureRecognizer();
            tapLinha.Tapped += (_, _) =>
            {
                if (_ocultarTodasEdicao) return;
                item.Selecionado = !item.Selecionado;
                RenderizarListaOpcoesModal();
            };
            chkBox.GestureRecognizers.Add(tapLinha);
            textos.GestureRecognizers.Add(tapLinha);

            lista.Children.Add(linha);
        }
    }

    private void MoverOpcaoModal(int indiceAtual, int direcao)
    {
        if (_ocultarTodasEdicao) return;
        var novoIndice = indiceAtual + direcao;
        if (novoIndice < 0 || novoIndice >= _opcoesEdicao.Count)
            return;

        var item = _opcoesEdicao[indiceAtual];
        _opcoesEdicao.RemoveAt(indiceAtual);
        _opcoesEdicao.Insert(novoIndice, item);
        RenderizarListaOpcoesModal();
    }

    private void OnSalvarConfigResumoClicked(object? sender, EventArgs e)
    {
        _ocultarTodasOpcoes = _ocultarTodasEdicao;
        _opcoes = _opcoesEdicao;
        SalvarConfiguracoesResumo();
        RenderizarCartoesResumo();

        if (ObterControlo<View>("painelConfigResumo") is View painel)
            painel.IsVisible = false;
    }

    private async void OnIr(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string rota || string.IsNullOrWhiteSpace(rota))
            return;

        try
        {
            if (rota.Equals("pedidos", StringComparison.OrdinalIgnoreCase)
                || rota.Equals(nameof(PedidosPage), StringComparison.OrdinalIgnoreCase)
                || rota.Contains("preferencia", StringComparison.OrdinalIgnoreCase))
            {
                await AbrirPedidosPageDiretoAsync();
                return;
            }

            var destino = rota.Equals("pecas", StringComparison.OrdinalIgnoreCase)
                ? nameof(CatalogoPecaPage)
                : rota;

            await Shell.Current.GoToAsync(destino);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navegação", $"Não foi possível abrir '{rota}': {ex.Message}", "OK");
        }
    }

    private async void OnNovoPedido(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(nameof(CriarPedidoPage));
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navegação", $"Não foi possível abrir CriarPedidoPage: {ex.Message}", "OK");
        }
    }

    private async void OnPedidosClicked(object? sender, EventArgs e)
    {
        await AbrirPedidosPageDiretoAsync();
    }

    private async Task AbrirPedidosPageDiretoAsync()
    {
        try
        {
            var service = ObterServico();
            var paginaPedidos = service is not null ? new PedidosPage(service) : new PedidosPage();

            if (Navigation is not null)
                await Navigation.PushAsync(paginaPedidos);
            else if (Shell.Current is not null)
                await Shell.Current.GoToAsync(nameof(PedidosPage));
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navegação", $"Não foi possível abrir PedidosPage: {ex.Message}", "OK");
        }
    }
}