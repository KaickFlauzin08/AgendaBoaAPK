using System.Globalization;
using System.Text.Json;
using AgendaBoaAPK.Models;
using AgendaBoaAPK.Services;

namespace AgendaBoaAPK.Views;

public partial class DetalhePedidoPage : ContentPage, IQueryAttributable
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly Color CorBotaoClaro = Color.FromArgb("#DDD9EE");

    private const string ChaveSituacoesAtivasPrefs = "AgendaBoa_SituacoesPedidoAtivas_v1";
    private const string ChaveItensCustomStatusPrefs = "AgendaBoa_PedidosPref_CustomItens_v1_status";

    private LocalDataService? _service;
    private string _situacao = "Pendente";
    private decimal _valorTotal;
    private decimal _valorServicos;
    private decimal _valorPecas;
    private decimal _recebido;
    private decimal _custosPagos;
    private string _alvoData = string.Empty;
    private bool _veioDoFinanceiro;

    private readonly DonutRecebido _donut = new();

    public DetalhePedidoPage()
    {
        InitializeComponent();
        if (this.FindByName("graficoRecebido") is GraphicsView grafico) grafico.Drawable = _donut;
        SincronizarCodigoPedidoModais();
        AtualizarValoresTela();
        AtualizarEstadoBotaoCusto();
        AtualizarEstadoBotaoRecebimento();
        AtualizarEstadoBotaoCompromisso();
    }

    public DetalhePedidoPage(LocalDataService service) : this()
    {
        _service = service;
    }

    private LocalDataService? ObterServico() =>
        _service ??= Handler?.MauiContext?.Services.GetService<LocalDataService>()
            ?? Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();

    private Color ObterCorBotaoForte() =>
        (Color?)Application.Current?.Resources["CorBotaoPrincipal"] ?? Color.FromArgb("#4A3B8C");

    private static string FormatarMoeda(decimal valor) =>
        string.Format(PtBr, "R$ {0:N2}", valor);

    private static string[] ObterOpcoesSituacaoCompletas()
    {
        var padroes = new List<string>
        {
            "Pendente",
            "Aguardando aprovação",
            "Aprovado",
            "Em andamento",
            "Aguardando pagamento",
            "Enviado",
            "Concluído",
            "Garantia",
            "Cancelado"
        };

        try
        {
            var ativosJson = Preferences.Default.Get(ChaveSituacoesAtivasPrefs, string.Empty);
            if (!string.IsNullOrWhiteSpace(ativosJson))
            {
                var ativos = JsonSerializer.Deserialize<List<string>>(ativosJson);
                if (ativos is not null)
                {
                    foreach (var s in ativos.Where(x => !string.IsNullOrWhiteSpace(x)))
                    {
                        var limpo = s.Trim();
                        if (!padroes.Any(p => string.Equals(p, limpo, StringComparison.OrdinalIgnoreCase)))
                            padroes.Add(limpo);
                    }
                }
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
                            var limpo = propTexto.GetString()?.Trim();
                            if (!string.IsNullOrWhiteSpace(limpo) &&
                                !padroes.Any(p => string.Equals(p, limpo, StringComparison.OrdinalIgnoreCase)))
                            {
                                padroes.Add(limpo);
                            }
                        }
                    }
                }
            }
        }
        catch
        {
            // ignora falha de leitura de itens personalizados
        }

        return padroes.ToArray();
    }

    private void SincronizarCodigoPedidoModais()
    {
        var titulo = (this.FindByName("lblTituloPedido") as Label)?.Text ?? string.Format(PtBr, "Pedido n. 001-{0}", DateTime.Now.Year);
        var codigo = titulo.Replace("Pedido n.", "", StringComparison.OrdinalIgnoreCase).Trim();
        if (string.IsNullOrWhiteSpace(codigo))
            codigo = string.Format(PtBr, "001-{0}", DateTime.Now.Year);

        if (this.FindByName("lblCodigoPedidoCusto") is Label c1) c1.Text = codigo;
        if (this.FindByName("lblCodigoPedidoReceb") is Label c2) c2.Text = codigo;
        if (this.FindByName("lblCodigoPedidoCompromisso") is Label c3) c3.Text = codigo;
    }

    private async Task AlterarCodigoPedidoAsync(string nomeLabel)
    {
        var atual = (this.FindByName(nomeLabel) as Label)?.Text ?? string.Format(PtBr, "001-{0}", DateTime.Now.Year);
        var servico = ObterServico();

        if (servico is not null)
        {
            var pedidos = await servico.GetPedidosAsync();
            if (pedidos.Count > 0)
            {
                var opcoes = pedidos
                    .Select(p => string.Format(PtBr, "{0:000}-{1} — {2}", p.Id, DateTime.Now.Year, p.ClienteNome))
                    .Append("Digitar manualmente...")
                    .ToArray();

                var escolha = await DisplayActionSheetAsync("Selecione o pedido", "Cancelar", null, opcoes);
                if (string.IsNullOrWhiteSpace(escolha) || escolha == "Cancelar") return;

                if (escolha != "Digitar manualmente...")
                {
                    var codigoEscolhido = escolha.Split('—')[0].Trim();
                    if (this.FindByName(nomeLabel) is Label lblLista)
                        lblLista.Text = codigoEscolhido;
                    return;
                }
            }
        }

        var digitado = await DisplayPromptAsync("Pedido", "Informe o número do pedido:", "OK", "Cancelar", initialValue: atual);
        if (!string.IsNullOrWhiteSpace(digitado) && this.FindByName(nomeLabel) is Label lbl)
            lbl.Text = digitado.Trim();
    }

    private void AbrirSeletorData(string alvo, string? dataAtualTexto)
    {
        if (this.FindByName("pickerDataModal") is not DatePicker picker) return;

        _alvoData = alvo;
        if (!string.IsNullOrWhiteSpace(dataAtualTexto) && DateTime.TryParse(dataAtualTexto, PtBr, DateTimeStyles.None, out var parsed))
            picker.Date = parsed;
        else
            picker.Date = DateTime.Today;

        picker.Focus();
    }

    private void OnDataEscolhida(object? sender, DateChangedEventArgs e)
    {
        _alvoData = (sender as DatePicker)?.StyleId ?? string.Empty;
        OnDataModalSelecionada(sender, e);
    }

    private void OnDataModalSelecionada(object? sender, DateChangedEventArgs e)
    {
        var formatada = string.Format(PtBr, "{0:dd/MM/yyyy}", e.NewDate);
        switch (_alvoData)
        {
            case "vencimentoCusto":
                if (this.FindByName("lblVencimentoCusto") is Label vc) vc.Text = formatada;
                AtualizarEstadoBotaoCusto();
                break;
            case "pagamentoCusto":
                if (this.FindByName("lblDataPagamentoCusto") is Label pc) pc.Text = formatada;
                AtualizarEstadoBotaoCusto();
                break;
            case "dataRecebimento":
                if (this.FindByName("lblDataRecebimento") is Label dr) dr.Text = formatada;
                AtualizarEstadoBotaoRecebimento();
                break;
            case "dataCompromisso":
                if (this.FindByName("lblDataCompromisso") is Label dc) dc.Text = formatada;
                AtualizarEstadoBotaoCompromisso();
                break;
        }
    }

    private void AtualizarEstadoBotaoCusto()
    {
        if (this.FindByName("btnSalvarCusto") is not Button btn) return;

        var temValor = TryParseDecimalPtBr((this.FindByName("txtValorCusto") as Entry)?.Text, out var v) && v > 0;
        var temDescricao = !string.IsNullOrWhiteSpace((this.FindByName("txtDescricaoCusto") as Entry)?.Text);
        var temCliente = !string.IsNullOrWhiteSpace((this.FindByName("lblClienteCusto") as Label)?.Text)
            && (this.FindByName("lblClienteCusto") as Label)?.Text != "Cliente";
        var temMeio = !string.IsNullOrWhiteSpace((this.FindByName("lblMeioPagamentoCusto") as Label)?.Text)
            && (this.FindByName("lblMeioPagamentoCusto") as Label)?.Text != "Meio de pagamento";
        var temPagamento = !string.IsNullOrWhiteSpace((this.FindByName("lblDataPagamentoCusto") as Label)?.Text)
            && (this.FindByName("lblDataPagamentoCusto") as Label)?.Text != "Data do pagamento";

        var pronto = temValor || temDescricao || temCliente || temMeio || temPagamento;
        btn.BackgroundColor = pronto ? ObterCorBotaoForte() : CorBotaoClaro;
    }

    private void AtualizarEstadoBotaoRecebimento()
    {
        if (this.FindByName("btnSalvarRecebimento") is not Button btn) return;

        var temValor = TryParseDecimalPtBr((this.FindByName("txtValorRecebimento") as Entry)?.Text, out var v) && v > 0;
        var temRef = !string.IsNullOrWhiteSpace((this.FindByName("txtRefereSeRecebimento") as Entry)?.Text);
        var temCliente = !string.IsNullOrWhiteSpace((this.FindByName("lblClienteRecebimento") as Label)?.Text)
            && (this.FindByName("lblClienteRecebimento") as Label)?.Text != "Cliente";
        var temMeio = !string.IsNullOrWhiteSpace((this.FindByName("lblMeioPagamentoRecebimento") as Label)?.Text)
            && (this.FindByName("lblMeioPagamentoRecebimento") as Label)?.Text != "Meio de pagamento";

        var pronto = temValor || temRef || temCliente || temMeio;
        btn.BackgroundColor = pronto ? ObterCorBotaoForte() : CorBotaoClaro;
    }

    private void AtualizarEstadoBotaoCompromisso()
    {
        if (this.FindByName("btnSalvarCompromisso") is not Button btn) return;

        var temDesc = !string.IsNullOrWhiteSpace((this.FindByName("txtDescricaoCompromisso") as Entry)?.Text);
        var temStatus = !string.IsNullOrWhiteSpace((this.FindByName("lblStatusCompromisso") as Label)?.Text)
            && (this.FindByName("lblStatusCompromisso") as Label)?.Text != "Selecione um status";
        var temHora = !string.IsNullOrWhiteSpace((this.FindByName("lblHorarioCompromisso") as Label)?.Text)
            && (this.FindByName("lblHorarioCompromisso") as Label)?.Text != "Horário";
        var temCliente = !string.IsNullOrWhiteSpace((this.FindByName("lblClienteCompromisso") as Label)?.Text)
            && (this.FindByName("lblClienteCompromisso") as Label)?.Text != "Cliente";

        var pronto = temDesc || temStatus || temHora || temCliente;
        btn.BackgroundColor = pronto ? ObterCorBotaoForte() : CorBotaoClaro;
    }

    private void OnCampoCustoAlterado(object? sender, TextChangedEventArgs e) => AtualizarEstadoBotaoCusto();
    private void OnCampoRecebimentoAlterado(object? sender, TextChangedEventArgs e) => AtualizarEstadoBotaoRecebimento();
    private void OnCampoCompromissoAlterado(object? sender, TextChangedEventArgs e) => AtualizarEstadoBotaoCompromisso();

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var abrirRecebimento = false;
        if (query.TryGetValue("AbrirRecebimento", out var abrirObj))
        {
            abrirRecebimento = abrirObj is bool abrirBool && abrirBool;
            query.Remove("AbrirRecebimento");
        }

        if (query.TryGetValue("StatusRecebimento", out var statusObj) && statusObj is string statusRec && !string.IsNullOrWhiteSpace(statusRec))
        {
            if (this.FindByName("lblStatusRecebimento") is Label lblStatusRec)
                lblStatusRec.Text = statusRec;
            query.Remove("StatusRecebimento");
        }

        if (query.TryGetValue("NumeroPedido", out var numObj) && numObj is string num && !string.IsNullOrWhiteSpace(num))
        {
            if (this.FindByName("lblTituloPedido") is Label lblTit)
                lblTit.Text = num;
            query.Remove("NumeroPedido");
        }

        if (query.TryGetValue("DataEmissao", out var dataObj) && dataObj is string data && !string.IsNullOrWhiteSpace(data))
        {
            if (this.FindByName("lblDataPedido") is Label lblDt)
                lblDt.Text = data;
            if (this.FindByName("lblDataRecebimento") is Label lblDr)
                lblDr.Text = data;
            if (this.FindByName("lblDataCompromisso") is Label lblDc)
                lblDc.Text = data;
            if (this.FindByName("lblVencimentoCusto") is Label lblVc)
                lblVc.Text = data;
            query.Remove("DataEmissao");
        }

        if (query.TryGetValue("SituacaoPedido", out var sitObj) && sitObj is string sit && !string.IsNullOrWhiteSpace(sit))
        {
            _situacao = sit;
            query.Remove("SituacaoPedido");
        }

        if (query.TryGetValue("MeioPagamento", out var meioObj) && meioObj is string meio && !string.IsNullOrWhiteSpace(meio))
        {
            if (this.FindByName("lblMeiosPagamentoDetalhe") is Label lblMeio)
                lblMeio.Text = meio;
            query.Remove("MeioPagamento");
        }

        if (query.TryGetValue("ValorTotal", out var valObj))
        {
            _valorTotal = valObj switch
            {
                decimal d => d,
                double db => (decimal)db,
                string s when decimal.TryParse(s.Replace("R$", "").Trim().Replace(".", "").Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out var p) => p,
                _ => _valorTotal
            };
            query.Remove("ValorTotal");
        }

        if (query.TryGetValue("ValorServicos", out var servObj) && servObj is decimal dServ)
        {
            _valorServicos = dServ;
            query.Remove("ValorServicos");
        }

        if (query.TryGetValue("ValorPecas", out var pecaObj) && pecaObj is decimal dPeca)
        {
            _valorPecas = dPeca;
            query.Remove("ValorPecas");
        }

        if (_valorServicos == 0 && _valorPecas == 0 && _valorTotal > 0)
            _valorPecas = _valorTotal;

        SincronizarCodigoPedidoModais();
        AtualizarValoresTela();

        if (abrirRecebimento)
        {
            _veioDoFinanceiro = true;
            AbrirModalRecebimento();
        }
    }

    private void AtualizarValoresTela()
    {
        var fmtTotal = FormatarMoeda(_valorTotal);
        var fmtServ = FormatarMoeda(_valorServicos);
        var fmtPeca = FormatarMoeda(_valorPecas);
        var naoLancado = Math.Max(0m, _valorTotal - _recebido);
        var resultado = _recebido - _custosPagos;

        if (this.FindByName("lblSituacaoAtual") is Label s1) s1.Text = _situacao;
        if (this.FindByName("lblSituacaoFinanceiro") is Label s2) s2.Text = _situacao;
        if (this.FindByName("lblValorServicos") is Label vs) vs.Text = fmtServ;
        if (this.FindByName("lblValorPecas") is Label vp) vp.Text = fmtPeca;
        if (this.FindByName("lblTotalRodapePedido") is Label tr) tr.Text = fmtTotal;
        if (this.FindByName("lblFinValorTotal") is Label ft) ft.Text = fmtTotal;
        if (this.FindByName("lblRecebValorTotalPedido") is Label rv) rv.Text = fmtTotal;
        if (this.FindByName("lblFinValorNaoLancado") is Label fn) fn.Text = FormatarMoeda(naoLancado);
        if (this.FindByName("lblFinValorRecebido") is Label fr) fr.Text = FormatarMoeda(_recebido);

        var percentual = _valorTotal > 0 ? (double)(_recebido / _valorTotal * 100m) : 0d;
        percentual = Math.Clamp(percentual, 0d, 100d);
        _donut.Percentual = percentual;
        if (this.FindByName("lblPercentualCentro") is Label pc)
            pc.Text = string.Format(CultureInfo.InvariantCulture, "{0:0}%\nrecebido", percentual);
        if (this.FindByName("graficoRecebido") is GraphicsView g) g.Invalidate();
        if (this.FindByName("lblResultadoFinanceiro") is Label rf) rf.Text = FormatarMoeda(resultado);
    }

    private void SelecionarAba(string aba)
    {
        FecharTodosModais();

        var primaria = (Color?)Application.Current?.Resources["CorPrimaria"] ?? Colors.MediumPurple;
        var cinza = (Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray;

        var isPedido = aba == "pedido";
        var isAgenda = aba == "agenda";
        var isFinanceiro = aba == "financeiro";

        if (this.FindByName("painelTabPedido") is View pPed) pPed.IsVisible = isPedido;
        if (this.FindByName("painelTabAgenda") is View pAge) pAge.IsVisible = isAgenda;
        if (this.FindByName("painelTabFinanceiro") is View pFin) pFin.IsVisible = isFinanceiro;

        if (this.FindByName("rodapeTabPedido") is View rPed) rPed.IsVisible = isPedido;
        if (this.FindByName("rodapeTabAgenda") is View rAge) rAge.IsVisible = isAgenda;
        if (this.FindByName("rodapeTabFinanceiro") is View rFin) rFin.IsVisible = isFinanceiro;

        if (this.FindByName("lblTabPedido") is Label lPed) lPed.TextColor = isPedido ? primaria : cinza;
        if (this.FindByName("iconeTabPedido") is Label iPed) iPed.TextColor = isPedido ? primaria : cinza;
        if (this.FindByName("linhaTabPedido") is BoxView bPed) bPed.Color = isPedido ? primaria : Colors.Transparent;

        if (this.FindByName("lblTabAgenda") is Label lAge) lAge.TextColor = isAgenda ? primaria : cinza;
        if (this.FindByName("iconeTabAgenda") is Label iAge) iAge.TextColor = isAgenda ? primaria : cinza;
        if (this.FindByName("linhaTabAgenda") is BoxView bAge) bAge.Color = isAgenda ? primaria : Colors.Transparent;

        if (this.FindByName("lblTabFinanceiro") is Label lFin) lFin.TextColor = isFinanceiro ? primaria : cinza;
        if (this.FindByName("iconeTabFinanceiro") is Label iFin) iFin.TextColor = isFinanceiro ? primaria : cinza;
        if (this.FindByName("linhaTabFinanceiro") is BoxView bFin) bFin.Color = isFinanceiro ? primaria : Colors.Transparent;
    }

    private void FecharTodosModais()
    {
        if (this.FindByName("modalCusto") is View mc) mc.IsVisible = false;
        if (this.FindByName("modalRecebimento") is View mr) mr.IsVisible = false;
        if (this.FindByName("modalCompromisso") is View mp) mp.IsVisible = false;
        if (this.FindByName("modalDocumento") is View md) md.IsVisible = false;
    }

    private void OnAbaPedido(object? sender, TappedEventArgs e) => SelecionarAba("pedido");
    private void OnAbaAgenda(object? sender, TappedEventArgs e) => SelecionarAba("agenda");
    private void OnAbaFinanceiro(object? sender, TappedEventArgs e) => SelecionarAba("financeiro");

    private async void OnAlterarSituacao(object? sender, TappedEventArgs e)
    {
        var opcoes = ObterOpcoesSituacaoCompletas();
        var escolha = await DisplayActionSheetAsync("Qual é a situação do pedido?", "Cancelar", null, opcoes);
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar")
        {
            _situacao = escolha;
            AtualizarValoresTela();
        }
    }

    private void OnToggleSecaoPedido(object? sender, TappedEventArgs e)
    {
        if (this.FindByName("corpoSecaoPedido") is not View corpo) return;
        corpo.IsVisible = !corpo.IsVisible;
        if (this.FindByName("setaSecaoPedido") is Label seta)
            seta.Text = corpo.IsVisible ? "˄" : "˅";
    }

    private void OnToggleSecaoDetalhes(object? sender, TappedEventArgs e)
    {
        if (this.FindByName("corpoSecaoDetalhes") is not View corpo) return;
        corpo.IsVisible = !corpo.IsVisible;
        if (this.FindByName("setaSecaoDetalhes") is Label seta)
            seta.Text = corpo.IsVisible ? "˄" : "˅";
    }

    private async void OnAbrirServicos(object? sender, TappedEventArgs e) =>
        await Shell.Current.GoToAsync(nameof(ServicosPedidoPage));

    private async void OnAbrirPecas(object? sender, TappedEventArgs e) =>
        await Shell.Current.GoToAsync(nameof(PecasPedidoPage));

    // --- GERAR DOCUMENTO ---
    private void OnGerarDocumento(object? sender, EventArgs e)
    {
        if (this.FindByName("modalDocumento") is View m) m.IsVisible = true;
    }

    private void OnFecharModalDocumento(object? sender, TappedEventArgs e)
    {
        if (this.FindByName("modalDocumento") is View m) m.IsVisible = false;
    }

    private DocumentoModel MontarDocumento(string tipo)
    {
        var titulo = (this.FindByName("lblTituloPedido") as Label)?.Text ?? "";
        var codigo = titulo.Replace("Pedido n.", "", StringComparison.OrdinalIgnoreCase).Trim();

        var modelo = new DocumentoModel
        {
            Tipo = tipo,
            Codigo = codigo,
            Email = (this.FindByName("lblResponsavel") as Label)?.Text ?? "",
            Data = (this.FindByName("lblDataPedido") as Label)?.Text ?? string.Format(PtBr, "{0:dd/MM/yyyy}", DateTime.Now),
            MeiosPagamento = (this.FindByName("lblMeiosPagamentoDetalhe") as Label)?.Text ?? "",
            TotalServicos = _valorServicos,
            TotalPecas = _valorPecas,
            Total = _valorTotal
        };

        if (_valorServicos > 0) modelo.Servicos.Add(new DocItem { Descricao = "Serviços", Preco = _valorServicos });
        if (_valorPecas > 0) modelo.Pecas.Add(new DocItem { Descricao = "Peças", Preco = _valorPecas });
        return modelo;
    }

    private async void OnEscolherDocumento(object? sender, TappedEventArgs e)
    {
        try
        {
            var tipo = e.Parameter as string ?? "Documento";
            if (this.FindByName("modalDocumento") is View m) m.IsVisible = false;

            try { Routing.RegisterRoute("documento", typeof(DocumentoPage)); }
            catch (ArgumentException) { }

            await Shell.Current.GoToAsync("documento", new Dictionary<string, object>
            {
                ["Documento"] = MontarDocumento(tipo)
            });
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Documento", "Não foi possível abrir o documento:\n" + ex.GetType().Name + ": " + ex.Message, "OK");
        }
    }

    // --- COMPROMISSO ---
    private void OnNovoCompromisso(object? sender, EventArgs e)
    {
        SincronizarCodigoPedidoModais();
        AtualizarEstadoBotaoCompromisso();
        if (this.FindByName("modalCompromisso") is View m) m.IsVisible = true;
    }

    private void OnFecharModalCompromisso(object? sender, TappedEventArgs e)
    {
        if (this.FindByName("modalCompromisso") is View m) m.IsVisible = false;
    }

    private async void OnSelecionarStatusCompromisso(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync("Status do compromisso", "Cancelar", null, "Agendado", "Confirmado", "Realizado", "Cancelado");
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar" && this.FindByName("lblStatusCompromisso") is Label lbl)
        {
            lbl.Text = escolha;
            lbl.TextColor = (Color?)Application.Current?.Resources["CorTexto"] ?? Colors.Black;
            AtualizarEstadoBotaoCompromisso();
        }
    }

    private void OnSelecionarDataCompromisso(object? sender, TappedEventArgs e) =>
        AbrirSeletorData("dataCompromisso", (this.FindByName("lblDataCompromisso") as Label)?.Text);

    private async void OnDefinirHorarioCompromisso(object? sender, TappedEventArgs e)
    {
        var hora = await DisplayPromptAsync("Horário", "Informe o horário (ex.: 14:30):", "OK", "Cancelar", initialValue: "09:00");
        if (!string.IsNullOrWhiteSpace(hora) && this.FindByName("lblHorarioCompromisso") is Label lbl)
        {
            lbl.Text = hora.Trim();
            AtualizarEstadoBotaoCompromisso();
        }
    }

    private async void OnSelecionarLembreteCompromisso(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync("Lembrete", "Cancelar", null, "No horário", "15 min antes", "1 hora antes", "1 dia antes");
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar" && this.FindByName("lblLembreteCompromisso") is Label lbl)
            lbl.Text = escolha;
    }

    private async void OnAlterarPedidoCompromisso(object? sender, TappedEventArgs e) =>
        await AlterarCodigoPedidoAsync("lblCodigoPedidoCompromisso");

    private async void OnSelecionarClienteCompromisso(object? sender, TappedEventArgs e)
    {
        var servico = ObterServico();
        if (servico is null) return;
        var clientes = await servico.GetClientesAsync();
        if (clientes.Count == 0) return;

        var escolha = await DisplayActionSheetAsync("Cliente", "Cancelar", null, clientes.Select(c => c.Nome).ToArray());
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar" && this.FindByName("lblClienteCompromisso") is Label lbl)
        {
            lbl.Text = escolha;
            AtualizarEstadoBotaoCompromisso();
        }
    }

    private async void OnEditarEnderecoCompromisso(object? sender, TappedEventArgs e)
    {
        var atual = (this.FindByName("lblEnderecoCompromisso") as Label)?.Text ?? string.Empty;
        var novo = await DisplayPromptAsync("Endereço do compromisso", "Informe o endereço:", "OK", "Cancelar", initialValue: atual);
        if (!string.IsNullOrWhiteSpace(novo) && this.FindByName("lblEnderecoCompromisso") is Label lbl)
            lbl.Text = novo.Trim();
    }

    private void OnConfirmarSalvarCompromisso(object? sender, EventArgs e)
    {
        var desc = (this.FindByName("txtDescricaoCompromisso") as Entry)?.Text?.Trim();
        var data = (this.FindByName("lblDataCompromisso") as Label)?.Text ?? string.Format(PtBr, "{0:dd/MM/yyyy}", DateTime.Now);
        var hora = (this.FindByName("lblHorarioCompromisso") as Label)?.Text;

        if (!string.IsNullOrWhiteSpace(desc) && this.FindByName("listaCompromissosDetalhe") is VerticalStackLayout lista)
        {
            var textoHora = !string.IsNullOrWhiteSpace(hora) && hora != "Horário" ? string.Format(PtBr, " às {0}", hora) : string.Empty;
            lista.Children.Add(new Label
            {
                Text = string.Format(PtBr, "• {0} ({1}{2})", desc, data, textoHora),
                FontSize = 15,
                TextColor = (Color?)Application.Current?.Resources["CorTexto"] ?? Colors.Black
            });
        }

        if (this.FindByName("txtDescricaoCompromisso") is Entry txt) txt.Text = string.Empty;
        AtualizarEstadoBotaoCompromisso();
        if (this.FindByName("modalCompromisso") is View m) m.IsVisible = false;
    }

    // --- RECEBIMENTO ---
    private void OnLancarRecebimento(object? sender, TappedEventArgs e) => AbrirModalRecebimento();

    private void AbrirModalRecebimento()
    {
        SincronizarCodigoPedidoModais();
        AtualizarValoresTela();
        AtualizarEstadoBotaoRecebimento();
        if (this.FindByName("modalRecebimento") is View m) m.IsVisible = true;
    }

    private async void OnFecharModalRecebimento(object? sender, TappedEventArgs e)
    {
        if (this.FindByName("modalRecebimento") is View m) m.IsVisible = false;
        await VoltarSeVeioDoFinanceiroAsync();
    }

    private async Task VoltarSeVeioDoFinanceiroAsync()
    {
        if (!_veioDoFinanceiro) return;
        _veioDoFinanceiro = false;

        try { await Shell.Current.GoToAsync(".."); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Erro ao voltar ao Financeiro: {ex.Message}"); }
    }

    private async void OnSelecionarStatusRecebimento(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync("Situação do recebimento", "Cancelar", null, "Recebido", "Pendente", "Atrasado");
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar" && this.FindByName("lblStatusRecebimento") is Label lbl)
            lbl.Text = escolha;
    }

    private void OnSelecionarDataRecebimento(object? sender, TappedEventArgs e) =>
        AbrirSeletorData("dataRecebimento", (this.FindByName("lblDataRecebimento") as Label)?.Text);

    private async void OnAlterarPedidoRecebimento(object? sender, TappedEventArgs e) =>
        await AlterarCodigoPedidoAsync("lblCodigoPedidoReceb");

    private async void OnSelecionarClienteRecebimento(object? sender, TappedEventArgs e)
    {
        var servico = ObterServico();
        if (servico is null) return;
        var clientes = await servico.GetClientesAsync();
        if (clientes.Count == 0) return;

        var escolha = await DisplayActionSheetAsync("Cliente", "Cancelar", null, clientes.Select(c => c.Nome).ToArray());
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar" && this.FindByName("lblClienteRecebimento") is Label lbl)
        {
            lbl.Text = escolha;
            AtualizarEstadoBotaoRecebimento();
        }
    }

    private async void OnSelecionarMeioPagamentoRecebimento(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync("Meio de pagamento", "Cancelar", null, "Pix", "Dinheiro", "Cartão de crédito", "Cartão de débito", "Transferência bancária", "Boleto");
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar" && this.FindByName("lblMeioPagamentoRecebimento") is Label lbl)
        {
            lbl.Text = escolha;
            AtualizarEstadoBotaoRecebimento();
        }
    }

    private async void OnConfirmarSalvarRecebimento(object? sender, EventArgs e)
    {
        var textoValor = (this.FindByName("txtValorRecebimento") as Entry)?.Text;
        if (!TryParseDecimalPtBr(textoValor, out var valor) || valor <= 0)
        {
            await DisplayAlertAsync("Recebimento", "Informe um valor válido.", "OK");
            return;
        }

        _recebido += valor;
        var refTexto = (this.FindByName("txtRefereSeRecebimento") as Entry)?.Text?.Trim();
        var meio = (this.FindByName("lblMeioPagamentoRecebimento") as Label)?.Text;
        var meioFinal = string.IsNullOrWhiteSpace(meio) || meio == "Meio de pagamento" ? "Pix" : meio;
        var statusRec = (this.FindByName("lblStatusRecebimento") as Label)?.Text ?? "Recebido";

        if (this.FindByName("lblSemPagamentos") is Label lbl)
        {
            var detalhe = string.IsNullOrWhiteSpace(refTexto) ? meioFinal : string.Format(PtBr, "{0} ({1})", refTexto, meioFinal);
            lbl.Text = string.Format(PtBr, "Recebido: {0} — {1}", FormatarMoeda(_recebido), detalhe);
        }

        AtualizarValoresTela();

        var servico = ObterServico();
        if (servico is not null)
        {
            var desc = (this.FindByName("lblTituloPedido") as Label)?.Text ?? "Pedido";
            if (!string.IsNullOrWhiteSpace(refTexto))
                desc = string.Format(PtBr, "{0} — {1}", desc, refTexto);

            await servico.SalvarRecebimentoAsync(null, desc, valor, DateTime.Now, meioFinal, statusRec);
        }

        if (this.FindByName("txtValorRecebimento") is Entry v) v.Text = string.Empty;
        if (this.FindByName("txtRefereSeRecebimento") is Entry r) r.Text = string.Empty;
        if (this.FindByName("txtInfoAdicionaisRecebimento") is Entry i) i.Text = string.Empty;
        if (this.FindByName("txtAnotacoesRecebimento") is Editor a) a.Text = string.Empty;
        AtualizarEstadoBotaoRecebimento();
        if (this.FindByName("modalRecebimento") is View m) m.IsVisible = false;
        await VoltarSeVeioDoFinanceiroAsync();
    }

    // --- CUSTO ---
    private void OnLancarCusto(object? sender, TappedEventArgs e)
    {
        SincronizarCodigoPedidoModais();
        AtualizarEstadoBotaoCusto();
        if (this.FindByName("modalCusto") is View m) m.IsVisible = true;
    }

    private void OnFecharModalCusto(object? sender, TappedEventArgs e)
    {
        if (this.FindByName("modalCusto") is View m) m.IsVisible = false;
    }

    private async void OnSelecionarStatusCusto(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync("Situação do custo", "Cancelar", null, "Pago", "Pendente", "Atrasado");
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar" && this.FindByName("lblStatusCusto") is Label lbl)
            lbl.Text = escolha;
    }

    private async void OnSelecionarCategoriaCusto(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync("Categoria do custo", "Cancelar", null, "Outros", "Material / Peças", "Mão de obra", "Transporte / Entrega", "Impostos");
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar" && this.FindByName("lblCategoriaCusto") is Label lbl)
            lbl.Text = escolha;
    }

    private async void OnAlterarPedidoCusto(object? sender, TappedEventArgs e) =>
        await AlterarCodigoPedidoAsync("lblCodigoPedidoCusto");

    private async void OnSelecionarClienteCusto(object? sender, TappedEventArgs e)
    {
        var servico = ObterServico();
        if (servico is null) return;
        var clientes = await servico.GetClientesAsync();
        if (clientes.Count == 0) return;

        var escolha = await DisplayActionSheetAsync("Cliente", "Cancelar", null, clientes.Select(c => c.Nome).ToArray());
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar" && this.FindByName("lblClienteCusto") is Label lbl)
        {
            lbl.Text = escolha;
            AtualizarEstadoBotaoCusto();
        }
    }

    private void OnSelecionarVencimentoCusto(object? sender, TappedEventArgs e) =>
        AbrirSeletorData("vencimentoCusto", (this.FindByName("lblVencimentoCusto") as Label)?.Text);

    private void OnDefinirDataPagamentoCusto(object? sender, TappedEventArgs e) =>
        AbrirSeletorData("pagamentoCusto", (this.FindByName("lblDataPagamentoCusto") as Label)?.Text);

    private async void OnSelecionarMeioPagamentoCusto(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync("Meio de pagamento", "Cancelar", null, "Pix", "Dinheiro", "Cartão de crédito", "Cartão de débito", "Transferência bancária", "Boleto");
        if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar" && this.FindByName("lblMeioPagamentoCusto") is Label lbl)
        {
            lbl.Text = escolha;
            AtualizarEstadoBotaoCusto();
        }
    }

    private async void OnConfirmarSalvarCusto(object? sender, EventArgs e)
    {
        var textoValor = (this.FindByName("txtValorCusto") as Entry)?.Text;
        if (!TryParseDecimalPtBr(textoValor, out var valor) || valor <= 0)
        {
            await DisplayAlertAsync("Custo", "Informe um valor válido.", "OK");
            return;
        }

        _custosPagos += valor;
        var descCusto = (this.FindByName("txtDescricaoCusto") as Entry)?.Text?.Trim();
        var catCusto = (this.FindByName("lblCategoriaCusto") as Label)?.Text ?? "Outros";

        if (this.FindByName("lblSemCustos") is Label lbl)
        {
            var rotulo = string.IsNullOrWhiteSpace(descCusto) ? catCusto : descCusto;
            lbl.Text = string.Format(PtBr, "Custos: {0} — {1}", FormatarMoeda(_custosPagos), rotulo);
        }

        AtualizarValoresTela();

        if (this.FindByName("txtValorCusto") is Entry v) v.Text = string.Empty;
        if (this.FindByName("txtDescricaoCusto") is Entry d) d.Text = string.Empty;
        if (this.FindByName("txtAnotacoesCusto") is Editor a) a.Text = string.Empty;
        AtualizarEstadoBotaoCusto();
        if (this.FindByName("modalCusto") is View m) m.IsVisible = false;
    }

    private static bool TryParseDecimalPtBr(string? texto, out decimal valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto)) return false;
        var limpo = texto.Trim().Replace("R$", "").Trim().Replace(".", "").Replace(",", ".");
        return decimal.TryParse(limpo, NumberStyles.Any, CultureInfo.InvariantCulture, out valor);
    }

    private async void OnMenuMais(object? sender, TappedEventArgs e)
    {
        var acao = await DisplayActionSheetAsync("Opções do pedido", "Cancelar", null, "Alterar situação", "Voltar para pedidos");
        if (acao == "Alterar situação")
            OnAlterarSituacao(sender, e);
        else if (acao == "Voltar para pedidos")
            await Shell.Current.GoToAsync("..");
    }

    private async void OnVoltar(object? sender, TappedEventArgs e)
    {
        if ((this.FindByName("modalDocumento") as View)?.IsVisible == true)
        {
            OnFecharModalDocumento(sender, e);
            return;
        }
        if ((this.FindByName("modalCusto") as View)?.IsVisible == true)
        {
            OnFecharModalCusto(sender, e);
            return;
        }
        if ((this.FindByName("modalRecebimento") as View)?.IsVisible == true)
        {
            OnFecharModalRecebimento(sender, e);
            return;
        }
        if ((this.FindByName("modalCompromisso") as View)?.IsVisible == true)
        {
            OnFecharModalCompromisso(sender, e);
            return;
        }

        await Shell.Current.GoToAsync("..");
    }
}

public class DonutRecebido : IDrawable
{
    public double Percentual { get; set; }

    private static Color Cor(string chave, string padrao)
    {
        if (Application.Current?.Resources.TryGetValue(chave, out var v) == true && v is Color c) return c;
        return Color.FromArgb(padrao);
    }

    public void Draw(ICanvas canvas, RectF area)
    {
        float espessura = 30f;
        float cx = area.Width / 2f;
        float cy = area.Height / 2f;
        float raio = Math.Min(area.Width, area.Height) / 2f - 42f;
        if (raio <= espessura) return;

        canvas.StrokeSize = espessura;
        canvas.StrokeLineCap = LineCap.Butt;
        canvas.StrokeColor = Color.FromArgb("#E9E9F0");
        canvas.DrawCircle(cx, cy, raio);

        if (Percentual > 0.05)
        {
            canvas.StrokeColor = Color.FromArgb("#4CAF6A");
            if (Percentual >= 99.95)
            {
                canvas.DrawCircle(cx, cy, raio);
            }
            else
            {
                float fim = 90f - (float)(Percentual * 3.6);
                if (fim < 0) fim += 360f;
                canvas.DrawArc(cx - raio, cy - raio, raio * 2, raio * 2, 90f, fim, true, false);
            }
        }

        canvas.FontColor = Cor("CorTexto", "#2B2B2F");
        canvas.FontSize = 15;
        canvas.DrawString(string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", Percentual),
            cx + 8, cy - raio - espessura / 2f - 26, 90, 20, HorizontalAlignment.Left, VerticalAlignment.Center);
        canvas.DrawString(string.Format(CultureInfo.InvariantCulture, "{0:0.0}%", 100 - Percentual),
            cx + 8, cy + raio + espessura / 2f + 6, 90, 20, HorizontalAlignment.Left, VerticalAlignment.Center);
    }
}