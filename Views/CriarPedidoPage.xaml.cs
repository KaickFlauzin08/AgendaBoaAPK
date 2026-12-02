using System.Globalization;
using System.Text.Json;
using AgendaBoaAPK.Services;
using AgendaBoaAPK.ViewModels;
using Microsoft.Maui.Controls.Shapes;

namespace AgendaBoaAPK.Views;

public partial class CriarPedidoPage : ContentPage, IQueryAttributable
{
    private readonly record struct SituacaoOpcao(string Nome, Color Cor);

    private const string ChaveSituacoesAtivasPrefs = "AgendaBoa_SituacoesPedidoAtivas_v1";
    private const string ChaveItensCustomStatusPrefs = "AgendaBoa_PedidosPref_CustomItens_v1_status";

    private static readonly SituacaoOpcao[] SituacoesPedido =
    [
        new("Pendente", Color.FromArgb("#E89B2D")),
        new("Aguardando aprovação", Color.FromArgb("#E89B2D")),
        new("Aprovado", Color.FromArgb("#4A89DC")),
        new("Em andamento", Color.FromArgb("#4A89DC")),
        new("Aguardando pagamento", Color.FromArgb("#4A89DC")),
        new("Enviado", Color.FromArgb("#4A89DC")),
        new("Concluído", Color.FromArgb("#4CAF6A")),
        new("Garantia", Color.FromArgb("#4CAF6A")),
        new("Cancelado", Color.FromArgb("#D9534F"))
    ];

    private LocalDataService? _service;
    private CriarPedidoViewModel? _viewModel;
    private readonly List<decimal> _valoresServicos = new();
    private readonly List<decimal> _valoresPecas = new();
    private string _situacaoSelecionada = "Pendente";
    private readonly Dictionary<string, Border> _linhasSituacao = new();

    public CriarPedidoPage()
    {
        InitializeComponent();
        MontarListaSituacoes();
        Escrever("lblNumero", $"Pedido n. 001-{DateTime.Now.Year}");
        Escrever("lblData", DateTime.Now.ToString("dd/MM/yyyy"));
        RecalcularTotal();
    }

    public CriarPedidoPage(LocalDataService service, CriarPedidoViewModel viewModel) : this()
    {
        _service = service;
        _viewModel = viewModel;
        BindingContext = _viewModel;

        if (_viewModel is not null)
        {
            Escrever("lblNumero", _viewModel.NumeroPedido);
            Escrever("lblData", _viewModel.DataEmissao);
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        MontarListaSituacoes();
    }

    private List<SituacaoOpcao> ObterTodasSituacoes()
    {
        var resultado = new List<SituacaoOpcao>(SituacoesPedido);
        var extras = new List<string>();

        try
        {
            var ativosJson = Preferences.Default.Get(ChaveSituacoesAtivasPrefs, string.Empty);
            if (!string.IsNullOrWhiteSpace(ativosJson))
            {
                var ativos = JsonSerializer.Deserialize<List<string>>(ativosJson);
                if (ativos is not null)
                    extras.AddRange(ativos.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()));
            }
        }
        catch
        {
            // ignora falha de leitura de preferências
        }

        try
        {
            var customJson = Preferences.Default.Get(ChaveItensCustomStatusPrefs, string.Empty);
            if (!string.IsNullOrWhiteSpace(customJson))
            {
                using var doc = JsonDocument.Parse(customJson);
                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in doc.RootElement.EnumerateArray())
                    {
                        var marcado = !el.TryGetProperty("Marcado", out var propMarcado) || propMarcado.GetBoolean();
                        if (marcado && el.TryGetProperty("Texto", out var propTexto))
                        {
                            var nome = propTexto.GetString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(nome))
                                extras.Add(nome);
                        }
                    }
                }
            }
        }
        catch
        {
            // ignora falha de leitura de itens personalizados
        }

        foreach (var nomeExtra in extras.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!resultado.Any(x => string.Equals(x.Nome, nomeExtra, StringComparison.OrdinalIgnoreCase)))
                resultado.Add(new SituacaoOpcao(nomeExtra, Color.FromArgb("#5B55B8")));
        }

        return resultado;
    }

    private void MontarListaSituacoes()
    {
        if (this.FindByName("listaSituacoesPedido") is not VerticalStackLayout container) return;

        container.Children.Clear();
        _linhasSituacao.Clear();

        var opcoes = ObterTodasSituacoes();

        foreach (var op in opcoes)
        {
            var bolinha = new Border
            {
                WidthRequest = 14,
                HeightRequest = 14,
                BackgroundColor = op.Cor,
                Stroke = Colors.Transparent,
                VerticalOptions = LayoutOptions.Center,
                StrokeShape = new RoundRectangle { CornerRadius = 7 }
            };

            var lbl = new Label
            {
                Text = op.Nome,
                FontSize = 17,
                TextColor = (Color?)Application.Current?.Resources["CorTexto"] ?? Colors.Black,
                VerticalOptions = LayoutOptions.Center
            };

            var conteudo = new HorizontalStackLayout
            {
                Spacing = 14,
                VerticalOptions = LayoutOptions.Center,
                Children = { bolinha, lbl }
            };

            var linha = new Border
            {
                Padding = new Thickness(14, 13),
                Stroke = Colors.Transparent,
                BackgroundColor = Colors.Transparent,
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                Content = conteudo
            };

            var nomeAtual = op.Nome;
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await ConfirmarSituacaoESalvarAsync(nomeAtual);
            linha.GestureRecognizers.Add(tap);

            _linhasSituacao[op.Nome] = linha;
            container.Children.Add(linha);
        }

        AtualizarDestaqueSituacao();
    }

    private void AtualizarDestaqueSituacao()
    {
        var destaque = (Color?)Application.Current?.Resources["CorBadgeFundo"] ?? Color.FromArgb("#ECE8FA");

        foreach (var par in _linhasSituacao)
        {
            var selecionada = string.Equals(par.Key, _situacaoSelecionada, StringComparison.OrdinalIgnoreCase);
            par.Value.BackgroundColor = selecionada ? destaque : Colors.Transparent;
        }
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("ServicosPedidoConfirmados", out var listaServObj) && listaServObj is IEnumerable<Models.ServicoItem> listaServicos)
        {
            foreach (var servico in listaServicos)
                AdicionarItem(this.FindByName("listaServicos") as VerticalStackLayout, servico.Nome, servico.Valor, isPeca: false);

            query.Remove("ServicosPedidoConfirmados");
        }

        if (query.TryGetValue("ServicoSelecionado", out var objServ) && objServ is Models.ServicoItem servicoUnico)
        {
            AdicionarItem(this.FindByName("listaServicos") as VerticalStackLayout, servicoUnico.Nome, servicoUnico.Valor, isPeca: false);
            query.Remove("ServicoSelecionado");
        }

        if (query.TryGetValue("PecasPedidoConfirmadas", out var listaPecasObj) && listaPecasObj is IEnumerable<Models.PecaItem> listaPecas)
        {
            foreach (var peca in listaPecas)
                AdicionarItem(this.FindByName("listaPecas") as VerticalStackLayout, peca.Nome, peca.Valor, isPeca: true);

            query.Remove("PecasPedidoConfirmadas");
        }

        if (query.TryGetValue("PecaSelecionada", out var objPeca) && objPeca is Models.PecaItem pecaUnica)
        {
            AdicionarItem(this.FindByName("listaPecas") as VerticalStackLayout, pecaUnica.Nome, pecaUnica.Valor, isPeca: true);
            query.Remove("PecaSelecionada");
        }
    }

    private LocalDataService? ObterServico() =>
        _service ??= Handler?.MauiContext?.Services.GetService<LocalDataService>()
            ?? Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();

    private async void OnFechar(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");

    private async void OnEditarNumero(object? sender, TappedEventArgs e)
    {
        var atual = (this.FindByName("lblNumero") as Label)?.Text ?? $"Pedido n. 001-{DateTime.Now.Year}";
        var novo = await DisplayPromptAsync("Número do pedido", "Informe o número:", "OK", "Cancelar", initialValue: atual);
        if (!string.IsNullOrWhiteSpace(novo))
        {
            var limpo = novo.Trim();
            Escrever("lblNumero", limpo);
            if (_viewModel is not null)
                _viewModel.NumeroPedido = limpo;
        }
    }

    private async void OnCliente(object? sender, TappedEventArgs e)
    {
        var servico = ObterServico();
        if (servico is null)
        {
            await DisplayAlert("Cliente", "Serviço de dados não encontrado.", "OK");
            return;
        }

        var clientes = await servico.GetClientesAsync();
        if (clientes.Count == 0)
        {
            await DisplayAlert("Cliente", "Nenhum cliente cadastrado no banco local ainda.", "OK");
            return;
        }

        var nomes = clientes.Select(c => c.Nome).ToArray();
        var escolha = await DisplayActionSheet("Selecione um cliente", "Cancelar", null, nomes);
        if (string.IsNullOrWhiteSpace(escolha) || escolha == "Cancelar")
            return;

        var selecionado = clientes.FirstOrDefault(c => c.Nome == escolha);
        if (selecionado is not null)
        {
            if (_viewModel is not null)
                _viewModel.ClienteSelecionado = selecionado;

            if (this.FindByName("lblCliente") is Label lblCliente)
            {
                lblCliente.Text = selecionado.Nome;
                lblCliente.TextColor = (Color?)Application.Current?.Resources["CorTexto"] ?? Colors.Black;
            }
        }
    }

    private void OnToggleCompromisso(object? sender, TappedEventArgs e)
    {
        if (this.FindByName("painelCompromisso") is View painel)
        {
            painel.IsVisible = !painel.IsVisible;
            if (_viewModel is not null)
                _viewModel.TemCompromisso = painel.IsVisible;
        }
    }

    private async void OnAddServico(object? sender, TappedEventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(nameof(ServicosPedidoPage));
        }
        catch (Exception ex)
        {
            await DisplayAlert("Serviços", $"Não foi possível abrir a tela de serviços: {ex.Message}", "OK");
        }
    }

    private async void OnAddPeca(object? sender, TappedEventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(nameof(PecasPedidoPage));
        }
        catch (Exception ex)
        {
            await DisplayAlert("Peças", $"Não foi possível abrir a tela de peças: {ex.Message}", "OK");
        }
    }

    private void AdicionarItem(VerticalStackLayout? container, string nome, decimal valor, bool isPeca)
    {
        if (isPeca)
            _valoresPecas.Add(valor);
        else
            _valoresServicos.Add(valor);

        _viewModel?.AdicionarItem(nome, valor);

        container?.Children.Add(new Label
        {
            Text = $"• {nome} — R$ {valor:F2}",
            FontSize = 16,
            TextColor = (Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray,
            Margin = new Thickness(44, 2, 0, 2)
        });

        RecalcularTotal();
    }

    private void OnToggleDesconto(object? sender, TappedEventArgs e) => AlternarVisibilidade("painelDesconto");
    private void OnToggleEntrega(object? sender, TappedEventArgs e) => AlternarVisibilidade("painelEntrega");
    private void OnToggleOutrasTaxas(object? sender, TappedEventArgs e) => AlternarVisibilidade("painelOutrasTaxas");
    private void OnToggleCondicoes(object? sender, TappedEventArgs e) => AlternarVisibilidade("painelCondicoes");
    private void OnToggleGarantia(object? sender, TappedEventArgs e) => AlternarVisibilidade("painelGarantia");
    private void OnToggleAnotacoes(object? sender, TappedEventArgs e) => AlternarVisibilidade("painelAnotacoes");

    private void AlternarVisibilidade(string nomePainel)
    {
        if (this.FindByName(nomePainel) is View painel)
            painel.IsVisible = !painel.IsVisible;
    }

    private void OnValorAlterado(object? sender, TextChangedEventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.DescontoTexto = (this.FindByName("txtDesconto") as Entry)?.Text ?? string.Empty;
            _viewModel.TaxaEntregaTexto = (this.FindByName("txtEntrega") as Entry)?.Text ?? string.Empty;
            _viewModel.OutrasTaxasTexto = (this.FindByName("txtOutrasTaxas") as Entry)?.Text ?? string.Empty;
        }

        RecalcularTotal();
    }

    private decimal CalcularTotalAtual(out decimal totalServicos, out decimal totalPecas)
    {
        totalServicos = _valoresServicos.Sum();
        totalPecas = _valoresPecas.Sum();
        var subtotal = totalServicos + totalPecas;

        TryParseDecimal((this.FindByName("txtDesconto") as Entry)?.Text, out var desconto);
        TryParseDecimal((this.FindByName("txtEntrega") as Entry)?.Text, out var entrega);
        TryParseDecimal((this.FindByName("txtOutrasTaxas") as Entry)?.Text, out var outras);

        var total = subtotal - desconto + entrega + outras;
        return total < 0 ? 0 : total;
    }

    private void RecalcularTotal()
    {
        var total = CalcularTotalAtual(out _, out _);
        Escrever("lblTotal", $"R$ {total:F2}");
    }

    private async void OnMeioPagamento(object? sender, TappedEventArgs e)
    {
        var opcoes = new[] { "Pix", "Dinheiro", "Cartão", "Transferência bancária", "Boleto", "Cheque" };
        var escolha = await DisplayActionSheet("Meio de pagamento", "Cancelar", null, opcoes);
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar")
        {
            Escrever("lblMeioPagamento", escolha);
            if (_viewModel is not null)
                _viewModel.MeioPagamento = escolha;
        }
    }

    private async void OnInserirFoto(object? sender, TappedEventArgs e)
    {
        try
        {
            var foto = await MediaPicker.Default.PickPhotoAsync();
            if (foto is null) return;

            if (_viewModel is not null)
                _viewModel.CaminhoFoto = foto.FullPath;

            if (this.FindByName("imgFotoPreview") is Image img)
            {
                img.Source = ImageSource.FromFile(foto.FullPath);
                img.IsVisible = true;
            }

            Escrever("lblFoto", "Foto selecionada");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Foto", $"Não foi possível abrir a foto: {ex.Message}", "OK");
        }
    }

    private void OnSalvar(object? sender, EventArgs e)
    {
        MontarListaSituacoes();
        if (this.FindByName("painelSituacaoPedido") is View painel)
            painel.IsVisible = true;
    }

    private void OnFecharSituacaoPedido(object? sender, TappedEventArgs e)
    {
        if (this.FindByName("painelSituacaoPedido") is View painel)
            painel.IsVisible = false;
    }

    private async Task ConfirmarSituacaoESalvarAsync(string situacao)
    {
        _situacaoSelecionada = situacao;
        AtualizarDestaqueSituacao();

        if (this.FindByName("painelSituacaoPedido") is View painel)
            painel.IsVisible = false;

        var numero = (this.FindByName("lblNumero") as Label)?.Text ?? $"Pedido n. 001-{DateTime.Now.Year}";
        var data = (this.FindByName("lblData") as Label)?.Text ?? DateTime.Now.ToString("dd/MM/yyyy");
        var clienteTexto = (this.FindByName("lblCliente") as Label)?.Text;
        var referencia = (this.FindByName("txtReferencia") as Entry)?.Text;
        var meio = (this.FindByName("lblMeioPagamento") as Label)?.Text ?? "Boleto, transferência bancária, dinheiro, cheque, cartão, Pix";
        var total = CalcularTotalAtual(out var totalServicos, out var totalPecas);

        var servico = ObterServico();
        if (servico is not null)
        {
            var descricao = !string.IsNullOrWhiteSpace(referencia)
                ? referencia.Trim()
                : (!string.IsNullOrWhiteSpace(clienteTexto) && clienteTexto != "Selecione ou adicione um cliente"
                    ? $"{numero} — {clienteTexto}"
                    : numero);

            await servico.SalvarRecebimentoAsync(
                _viewModel?.ClienteSelecionado?.Id,
                descricao,
                total,
                DateTime.Now,
                meio,
                _situacaoSelecionada);
        }

        try
        {
            await Shell.Current.GoToAsync(nameof(DetalhePedidoPage), new Dictionary<string, object>
            {
                ["NumeroPedido"] = numero,
                ["DataEmissao"] = data,
                ["SituacaoPedido"] = _situacaoSelecionada,
                ["MeioPagamento"] = meio,
                ["ValorTotal"] = total,
                ["ValorServicos"] = totalServicos,
                ["ValorPecas"] = totalPecas
            });
        }
        catch
        {
            await Shell.Current.GoToAsync("..");
        }
    }

    private static bool TryParseDecimal(string? texto, out decimal valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto)) return false;
        var limpo = texto.Trim().Replace("R$", "").Trim().Replace(",", ".");
        return decimal.TryParse(limpo, NumberStyles.Any, CultureInfo.InvariantCulture, out valor);
    }

    private void Escrever(string nome, string texto)
    {
        if (this.FindByName(nome) is Label etiqueta)
            etiqueta.Text = texto;
    }

    private void OnAlternar(object? sender, TappedEventArgs e)
    {
        switch (e.Parameter as string)
        {
            case "1": Alternar("corpoCompromissos", "setaCompromissos"); break;
            case "2": Alternar("corpoPedido", "setaPedido"); break;
            case "3": Alternar("corpoDetalhes", "setaDetalhes"); break;
        }
    }

    private void Alternar(string nomeCorpo, string nomeSeta)
    {
        if (this.FindByName(nomeCorpo) is not View corpo) return;
        corpo.IsVisible = !corpo.IsVisible;
        if (this.FindByName(nomeSeta) is Label seta)
            seta.Text = corpo.IsVisible ? "˄" : "˅";
    }
}