using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using AgendaBoaAPK.Services;

namespace AgendaBoaAPK.Views;

public partial class CustoPage : ContentPage
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private const string ChaveLancamentosPrefs = "AgendaBoa_Financeiro_Lancamentos_v1";

    private readonly LocalDataService? _service;
    private string _statusSelecionado = "Pago";
    private string _categoriaSelecionada = "Outros";
    private string _pedidoSelecionado = string.Empty;
    private string _clienteSelecionado = string.Empty;
    private DateTime _dataVencimento = DateTime.Today;
    private DateTime? _dataPagamento;
    private string _meioPagamentoSelecionado = string.Empty;

    public sealed class RegistroCustoSalvo
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Tipo { get; set; } = "Custo";
        public string Status { get; set; } = "Pago";
        public DateTime Data { get; set; } = DateTime.Today;
        public DateTime DataVencimento { get; set; } = DateTime.Today;
        public DateTime? DataPagamento { get; set; }
        public string Pedido { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string MeioPagamento { get; set; } = "Não informado";
        public string Categoria { get; set; } = "Outros";
        public decimal Valor { get; set; }
        public string Descricao { get; set; } = string.Empty;
        public string Anotacoes { get; set; } = string.Empty;
    }

    public CustoPage()
    {
        InitializeComponent();
        _service = Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();
        AtualizarVisualStatus();
        AtualizarLabelLinha("Data de venc", FormatarData(_dataVencimento));
        AtualizarEstadoBotaoSalvar();
    }

    public CustoPage(LocalDataService service) : this()
    {
        _service = service;
    }

    private Entry? ObterEntryValor() =>
        BuscarElementos<Entry>(Content).FirstOrDefault(e =>
            (e.Placeholder ?? string.Empty).Contains("Valor", StringComparison.OrdinalIgnoreCase)
            || e.Keyboard == Keyboard.Numeric);

    private Entry? ObterEntryDescricao() =>
        BuscarElementos<Entry>(Content).FirstOrDefault(e =>
            (e.Placeholder ?? string.Empty).Contains("Descrição", StringComparison.OrdinalIgnoreCase)
            || (e.Placeholder ?? string.Empty).Contains("Descricao", StringComparison.OrdinalIgnoreCase));

    private Editor? ObterEditorAnotacoes() =>
        BuscarElementos<Editor>(Content).FirstOrDefault(e =>
            (e.Placeholder ?? string.Empty).Contains("Anotações", StringComparison.OrdinalIgnoreCase)
            || (e.Placeholder ?? string.Empty).Contains("Anotacoes", StringComparison.OrdinalIgnoreCase));

    private Button? ObterBotaoSalvar() =>
        BuscarElementos<Button>(Content).FirstOrDefault(b =>
            (b.Text ?? string.Empty).Contains("salvar custo", StringComparison.OrdinalIgnoreCase));

    private BoxView? ObterDotStatus() =>
        BuscarElementos<BoxView>(Content).FirstOrDefault(b =>
            b.WidthRequest is > 0 and <= 20 && b.HeightRequest is > 0 and <= 20);

    private Label? ObterLabelStatus()
    {
        var labels = BuscarElementos<Label>(Content).ToList();
        return labels.FirstOrDefault(l =>
            string.Equals(l.Text, "Pago", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l.Text, "Previsto", StringComparison.OrdinalIgnoreCase)
            || string.Equals(l.Text, "Em atraso", StringComparison.OrdinalIgnoreCase));
    }

    private void AtualizarLabelLinha(string prefixoLinha, string novoValor)
    {
        foreach (var grid in BuscarElementos<Grid>(Content))
        {
            var labels = grid.Children.OfType<Label>().OrderBy(l => Grid.GetColumn(l)).ToList();
            if (labels.Count < 2)
                continue;

            var textoEsquerda = labels[0].Text ?? string.Empty;
            if (textoEsquerda.StartsWith(prefixoLinha, StringComparison.OrdinalIgnoreCase))
            {
                var alvo = labels.Count >= 3 ? labels[2] : labels[1];
                alvo.Text = novoValor;
                return;
            }
        }
    }

    private void AtualizarVisualStatus()
    {
        var lblStatus = ObterLabelStatus();
        if (lblStatus is not null)
            lblStatus.Text = _statusSelecionado;

        var dotStatus = ObterDotStatus();
        if (dotStatus is not null)
        {
            dotStatus.Color = _statusSelecionado switch
            {
                "Pago" => Color.FromArgb("#9B51E0"),
                "Previsto" => Color.FromArgb("#BB6BD9"),
                _ => Color.FromArgb("#EB5757")
            };
        }
    }

    private void OnCampoAlterado(object? sender, TextChangedEventArgs e) => AtualizarEstadoBotaoSalvar();

    private void AtualizarEstadoBotaoSalvar()
    {
        var btnSalvar = ObterBotaoSalvar();
        if (btnSalvar is null)
            return;

        var txtValor = ObterEntryValor();
        var valido = TryParseMoeda(txtValor?.Text ?? string.Empty, out var valor) && valor > 0m;
        btnSalvar.IsEnabled = valido;
        btnSalvar.BackgroundColor = valido ? Color.FromArgb("#3A3599") : Color.FromArgb("#CFCED6");
    }

    private async void OnFecharClicked(object? sender, TappedEventArgs e)
    {
        try
        {
            if (Navigation.ModalStack.Count > 0)
                await Navigation.PopModalAsync();
            else if (Navigation.NavigationStack.Count > 1)
                await Navigation.PopAsync();
            else
                await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao fechar CustoPage: {ex.Message}");
        }
    }

    private async void OnSelecionarStatus(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync("Status do custo", "Cancelar", null, "Pago", "Previsto", "Em atraso");
        if (string.IsNullOrWhiteSpace(escolha) || escolha == "Cancelar")
            return;

        _statusSelecionado = escolha;
        if (_statusSelecionado == "Pago" && !_dataPagamento.HasValue)
        {
            _dataPagamento = DateTime.Today;
            AtualizarLabelLinha("Data do pagamento", FormatarData(_dataPagamento.Value));
        }
        AtualizarVisualStatus();
    }

    private async void OnSelecionarCategoria(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync(
            "Categoria do custo",
            "Cancelar",
            null,
            "Outros",
            "Aluguel",
            "Produtos",
            "Energia / Água",
            "Equipamentos",
            "Comissão");

        if (string.IsNullOrWhiteSpace(escolha) || escolha == "Cancelar")
            return;

        _categoriaSelecionada = escolha;
        AtualizarLabelLinha("Categoria do", escolha);
    }

    private async void OnSelecionarPedido(object? sender, TappedEventArgs e)
    {
        try
        {
            var opcoes = new List<string>();
            if (_service is not null)
            {
                var pedidos = await _service.GetPedidosAsync();
                foreach (var p in pedidos)
                {
                    var nome = p.GetType().GetProperty("Descricao")?.GetValue(p)?.ToString()
                        ?? p.GetType().GetProperty("Codigo")?.GetValue(p)?.ToString()
                        ?? p.ToString();
                    if (!string.IsNullOrWhiteSpace(nome))
                        opcoes.Add(nome.Trim());
                }
            }

            if (opcoes.Count > 0)
            {
                var escolha = await DisplayActionSheetAsync("Selecionar pedido", "Cancelar", "Digitar manualmente", opcoes.Take(15).ToArray());
                if (escolha == "Digitar manualmente")
                {
                    var digitado = await DisplayPromptAsync("Pedido", "Informe o pedido:", initialValue: _pedidoSelecionado);
                    if (digitado is not null)
                    {
                        _pedidoSelecionado = digitado.Trim();
                        AtualizarLabelLinha("Pedido", string.IsNullOrWhiteSpace(_pedidoSelecionado) ? "Pedido" : _pedidoSelecionado);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar")
                {
                    _pedidoSelecionado = escolha;
                    AtualizarLabelLinha("Pedido", escolha);
                }
                return;
            }

            var manual = await DisplayPromptAsync("Pedido", "Informe o pedido vinculado:", initialValue: _pedidoSelecionado);
            if (manual is not null)
            {
                _pedidoSelecionado = manual.Trim();
                AtualizarLabelLinha("Pedido", string.IsNullOrWhiteSpace(_pedidoSelecionado) ? "Pedido" : _pedidoSelecionado);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao selecionar pedido: {ex.Message}");
        }
    }

    private async void OnSelecionarCliente(object? sender, TappedEventArgs e)
    {
        try
        {
            var nomes = new List<string>();
            if (_service is not null)
            {
                var clientes = await _service.GetClientesAsync();
                foreach (var c in clientes)
                {
                    var nome = c.GetType().GetProperty("Nome")?.GetValue(c)?.ToString()
                        ?? c.GetType().GetProperty("NomeCompleto")?.GetValue(c)?.ToString();
                    if (!string.IsNullOrWhiteSpace(nome))
                        nomes.Add(nome.Trim());
                }
            }

            if (nomes.Count > 0)
            {
                var escolha = await DisplayActionSheetAsync("Selecionar cliente", "Cancelar", "Digitar manualmente", nomes.Take(15).ToArray());
                if (escolha == "Digitar manualmente")
                {
                    var digitado = await DisplayPromptAsync("Cliente", "Nome do cliente:", initialValue: _clienteSelecionado);
                    if (digitado is not null)
                    {
                        _clienteSelecionado = digitado.Trim();
                        AtualizarLabelLinha("Cliente", string.IsNullOrWhiteSpace(_clienteSelecionado) ? "Cliente" : _clienteSelecionado);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(escolha) && escolha != "Cancelar")
                {
                    _clienteSelecionado = escolha;
                    AtualizarLabelLinha("Cliente", escolha);
                }
                return;
            }

            var manual = await DisplayPromptAsync("Cliente", "Nome do cliente:", initialValue: _clienteSelecionado);
            if (manual is not null)
            {
                _clienteSelecionado = manual.Trim();
                AtualizarLabelLinha("Cliente", string.IsNullOrWhiteSpace(_clienteSelecionado) ? "Cliente" : _clienteSelecionado);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao selecionar cliente: {ex.Message}");
        }
    }

    private void AbrirCalendarioNativo(DatePicker? picker, DateTime dataAtual, Action<DateTime> aoConfirmar)
    {
        if (picker is not null)
            picker.Date = dataAtual;

#if ANDROID
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var activity = Platform.CurrentActivity
                ?? Application.Current?.Windows.FirstOrDefault()?.Handler?.MauiContext?.Context as Android.App.Activity;
            if (activity is null)
                return;

            var dialog = new Android.App.DatePickerDialog(
                activity,
                (_, args) =>
                {
                    var selecionada = new DateTime(args.Year, args.Month + 1, args.DayOfMonth);
                    if (picker is not null)
                        picker.Date = selecionada;
                    aoConfirmar(selecionada);
                },
                dataAtual.Year,
                dataAtual.Month - 1,
                dataAtual.Day);

            dialog.Show();
        });
#else
        MainThread.BeginInvokeOnMainThread(() =>
        {
            picker?.Focus();
        });
#endif
    }

    private void OnSelecionarDataVencimento(object? sender, TappedEventArgs e)
    {
        var picker = FindByName("dpVencimento") as DatePicker;
        AbrirCalendarioNativo(picker, _dataVencimento, dt =>
        {
            _dataVencimento = dt;
            AtualizarLabelLinha("Data de venc", FormatarData(dt));
        });
    }

    private void OnDataVencimentoSelecionada(object? sender, DateChangedEventArgs e)
    {
        if (!e.NewDate.HasValue)
            return;

        _dataVencimento = e.NewDate.Value;
        AtualizarLabelLinha("Data de venc", FormatarData(_dataVencimento));
    }

    private void OnSelecionarDataPagamento(object? sender, TappedEventArgs e)
    {
        var picker = FindByName("dpPagamento") as DatePicker;
        var baseData = _dataPagamento ?? DateTime.Today;
        AbrirCalendarioNativo(picker, baseData, dt =>
        {
            _dataPagamento = dt;
            AtualizarLabelLinha("Data do pagamento", FormatarData(dt));
        });
    }

    private void OnDataPagamentoSelecionada(object? sender, DateChangedEventArgs e)
    {
        if (!e.NewDate.HasValue)
            return;

        _dataPagamento = e.NewDate.Value;
        AtualizarLabelLinha("Data do pagamento", FormatarData(_dataPagamento.Value));
    }

    private async void OnSelecionarMeioPagamento(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync(
            "Meio de pagamento",
            "Cancelar",
            null,
            "Dinheiro",
            "Pix",
            "Cartão de crédito",
            "Cartão de débito",
            "Transferência",
            "Boleto");

        if (string.IsNullOrWhiteSpace(escolha) || escolha == "Cancelar")
            return;

        _meioPagamentoSelecionado = escolha;
        AtualizarLabelLinha("Meio de pagamento", escolha);
    }

    private async void OnSalvarCustoClicked(object? sender, EventArgs e)
    {
        try
        {
            var txtValor = ObterEntryValor();
            if (!TryParseMoeda(txtValor?.Text ?? string.Empty, out var valor) || valor <= 0m)
            {
                await DisplayAlertAsync("Aviso", "Informe um valor válido maior que zero.", "OK");
                return;
            }

            var statusNormalizado = _statusSelecionado == "Em atraso" ? "Custo em atraso" : _statusSelecionado;
            var txtDescricao = ObterEntryDescricao();
            var txtAnotacoes = ObterEditorAnotacoes();

            var registro = new RegistroCustoSalvo
            {
                Tipo = "Custo",
                Status = statusNormalizado,
                Data = _dataPagamento ?? _dataVencimento,
                DataVencimento = _dataVencimento,
                DataPagamento = _dataPagamento ?? (_statusSelecionado == "Pago" ? DateTime.Today : null),
                Pedido = _pedidoSelecionado,
                Cliente = _clienteSelecionado,
                MeioPagamento = string.IsNullOrWhiteSpace(_meioPagamentoSelecionado) ? "Não informado" : _meioPagamentoSelecionado,
                Categoria = _categoriaSelecionada,
                Valor = valor,
                Descricao = (txtDescricao?.Text ?? string.Empty).Trim(),
                Anotacoes = (txtAnotacoes?.Text ?? string.Empty).Trim()
            };

            var lista = new List<RegistroCustoSalvo>();
            var jsonExistente = Preferences.Default.Get(ChaveLancamentosPrefs, string.Empty);
            if (!string.IsNullOrWhiteSpace(jsonExistente))
            {
                var existentes = JsonSerializer.Deserialize<List<RegistroCustoSalvo>>(jsonExistente);
                if (existentes is not null)
                    lista.AddRange(existentes);
            }

            lista.Add(registro);
            Preferences.Default.Set(ChaveLancamentosPrefs, JsonSerializer.Serialize(lista));

            if (Navigation.ModalStack.Count > 0)
                await Navigation.PopModalAsync();
            else if (Navigation.NavigationStack.Count > 1)
                await Navigation.PopAsync();
            else
                await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao salvar custo: {ex.Message}");
            await DisplayAlertAsync("Erro", "Não foi possível salvar o custo.", "OK");
        }
    }

    private static string FormatarData(DateTime data) => data.ToString("dd/MM/yyyy", PtBr);

    private static IEnumerable<T> BuscarElementos<T>(object? raiz) where T : class
    {
        if (raiz is null)
            yield break;

        if (raiz is T match)
            yield return match;

        if (raiz is Layout layout)
        {
            foreach (var filho in layout.Children)
                foreach (var encontrado in BuscarElementos<T>(filho))
                    yield return encontrado;
        }
        else if (raiz is ContentView cv && cv.Content is not null)
        {
            foreach (var encontrado in BuscarElementos<T>(cv.Content))
                yield return encontrado;
        }
        else if (raiz is ScrollView sv && sv.Content is not null)
        {
            foreach (var encontrado in BuscarElementos<T>(sv.Content))
                yield return encontrado;
        }
        else if (raiz is Border border && border.Content is not null)
        {
            foreach (var encontrado in BuscarElementos<T>(border.Content))
                yield return encontrado;
        }
    }

    private static bool TryParseMoeda(string texto, out decimal valor)
    {
        var limpo = texto.Replace("R$", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        if (decimal.TryParse(limpo, NumberStyles.Number | NumberStyles.Currency, PtBr, out valor))
            return true;
        if (decimal.TryParse(limpo.Replace(".", string.Empty).Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out valor))
            return true;
        valor = 0m;
        return false;
    }
}