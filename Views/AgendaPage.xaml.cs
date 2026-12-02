using AgendaBoaAPK.Services;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using Plugin.LocalNotification;
using Plugin.LocalNotification.AndroidOption;

namespace AgendaBoaAPK.Views;

public partial class AgendaPage : ContentPage
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly Color CorBotaoClaro = Color.FromArgb("#DDD9EE");
    private static readonly HttpClient HttpCep = new();

    private sealed class CompromissoItem
    {
        public string Status { get; set; } = "Agendado";
        public string Descricao { get; set; } = string.Empty;
        public DateTime Data { get; set; } = DateTime.Today;
        public bool DiaInteiro { get; set; }
        public string Horario { get; set; } = string.Empty;
        public string Lembrete { get; set; } = string.Empty;
        public string Pedido { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string Endereco { get; set; } = string.Empty;
        public string Repetir { get; set; } = string.Empty;
        public string Anotacoes { get; set; } = string.Empty;
    }

    private readonly List<CompromissoItem> _compromissos = new();
    private LocalDataService? _service;
    private bool _calendarioAberto;
    private bool _formatandoCep;
    private string _ultimoCepConsultado = string.Empty;
    private int _proximoIdNotificacao = 1000;
    private DateTime _mesAtual = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime _diaSelecionado = DateTime.Today;
    private DateTime _dataFormulario = DateTime.Today;
    private string _periodoSelecionado = "Manhã (09:00 - 12:00)";
    private string _lembreteTemp = "1 hora antes";

    public AgendaPage()
    {
        InitializeComponent();
        Iniciar();
    }

    public AgendaPage(LocalDataService service) : this()
    {
        _service = service;
    }

    private LocalDataService? ObterServico() =>
        _service ??= Handler?.MauiContext?.Services.GetService<LocalDataService>()
            ?? Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();

    private Color ObterCorPrimaria() =>
        (Color?)Application.Current?.Resources["CorPrimaria"] ?? Color.FromArgb("#3F3A96");

    private Color ObterCorBotaoForte() =>
        (Color?)Application.Current?.Resources["CorBotaoPrincipal"] ?? Color.FromArgb("#4A3B8C");

    private void Iniciar()
    {
        pickerStatus.ItemsSource = new List<string> { "Agendado", "Concluído", "Cancelado", "Todos" };
        pickerStatus.SelectedIndex = 0;
        pickerDataCompromisso.Date = DateTime.Today;
        MontarMes(_mesAtual);
        AtualizarListagemPrincipal();
    }

    private void OnCalendario(object? sender, TappedEventArgs e)
    {
        _calendarioAberto = !_calendarioAberto;
        painelCalendario.IsVisible = _calendarioAberto;

        var roxo = ObterCorPrimaria();
        var bordaPadrao = (Color?)Application.Current?.Resources["CorBorda"] ?? Color.FromArgb("#E0DFE8");
        botaoCalendario.Stroke = _calendarioAberto ? roxo : bordaPadrao;
        botaoCalendario.StrokeThickness = _calendarioAberto ? 1.5 : 1;
        boxStatus.Stroke = _calendarioAberto ? bordaPadrao : roxo;
        boxStatus.StrokeThickness = _calendarioAberto ? 1 : 1.5;

        if (_calendarioAberto)
        {
            listaVazia.IsVisible = false;
            painelListaCompromissos.IsVisible = false;
            MontarMes(_mesAtual);
            AtualizarListaDia(_diaSelecionado);
        }
        else
        {
            AtualizarListagemPrincipal();
        }
    }

    private void OnFiltroStatusAlterado(object? sender, EventArgs e)
    {
        if (!_calendarioAberto)
            AtualizarListagemPrincipal();
    }

    private void OnMesAnterior(object? sender, TappedEventArgs e)
    {
        _mesAtual = _mesAtual.AddMonths(-1);
        MontarMes(_mesAtual);
    }

    private void OnProximoMes(object? sender, TappedEventArgs e)
    {
        _mesAtual = _mesAtual.AddMonths(1);
        MontarMes(_mesAtual);
    }

    private void MontarMes(DateTime mes)
    {
        lblMes.Text = string.Format(PtBr, "{0:MMMM 'de' yyyy}  ▾", new DateTime(mes.Year, mes.Month, 1));
        diasMes.Children.Clear();

        int vazios = (int)new DateTime(mes.Year, mes.Month, 1).DayOfWeek;
        for (int i = 0; i < vazios; i++)
            diasMes.Children.Add(Celula(null));

        int total = DateTime.DaysInMonth(mes.Year, mes.Month);
        for (int d = 1; d <= total; d++)
        {
            var dataCelula = new DateTime(mes.Year, mes.Month, d);
            diasMes.Children.Add(Celula(dataCelula));
        }
    }

    private View Celula(DateTime? data)
    {
        var celula = new Grid { HeightRequest = 52 };
        FlexLayout.SetBasis(celula, new FlexBasis(1f / 7f, true));

        if (data is null)
            return celula;

        var d = data.Value;
        var selecionado = d.Date == _diaSelecionado.Date;
        var temEvento = _compromissos.Any(c => c.Data.Date == d.Date);
        var roxo = ObterCorPrimaria();

        if (selecionado)
        {
            celula.Children.Add(new Border
            {
                BackgroundColor = roxo,
                Stroke = Colors.Transparent,
                WidthRequest = 44,
                HeightRequest = 44,
                StrokeShape = new RoundRectangle { CornerRadius = 22 }
            });
        }

        var stack = new VerticalStackLayout
        {
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Spacing = 2
        };

        stack.Children.Add(new Label
        {
            Text = string.Format(PtBr, "{0}", d.Day),
            FontSize = 17,
            TextColor = selecionado ? Colors.White : Color.FromArgb("#6B6B76"),
            HorizontalOptions = LayoutOptions.Center
        });

        if (temEvento)
        {
            stack.Children.Add(new BoxView
            {
                WidthRequest = 5,
                HeightRequest = 5,
                CornerRadius = 2.5,
                Color = selecionado ? Colors.White : roxo,
                HorizontalOptions = LayoutOptions.Center
            });
        }

        celula.Children.Add(stack);

        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            _diaSelecionado = d;
            MontarMes(_mesAtual);
            AtualizarListaDia(d);
        };
        celula.GestureRecognizers.Add(tap);

        return celula;
    }

    private void AtualizarListaDia(DateTime dia)
    {
        lblDia.Text = dia.Date == DateTime.Today
            ? "Hoje"
            : string.Format(PtBr, "{0:dd 'de' MMMM}", dia);

        listaCompromissosDia.Children.Clear();
        var doDia = _compromissos.Where(c => c.Data.Date == dia.Date).ToList();

        if (doDia.Count == 0)
        {
            listaCompromissosDia.Children.Add(new Label
            {
                Text = "Nenhum compromisso nesta data.",
                FontSize = 16,
                TextColor = (Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray,
                Margin = new Thickness(0, 6)
            });
            return;
        }

        foreach (var item in doDia)
            listaCompromissosDia.Children.Add(CriarCardCompromisso(item));
    }

    private void AtualizarListagemPrincipal()
    {
        if (_calendarioAberto) return;

        var filtro = pickerStatus.SelectedItem?.ToString() ?? "Agendado";
        var filtrados = filtro == "Todos"
            ? _compromissos.OrderBy(c => c.Data).ToList()
            : _compromissos.Where(c => string.Equals(c.Status, filtro, StringComparison.OrdinalIgnoreCase)).OrderBy(c => c.Data).ToList();

        containerCardsAgenda.Children.Clear();

        if (filtrados.Count == 0)
        {
            listaVazia.IsVisible = true;
            painelListaCompromissos.IsVisible = false;
            return;
        }

        listaVazia.IsVisible = false;
        painelListaCompromissos.IsVisible = true;

        foreach (var item in filtrados)
            containerCardsAgenda.Children.Add(CriarCardCompromisso(item));
    }

    private View CriarCardCompromisso(CompromissoItem item)
    {
        var roxo = ObterCorPrimaria();
        var textoCor = (Color?)Application.Current?.Resources["CorTexto"] ?? Colors.Black;
        var cinza = (Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray;

        var corBarra = item.Status switch
        {
            "Concluído" => Color.FromArgb("#2E9E5B"),
            "Cancelado" => Color.FromArgb("#D94A4A"),
            _ => Color.FromArgb("#5B8DD6")
        };

        var card = new Border
        {
            BackgroundColor = (Color?)Application.Current?.Resources["CorCartao"] ?? Colors.White,
            Stroke = (Color?)Application.Current?.Resources["CorBorda"] ?? Color.FromArgb("#E0DFE8"),
            StrokeThickness = 1,
            Padding = new Thickness(14, 12),
            StrokeShape = new RoundRectangle { CornerRadius = 10 }
        };

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            },
            ColumnSpacing = 12
        };

        grid.Children.Add(new BoxView
        {
            WidthRequest = 4,
            HeightRequest = 42,
            Color = corBarra,
            VerticalOptions = LayoutOptions.Center
        });

        var info = new VerticalStackLayout { Spacing = 3 };
        info.Children.Add(new Label
        {
            Text = string.IsNullOrWhiteSpace(item.Descricao) ? "Compromisso" : item.Descricao,
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            TextColor = textoCor
        });

        var detalheTempo = item.DiaInteiro
            ? string.Format(PtBr, "{0:dd/MM/yyyy} • Dia inteiro", item.Data)
            : (!string.IsNullOrWhiteSpace(item.Horario)
                ? string.Format(PtBr, "{0:dd/MM/yyyy} • {1}", item.Data, item.Horario)
                : string.Format(PtBr, "{0:dd/MM/yyyy}", item.Data));

        if (!string.IsNullOrWhiteSpace(item.Cliente))
            detalheTempo = string.Format(PtBr, "{0} • {1}", detalheTempo, item.Cliente);

        info.Children.Add(new Label
        {
            Text = detalheTempo,
            FontSize = 14,
            TextColor = cinza
        });

        Grid.SetColumn(info, 1);
        grid.Children.Add(info);

        var badge = new Label
        {
            Text = item.Status,
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = roxo,
            VerticalOptions = LayoutOptions.Center
        };
        Grid.SetColumn(badge, 2);
        grid.Children.Add(badge);

        card.Content = grid;
        return card;
    }

    // =========================================================
    // ABERTURA / FECHAMENTO / BOTÃO SALVAR DO COMPROMISSO
    // =========================================================

    private void OnAbrirNovoCompromisso(object? sender, EventArgs e)
    {
        LimparFormularioCompromisso();
        modalCompromisso.IsVisible = true;
    }

    private void OnFecharModalCompromisso(object? sender, TappedEventArgs e)
    {
        modalCompromisso.IsVisible = false;
    }

    private void LimparFormularioCompromisso()
    {
        var cinza = (Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray;
        var textoCor = (Color?)Application.Current?.Resources["CorTexto"] ?? Colors.Black;

        lblStatusCompromisso.Text = "Selecione um status";
        lblStatusCompromisso.TextColor = cinza;
        barraCorStatusCompromisso.Color = ObterCorPrimaria();

        txtDescricaoCompromisso.Text = string.Empty;
        _dataFormulario = _calendarioAberto ? _diaSelecionado : DateTime.Today;
        pickerDataCompromisso.Date = _dataFormulario;

        swDiaInteiro.IsToggled = false;
        linhaHorario.IsVisible = true;
        lblHorarioCompromisso.Text = "Horário";
        lblHorarioCompromisso.TextColor = textoCor;

        lblLembreteCompromisso.Text = "Lembrete";
        lblLembreteCompromisso.TextColor = textoCor;
        _lembreteTemp = "1 hora antes";
        AtualizarRadiosLembrete("1 hora antes");

        lblPedidoCompromisso.Text = "Pedido";
        lblPedidoCompromisso.TextColor = textoCor;

        lblClienteCompromisso.Text = "Cliente";
        lblClienteCompromisso.TextColor = textoCor;

        _ultimoCepConsultado = string.Empty;
        txtCep.Text = string.Empty;
        txtLogradouro.Text = string.Empty;
        txtNumero.Text = string.Empty;
        txtComplemento.Text = string.Empty;
        txtBairro.Text = string.Empty;
        txtCidade.Text = string.Empty;
        txtEstado.Text = string.Empty;
        lblResumoEndereco.Text = "Nenhum endereço inserido ainda.";

        lblRepetirCompromisso.Text = "Repetir";
        lblRepetirCompromisso.TextColor = cinza;
        txtAnotacoesCompromisso.Text = string.Empty;

        AtualizarEstadoBotaoSalvar();
    }

    private void AtualizarEstadoBotaoSalvar()
    {
        var temStatus = lblStatusCompromisso.Text != "Selecione um status";
        var temDescricao = !string.IsNullOrWhiteSpace(txtDescricaoCompromisso.Text);
        var temHorario = lblHorarioCompromisso.Text != "Horário" || swDiaInteiro.IsToggled;
        var temCliente = lblClienteCompromisso.Text != "Cliente";
        var temPedido = lblPedidoCompromisso.Text != "Pedido";

        var pronto = temStatus || temDescricao || temHorario || temCliente || temPedido;
        btnSalvarCompromisso.BackgroundColor = pronto ? ObterCorBotaoForte() : CorBotaoClaro;
    }

    private void OnCampoCompromissoAlterado(object? sender, TextChangedEventArgs e) =>
        AtualizarEstadoBotaoSalvar();

    private void OnDiaInteiroToggled(object? sender, ToggledEventArgs e)
    {
        linhaHorario.IsVisible = !e.Value;
        AtualizarEstadoBotaoSalvar();
    }

    // =========================================================
    // STATUS, DATA, PEDIDO, CLIENTE, REPETIR
    // =========================================================

    private async void OnSelecionarStatusCompromisso(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync("Selecione um status", "Cancelar", null, "Agendado", "Concluído", "Cancelado");
        if (string.IsNullOrWhiteSpace(escolha) || escolha == "Cancelar") return;

        lblStatusCompromisso.Text = escolha;
        lblStatusCompromisso.TextColor = (Color?)Application.Current?.Resources["CorTexto"] ?? Colors.Black;
        barraCorStatusCompromisso.Color = escolha switch
        {
            "Concluído" => Color.FromArgb("#2E9E5B"),
            "Cancelado" => Color.FromArgb("#D94A4A"),
            _ => Color.FromArgb("#5B8DD6")
        };
        AtualizarEstadoBotaoSalvar();
    }

    private void OnDataCompromissoSelecionada(object? sender, DateChangedEventArgs e)
    {
        if (e.NewDate is DateTime novaData)
            _dataFormulario = novaData;

        AtualizarEstadoBotaoSalvar();
    }

    private async void OnSelecionarPedidoCompromisso(object? sender, TappedEventArgs e)
    {
        var servico = ObterServico();
        if (servico is not null)
        {
            var pedidos = await servico.GetPedidosAsync();
            if (pedidos.Count > 0)
            {
                var opcoes = pedidos
                    .Select(p => string.Format(PtBr, "Pedido n. {0:000}-{1} — {2}", p.Id, DateTime.Now.Year, p.ClienteNome))
                    .Append("Digitar manualmente...")
                    .ToArray();

                var escolha = await DisplayActionSheetAsync("Vincular pedido", "Cancelar", null, opcoes);
                if (string.IsNullOrWhiteSpace(escolha) || escolha == "Cancelar") return;

                if (escolha != "Digitar manualmente...")
                {
                    lblPedidoCompromisso.Text = escolha;
                    AtualizarEstadoBotaoSalvar();
                    return;
                }
            }
        }

        var digitado = await DisplayPromptAsync("Pedido", "Informe o número do pedido:", "OK", "Cancelar", initialValue: string.Format(PtBr, "001-{0}", DateTime.Now.Year));
        if (!string.IsNullOrWhiteSpace(digitado))
        {
            lblPedidoCompromisso.Text = string.Format(PtBr, "Pedido n. {0}", digitado.Trim());
            AtualizarEstadoBotaoSalvar();
        }
    }

    private async void OnSelecionarClienteCompromisso(object? sender, TappedEventArgs e)
    {
        var servico = ObterServico();
        if (servico is not null)
        {
            var clientes = await servico.GetClientesAsync();
            if (clientes.Count > 0)
            {
                var opcoes = clientes.Select(c => c.Nome).Append("Digitar nome...").ToArray();
                var escolha = await DisplayActionSheetAsync("Selecionar cliente", "Cancelar", null, opcoes);
                if (string.IsNullOrWhiteSpace(escolha) || escolha == "Cancelar") return;

                if (escolha != "Digitar nome...")
                {
                    lblClienteCompromisso.Text = escolha;
                    var clienteSelecionado = clientes.FirstOrDefault(c => c.Nome == escolha);
                    if (clienteSelecionado is not null)
                    {
                        var tipo = clienteSelecionado.GetType();
                        var cepCli = tipo.GetProperty("Cep")?.GetValue(clienteSelecionado)?.ToString();
                        var logCli = (tipo.GetProperty("Logradouro") ?? tipo.GetProperty("Endereco"))?.GetValue(clienteSelecionado)?.ToString();
                        var numCli = tipo.GetProperty("Numero")?.GetValue(clienteSelecionado)?.ToString();
                        var compCli = tipo.GetProperty("Complemento")?.GetValue(clienteSelecionado)?.ToString();
                        var baiCli = tipo.GetProperty("Bairro")?.GetValue(clienteSelecionado)?.ToString();
                        var cidCli = tipo.GetProperty("Cidade")?.GetValue(clienteSelecionado)?.ToString();
                        var ufCli = (tipo.GetProperty("Estado") ?? tipo.GetProperty("Uf"))?.GetValue(clienteSelecionado)?.ToString();

                        if (!string.IsNullOrWhiteSpace(cepCli)) txtCep.Text = cepCli;
                        if (!string.IsNullOrWhiteSpace(logCli)) txtLogradouro.Text = logCli;
                        if (!string.IsNullOrWhiteSpace(numCli)) txtNumero.Text = numCli;
                        if (!string.IsNullOrWhiteSpace(compCli)) txtComplemento.Text = compCli;
                        if (!string.IsNullOrWhiteSpace(baiCli)) txtBairro.Text = baiCli;
                        if (!string.IsNullOrWhiteSpace(cidCli)) txtCidade.Text = cidCli;
                        if (!string.IsNullOrWhiteSpace(ufCli)) txtEstado.Text = ufCli;

                        AtualizarResumoEndereco();
                    }
                    AtualizarEstadoBotaoSalvar();
                    return;
                }
            }
        }

        var nome = await DisplayPromptAsync("Cliente", "Informe o nome do cliente:", "OK", "Cancelar");
        if (!string.IsNullOrWhiteSpace(nome))
        {
            lblClienteCompromisso.Text = nome.Trim();
            AtualizarEstadoBotaoSalvar();
        }
    }

    private async void OnSelecionarRepetirCompromisso(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync("Repetir compromisso", "Cancelar", null, "Não repetir", "Todos os dias", "Toda semana", "A cada 15 dias", "Todo mês");
        if (string.IsNullOrWhiteSpace(escolha) || escolha == "Cancelar") return;

        lblRepetirCompromisso.Text = escolha == "Não repetir" ? "Repetir" : escolha;
        lblRepetirCompromisso.TextColor = escolha == "Não repetir"
            ? ((Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray)
            : ((Color?)Application.Current?.Resources["CorTexto"] ?? Colors.Black);
    }

    // =========================================================
    // SUBTELA 2: ESCOLHA POR PERÍODO OU HORA
    // =========================================================

    private void OnAbrirSubtelaHorario(object? sender, TappedEventArgs e)
    {
        subtelaHorario.IsVisible = true;
    }

    private void OnFecharSubtelaHorario(object? sender, TappedEventArgs e)
    {
        subtelaHorario.IsVisible = false;
    }

    private void AtualizarRadiosHorario(string selecionado)
    {
        var roxo = ObterCorPrimaria();
        var cinzaBorda = Color.FromArgb("#B0AEBE");

        pontoManha.IsVisible = selecionado == "Manhã";
        radioManha.Stroke = selecionado == "Manhã" ? roxo : cinzaBorda;

        pontoTarde.IsVisible = selecionado == "Tarde";
        radioTarde.Stroke = selecionado == "Tarde" ? roxo : cinzaBorda;

        pontoNoite.IsVisible = selecionado == "Noite";
        radioNoite.Stroke = selecionado == "Noite" ? roxo : cinzaBorda;

        pontoComercial.IsVisible = selecionado == "Comercial";
        radioComercial.Stroke = selecionado == "Comercial" ? roxo : cinzaBorda;

        pontoPersonalizar.IsVisible = selecionado == "Personalizar";
        radioPersonalizar.Stroke = selecionado == "Personalizar" ? roxo : cinzaBorda;
    }

    private void OnSelecionarPeriodoManha(object? sender, TappedEventArgs e)
    {
        _periodoSelecionado = "Manhã (09:00 - 12:00)";
        AtualizarRadiosHorario("Manhã");
    }

    private void OnSelecionarPeriodoTarde(object? sender, TappedEventArgs e)
    {
        _periodoSelecionado = "Tarde (13:00 - 18:00)";
        AtualizarRadiosHorario("Tarde");
    }

    private void OnSelecionarPeriodoNoite(object? sender, TappedEventArgs e)
    {
        _periodoSelecionado = "Noite (19:00 - 22:00)";
        AtualizarRadiosHorario("Noite");
    }

    private void OnSelecionarPeriodoComercial(object? sender, TappedEventArgs e)
    {
        _periodoSelecionado = "Horário comercial (09:00 - 18:00)";
        AtualizarRadiosHorario("Comercial");
    }

    private void OnSelecionarPeriodoPersonalizar(object? sender, TappedEventArgs e)
    {
        _periodoSelecionado = "Personalizar";
        AtualizarRadiosHorario("Personalizar");
    }

    private void OnFocoHoraPersonalizada(object? sender, FocusEventArgs e)
    {
        _periodoSelecionado = "Personalizar";
        AtualizarRadiosHorario("Personalizar");
    }

    private void OnConfirmarHorario(object? sender, EventArgs e)
    {
        if (_periodoSelecionado == "Personalizar")
        {
            var ini = string.IsNullOrWhiteSpace(txtHoraComeca.Text) ? "09:00" : txtHoraComeca.Text.Trim();
            var fim = string.IsNullOrWhiteSpace(txtHoraTermina.Text) ? "10:00" : txtHoraTermina.Text.Trim();
            lblHorarioCompromisso.Text = string.Format(PtBr, "{0} às {1}", ini, fim);
        }
        else
        {
            lblHorarioCompromisso.Text = _periodoSelecionado;
        }

        subtelaHorario.IsVisible = false;
        AtualizarEstadoBotaoSalvar();
    }

    // =========================================================
    // SUBTELA 3: ENDEREÇO DO COMPROMISSO (COM BUSCA DE CEP)
    // =========================================================

    private void OnAbrirSubtelaEndereco(object? sender, TappedEventArgs e)
    {
        subtelaEndereco.IsVisible = true;
    }

    private void OnFecharSubtelaEndereco(object? sender, TappedEventArgs e)
    {
        subtelaEndereco.IsVisible = false;
    }

    private async void OnCepTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_formatandoCep || sender is not Entry entry)
            return;

        var textoAtual = e.NewTextValue ?? string.Empty;
        var digitos = new string(textoAtual.Where(char.IsDigit).Take(8).ToArray());
        var formatado = digitos.Length > 5
            ? string.Format(PtBr, "{0}-{1}", digitos[..5], digitos[5..])
            : digitos;

        if (textoAtual != formatado)
        {
            _formatandoCep = true;
            entry.Dispatcher.Dispatch(() =>
            {
                try
                {
                    if (entry.Text != formatado)
                    {
                        entry.Text = formatado;
                        entry.CursorPosition = formatado.Length;
                    }
                }
                finally
                {
                    _formatandoCep = false;
                }
            });
        }

        if (digitos.Length == 8 && digitos != _ultimoCepConsultado)
        {
            _ultimoCepConsultado = digitos;
            await ConsultarViaCepAsync(digitos, exibirErro: false);
        }
    }

    private async void OnBuscarCepCompromisso(object? sender, EventArgs e)
    {
        var cepLimpo = new string((txtCep.Text ?? string.Empty).Where(char.IsDigit).Take(8).ToArray());
        if (cepLimpo.Length != 8)
        {
            await DisplayAlertAsync("CEP", "Informe um CEP válido com 8 dígitos.", "OK");
            return;
        }

        _ultimoCepConsultado = cepLimpo;
        await ConsultarViaCepAsync(cepLimpo, exibirErro: true);
    }

    private async Task ConsultarViaCepAsync(string cepLimpo, bool exibirErro)
    {
        try
        {
            var url = string.Format(PtBr, "https://viacep.com.br/ws/{0}/json/", cepLimpo);
            var json = await HttpCep.GetStringAsync(url);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("erro", out var erroProp) && erroProp.ValueKind == JsonValueKind.True)
            {
                if (exibirErro)
                    await DisplayAlertAsync("CEP", "CEP não encontrado.", "OK");
                return;
            }

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (root.TryGetProperty("logradouro", out var log) && !string.IsNullOrWhiteSpace(log.GetString()))
                    txtLogradouro.Text = log.GetString()!;
                if (root.TryGetProperty("bairro", out var bai) && !string.IsNullOrWhiteSpace(bai.GetString()))
                    txtBairro.Text = bai.GetString()!;
                if (root.TryGetProperty("localidade", out var cid) && !string.IsNullOrWhiteSpace(cid.GetString()))
                    txtCidade.Text = cid.GetString()!;
                if (root.TryGetProperty("uf", out var uf) && !string.IsNullOrWhiteSpace(uf.GetString()))
                    txtEstado.Text = uf.GetString()!;

                AtualizarResumoEndereco();
            });
        }
        catch
        {
            if (exibirErro)
                await DisplayAlertAsync("CEP", "Não foi possível consultar o CEP agora.", "OK");
        }
    }

    private void AtualizarResumoEndereco()
    {
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(txtLogradouro.Text))
        {
            var rua = txtLogradouro.Text.Trim();
            if (!string.IsNullOrWhiteSpace(txtNumero.Text))
                rua = string.Format(PtBr, "{0}, {1}", rua, txtNumero.Text.Trim());
            partes.Add(rua);
        }
        if (!string.IsNullOrWhiteSpace(txtBairro.Text))
            partes.Add(txtBairro.Text.Trim());
        if (!string.IsNullOrWhiteSpace(txtCidade.Text))
            partes.Add(txtCidade.Text.Trim());

        lblResumoEndereco.Text = partes.Count > 0
            ? string.Join(" - ", partes)
            : "Nenhum endereço inserido ainda.";
    }

    private void OnSalvarEndereco(object? sender, EventArgs e)
    {
        AtualizarResumoEndereco();
        subtelaEndereco.IsVisible = false;
    }

    // =========================================================
    // BOTTOM SHEET 4: NOTIFICAÇÃO DE LEMBRETE
    // =========================================================

    private void OnAbrirSheetLembrete(object? sender, TappedEventArgs e)
    {
        sheetLembrete.IsVisible = true;
    }

    private void OnFecharSheetLembrete(object? sender, TappedEventArgs e)
    {
        sheetLembrete.IsVisible = false;
    }

    private void AtualizarRadiosLembrete(string opcao)
    {
        var roxo = ObterCorPrimaria();
        var cinza = Color.FromArgb("#B0AEBE");

        ptLemb5.IsVisible = opcao == "5 minutos antes";
        radLemb5.Stroke = opcao == "5 minutos antes" ? roxo : cinza;

        ptLemb15.IsVisible = opcao == "15 minutos antes";
        radLemb15.Stroke = opcao == "15 minutos antes" ? roxo : cinza;

        ptLemb30.IsVisible = opcao == "30 minutos antes";
        radLemb30.Stroke = opcao == "30 minutos antes" ? roxo : cinza;

        ptLemb1h.IsVisible = opcao == "1 hora antes";
        radLemb1h.Stroke = opcao == "1 hora antes" ? roxo : cinza;

        ptLemb1d.IsVisible = opcao == "1 dia antes";
        radLemb1d.Stroke = opcao == "1 dia antes" ? roxo : cinza;
    }

    private void OnLembrete5Min(object? sender, TappedEventArgs e) { _lembreteTemp = "5 minutos antes"; AtualizarRadiosLembrete(_lembreteTemp); }
    private void OnLembrete15Min(object? sender, TappedEventArgs e) { _lembreteTemp = "15 minutos antes"; AtualizarRadiosLembrete(_lembreteTemp); }
    private void OnLembrete30Min(object? sender, TappedEventArgs e) { _lembreteTemp = "30 minutos antes"; AtualizarRadiosLembrete(_lembreteTemp); }
    private void OnLembrete1Hora(object? sender, TappedEventArgs e) { _lembreteTemp = "1 hora antes"; AtualizarRadiosLembrete(_lembreteTemp); }
    private void OnLembrete1Dia(object? sender, TappedEventArgs e) { _lembreteTemp = "1 dia antes"; AtualizarRadiosLembrete(_lembreteTemp); }

    private void OnLimparLembrete(object? sender, TappedEventArgs e)
    {
        lblLembreteCompromisso.Text = "Lembrete";
        sheetLembrete.IsVisible = false;
    }

    private void OnSalvarLembrete(object? sender, EventArgs e)
    {
        lblLembreteCompromisso.Text = _lembreteTemp;
        sheetLembrete.IsVisible = false;
    }

    // =========================================================
    // NOTIFICAÇÃO LOCAL DO LEMBRETE
    // =========================================================

    private static TimeSpan ObterHoraInicioCompromisso(CompromissoItem item)
    {
        if (item.DiaInteiro || string.IsNullOrWhiteSpace(item.Horario))
            return new TimeSpan(9, 0, 0);

        if (item.Horario.StartsWith("Manhã", StringComparison.OrdinalIgnoreCase))
            return new TimeSpan(9, 0, 0);
        if (item.Horario.StartsWith("Tarde", StringComparison.OrdinalIgnoreCase))
            return new TimeSpan(13, 0, 0);
        if (item.Horario.StartsWith("Noite", StringComparison.OrdinalIgnoreCase))
            return new TimeSpan(19, 0, 0);
        if (item.Horario.StartsWith("Horário comercial", StringComparison.OrdinalIgnoreCase))
            return new TimeSpan(9, 0, 0);

        var parteInicial = item.Horario.Split("às", StringSplitOptions.TrimEntries).FirstOrDefault();
        if (TimeSpan.TryParseExact(parteInicial, @"hh\:mm", PtBr, out var horaPersonalizada))
            return horaPersonalizada;

        return new TimeSpan(9, 0, 0);
    }

    private static TimeSpan ObterAntecedenciaLembrete(string lembrete) => lembrete switch
    {
        "5 minutos antes" => TimeSpan.FromMinutes(5),
        "15 minutos antes" => TimeSpan.FromMinutes(15),
        "30 minutos antes" => TimeSpan.FromMinutes(30),
        "1 hora antes" => TimeSpan.FromHours(1),
        "1 dia antes" => TimeSpan.FromDays(1),
        _ => TimeSpan.Zero
    };

    private async Task AgendarNotificacaoLembreteAsync(CompromissoItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Lembrete))
            return;

        if (!await LocalNotificationCenter.Current.AreNotificationsEnabled())
        {
            var concedida = await LocalNotificationCenter.Current.RequestNotificationPermission();
            if (!concedida)
            {
                await DisplayAlertAsync("Permissão necessária", "Ative as notificações nas configurações do aparelho para receber o lembrete.", "OK");
                return;
            }
        }

        var dataHoraCompromisso = item.Data.Date + ObterHoraInicioCompromisso(item);
        var antecedencia = ObterAntecedenciaLembrete(item.Lembrete);
        var horarioDisparo = dataHoraCompromisso - antecedencia;

        if (horarioDisparo <= DateTime.Now)
            horarioDisparo = DateTime.Now.AddSeconds(5);

        var corpoNotificacao = string.IsNullOrWhiteSpace(item.Cliente)
            ? string.Format(PtBr, "{0} • {1:dd/MM/yyyy} ({2})", item.Descricao, item.Data, item.Lembrete)
            : string.Format(PtBr, "{0} com {1} • {2:dd/MM/yyyy} ({3})", item.Descricao, item.Cliente, item.Data, item.Lembrete);

        var pedido = new NotificationRequest
        {
            NotificationId = ++_proximoIdNotificacao,
            Title = "Lembrete de Compromisso — AgendaBoa",
            Subtitle = item.Status,
            Description = corpoNotificacao,
            ReturningData = item.Descricao,
            Schedule = new NotificationRequestSchedule
            {
                NotifyTime = horarioDisparo
            }
        };

        await LocalNotificationCenter.Current.Show(pedido);
    }

    // =========================================================
    // SALVAR COMPROMISSO FINAL
    // =========================================================

    private async void OnSalvarCompromisso(object? sender, EventArgs e)
    {
        var descricao = txtDescricaoCompromisso.Text?.Trim();
        if (string.IsNullOrWhiteSpace(descricao) && lblStatusCompromisso.Text == "Selecione um status")
        {
            await DisplayAlertAsync("Compromisso", "Selecione um status ou informe a descrição do compromisso.", "OK");
            return;
        }

        var item = new CompromissoItem
        {
            Status = lblStatusCompromisso.Text == "Selecione um status" ? "Agendado" : lblStatusCompromisso.Text,
            Descricao = string.IsNullOrWhiteSpace(descricao) ? "Compromisso agendado" : descricao,
            Data = _dataFormulario,
            DiaInteiro = swDiaInteiro.IsToggled,
            Horario = lblHorarioCompromisso.Text == "Horário" ? string.Empty : lblHorarioCompromisso.Text,
            Lembrete = lblLembreteCompromisso.Text == "Lembrete" ? string.Empty : lblLembreteCompromisso.Text,
            Pedido = lblPedidoCompromisso.Text == "Pedido" ? string.Empty : lblPedidoCompromisso.Text,
            Cliente = lblClienteCompromisso.Text == "Cliente" ? string.Empty : lblClienteCompromisso.Text,
            Endereco = lblResumoEndereco.Text == "Nenhum endereço inserido ainda." ? string.Empty : lblResumoEndereco.Text,
            Repetir = lblRepetirCompromisso.Text == "Repetir" ? string.Empty : lblRepetirCompromisso.Text,
            Anotacoes = txtAnotacoesCompromisso.Text?.Trim() ?? string.Empty
        };

        _compromissos.Add(item);
        await AgendarNotificacaoLembreteAsync(item);

        _diaSelecionado = item.Data;
        _mesAtual = new DateTime(item.Data.Year, item.Data.Month, 1);

        modalCompromisso.IsVisible = false;

        if (_calendarioAberto)
        {
            MontarMes(_mesAtual);
            AtualizarListaDia(_diaSelecionado);
        }
        else
        {
            AtualizarListagemPrincipal();
        }
    }
}