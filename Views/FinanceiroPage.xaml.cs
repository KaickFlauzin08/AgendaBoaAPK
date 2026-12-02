using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using AgendaBoaAPK.Services;

namespace AgendaBoaAPK.Views;

public partial class FinanceiroPage : ContentPage
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private const string ChaveLancamentosPrefs = "AgendaBoa_Financeiro_Lancamentos_v1";

    private LocalDataService? _service;
    private readonly List<LancamentoFinanceiro> _lancamentosExtras = new();
    private bool _carregando;

    private sealed class LancamentoFinanceiro
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Tipo { get; set; } = "Receita";
        public string Status { get; set; } = "Recebido";
        public DateTime Data { get; set; } = DateTime.Today;
        public DateTime? DataPagamento { get; set; }
        public string Pedido { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string MeioPagamento { get; set; } = "Dinheiro";
        public string Categoria { get; set; } = "Outros";
        public decimal Valor { get; set; }
        public string ReferenteA { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public string InfoAdicionais { get; set; } = string.Empty;
        public string Anotacoes { get; set; } = string.Empty;
    }

    public FinanceiroPage()
    {
        InitializeComponent();
        _service = Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();

        CarregarLancamentosSalvos();

        _carregando = true;
        pickerPeriodo.ItemsSource = new List<string> { "Mês atual", "Hoje", "Últimos 7 dias", "Mês passado", "Ano atual" };
        pickerPeriodo.SelectedIndex = 0;
        _carregando = false;
    }

    public FinanceiroPage(LocalDataService service) : this()
    {
        _service = service;
    }

    private LocalDataService? ObterServico() =>
        _service ??= Handler?.MauiContext?.Services.GetService<LocalDataService>()
            ?? Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            CarregarLancamentosSalvos();
            await AtualizarFinanceiroAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao carregar Financeiro: {ex.Message}");
        }
    }

    private async void OnPeriodoAlterado(object? sender, EventArgs e)
    {
        if (_carregando)
            return;

        try
        {
            await AtualizarFinanceiroAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao alterar período no Financeiro: {ex.Message}");
        }
    }

    private (DateTime Inicio, DateTime Fim) ObterIntervalo()
    {
        var periodo = pickerPeriodo.SelectedItem?.ToString() ?? "Mês atual";
        var hoje = DateTime.Today;
        var inicioMes = new DateTime(hoje.Year, hoje.Month, 1);

        return periodo switch
        {
            "Hoje" => (hoje, hoje.AddDays(1).AddTicks(-1)),
            "Últimos 7 dias" => (hoje.AddDays(-6), hoje.AddDays(1).AddTicks(-1)),
            "Mês passado" => (inicioMes.AddMonths(-1), inicioMes.AddTicks(-1)),
            "Ano atual" => (new DateTime(hoje.Year, 1, 1), new DateTime(hoje.Year, 12, 31, 23, 59, 59)),
            _ => (inicioMes, inicioMes.AddMonths(1).AddTicks(-1))
        };
    }

    private async Task<List<LancamentoFinanceiro>> ObterTodosLancamentosAsync()
    {
        var lista = new List<LancamentoFinanceiro>(_lancamentosExtras);
        var servico = ObterServico();

        if (servico is not null)
        {
            try
            {
                var pedidos = await servico.GetPedidosAsync();
                foreach (var pedido in pedidos)
                {
                    var valor = ExtrairDecimal(pedido, "ValorTotal", "Valor", "Total", "Preco", "ValorRestante", "Saldo");
                    if (valor <= 0m)
                        continue;

                    var statusBruto = ExtrairTexto(pedido, "Status", "Situacao") ?? "A receber";
                    var statusNormalizado = statusBruto.Contains("Pago", StringComparison.OrdinalIgnoreCase)
                        || statusBruto.Contains("Conclu", StringComparison.OrdinalIgnoreCase)
                        || statusBruto.Contains("Recebido", StringComparison.OrdinalIgnoreCase)
                        ? "Recebido"
                        : (statusBruto.Contains("Atras", StringComparison.OrdinalIgnoreCase)
                            || statusBruto.Contains("Vencid", StringComparison.OrdinalIgnoreCase)
                            || statusBruto.Contains("Devendo", StringComparison.OrdinalIgnoreCase)
                            ? "Receita em atraso"
                            : "A receber");

                    lista.Add(new LancamentoFinanceiro
                    {
                        Id = ExtrairTexto(pedido, "Id", "Codigo") ?? Guid.NewGuid().ToString("N"),
                        Tipo = "Receita",
                        Status = statusNormalizado,
                        Data = ExtrairData(pedido, "Data", "DataPedido", "DataCriacao", "CriadoEm") ?? DateTime.Today,
                        Cliente = ExtrairTexto(pedido, "ClienteNome", "NomeCliente", "Cliente") ?? "Cliente",
                        Pedido = ExtrairTexto(pedido, "Descricao", "Servico", "Titulo", "Codigo") ?? "Pedido",
                        MeioPagamento = ExtrairTexto(pedido, "FormaPagamento", "MeioPagamento", "Pagamento") ?? "Dinheiro",
                        Valor = valor
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao ler pedidos no Financeiro: {ex.Message}");
            }
        }

        return lista;
    }

    private async Task AtualizarFinanceiroAsync()
    {
        var (inicio, fim) = ObterIntervalo();
        var todos = await ObterTodosLancamentosAsync();
        var filtrados = todos.Where(l => l.Data >= inicio && l.Data <= fim).ToList();

        var recebido = filtrados.Where(l => l.Tipo == "Receita" && l.Status == "Recebido").Sum(l => l.Valor);
        var aReceber = filtrados.Where(l => l.Tipo == "Receita" && l.Status == "A receber").Sum(l => l.Valor);
        var receitaAtraso = filtrados.Where(l => l.Tipo == "Receita" && l.Status == "Receita em atraso").Sum(l => l.Valor);
        var receitaTotal = recebido + aReceber + receitaAtraso;

        var custoPago = filtrados.Where(l => l.Tipo == "Custo" && l.Status == "Pago").Sum(l => l.Valor);
        var custoPrevisto = filtrados.Where(l => l.Tipo == "Custo" && l.Status == "Previsto").Sum(l => l.Valor);
        var custoAtraso = filtrados.Where(l => l.Tipo == "Custo" && l.Status == "Custo em atraso").Sum(l => l.Valor);
        var custoTotal = custoPago + custoPrevisto + custoAtraso;

        var resultado = recebido - custoPago;

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            AtualizarValoresVisuaisNaTela(
                recebido,
                aReceber,
                receitaAtraso,
                receitaTotal,
                custoPago,
                custoPrevisto,
                custoAtraso,
                custoTotal,
                resultado);
        });
    }

    private void AtualizarValoresVisuaisNaTela(
        decimal recebido,
        decimal aReceber,
        decimal receitaAtraso,
        decimal receitaTotal,
        decimal custoPago,
        decimal custoPrevisto,
        decimal custoAtraso,
        decimal custoTotal,
        decimal resultado)
    {
        var secaoAtual = string.Empty;

        foreach (var grid in BuscarGrids(Content))
        {
            var labels = grid.Children.OfType<Label>().OrderBy(l => Grid.GetColumn(l)).ToList();
            if (labels.Count < 2)
                continue;

            var primeiro = labels[0].Text ?? string.Empty;
            var segundo = labels[1];

            if (primeiro.Contains("Recebido", StringComparison.OrdinalIgnoreCase))
            {
                secaoAtual = "Receita";
                segundo.Text = FormatarMoeda(recebido);
            }
            else if (primeiro.Contains("A receber", StringComparison.OrdinalIgnoreCase))
            {
                secaoAtual = "Receita";
                segundo.Text = FormatarMoeda(aReceber);
            }
            else if (primeiro.Contains("Pago", StringComparison.OrdinalIgnoreCase))
            {
                secaoAtual = "Custo";
                segundo.Text = FormatarMoeda(custoPago);
            }
            else if (primeiro.Contains("Previsto", StringComparison.OrdinalIgnoreCase))
            {
                secaoAtual = "Custo";
                segundo.Text = FormatarMoeda(custoPrevisto);
            }
            else if (primeiro.Contains("Em atraso", StringComparison.OrdinalIgnoreCase))
            {
                segundo.Text = secaoAtual == "Custo"
                    ? FormatarMoeda(custoAtraso)
                    : FormatarMoeda(receitaAtraso);
            }
            else if (primeiro.Contains("Receita total", StringComparison.OrdinalIgnoreCase))
            {
                segundo.Text = FormatarMoeda(receitaTotal);
            }
            else if (primeiro.Contains("Custo total", StringComparison.OrdinalIgnoreCase))
            {
                segundo.Text = FormatarMoeda(custoTotal);
            }
        }

        foreach (var label in BuscarLabels(Content))
        {
            if ((label.Text ?? string.Empty).StartsWith("Resultado:", StringComparison.OrdinalIgnoreCase))
            {
                label.Text = $"Resultado: {FormatarMoeda(resultado)}";
            }
        }
    }

    private static IEnumerable<Grid> BuscarGrids(object? raiz)
    {
        if (raiz is null)
            yield break;

        if (raiz is Grid g)
            yield return g;

        if (raiz is Layout layout)
        {
            foreach (var filho in layout.Children)
                foreach (var encontrado in BuscarGrids(filho))
                    yield return encontrado;
        }
        else if (raiz is ContentView cv && cv.Content is not null)
        {
            foreach (var encontrado in BuscarGrids(cv.Content))
                yield return encontrado;
        }
        else if (raiz is ScrollView sv && sv.Content is not null)
        {
            foreach (var encontrado in BuscarGrids(sv.Content))
                yield return encontrado;
        }
        else if (raiz is Border border && border.Content is not null)
        {
            foreach (var encontrado in BuscarGrids(border.Content))
                yield return encontrado;
        }
    }

    private static IEnumerable<Label> BuscarLabels(object? raiz)
    {
        if (raiz is null)
            yield break;

        if (raiz is Label lbl)
            yield return lbl;

        if (raiz is Layout layout)
        {
            foreach (var filho in layout.Children)
                foreach (var encontrado in BuscarLabels(filho))
                    yield return encontrado;
        }
        else if (raiz is ContentView cv && cv.Content is not null)
        {
            foreach (var encontrado in BuscarLabels(cv.Content))
                yield return encontrado;
        }
        else if (raiz is ScrollView sv && sv.Content is not null)
        {
            foreach (var encontrado in BuscarLabels(sv.Content))
                yield return encontrado;
        }
        else if (raiz is Border border && border.Content is not null)
        {
            foreach (var encontrado in BuscarLabels(border.Content))
                yield return encontrado;
        }
    }

    private async void OnAbrirListaStatus(object? sender, TappedEventArgs e)
    {
        try
        {
            var status = e.Parameter?.ToString() ?? "Recebido";
            var pagina = new LancamentosStatusPage(status, ObterServico());
            await Navigation.PushModalAsync(pagina);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao abrir lista de status: {ex.Message}");
        }
    }

    private async void OnSalvarRecebimento(object? sender, TappedEventArgs e)
    {
        try
        {
            // abre o formulário "Recebimento" que já existe no DetalhePedidoPage
            await Shell.Current.GoToAsync(nameof(DetalhePedidoPage), new Dictionary<string, object>
            {
                ["DataEmissao"] = DateTime.Now.ToString("dd/MM/yyyy", PtBr),
                ["AbrirRecebimento"] = true
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao abrir o recebimento: {ex.Message}");
            await DisplayAlertAsync("Recebimento", $"Não foi possível abrir o recebimento: {ex.Message}", "OK");
        }
    }

    private async Task FluxoSalvarRecebimentoAsync(string statusInicial)
    {
        var status = await DisplayActionSheetAsync("Status do recebimento", "Cancelar", null, "Recebido", "A receber", "Receita em atraso");
        if (string.IsNullOrWhiteSpace(status) || status == "Cancelar")
            status = statusInicial;

        var cliente = await DisplayPromptAsync("Recebimento", "Cliente (ex.: Kakaka):", placeholder: "Nome do cliente");
        if (cliente is null)
            return;

        var valorTexto = await DisplayPromptAsync("Recebimento", "Valor (ex.: 50.000,00):", placeholder: "0,00", keyboard: Keyboard.Numeric);
        if (string.IsNullOrWhiteSpace(valorTexto) || !TryParseMoeda(valorTexto, out var valor) || valor <= 0m)
        {
            await DisplayAlertAsync("Aviso", "Informe um valor válido maior que zero.", "OK");
            return;
        }

        var meio = await DisplayActionSheetAsync("Meio de pagamento", "Cancelar", null, "Dinheiro", "Pix", "Cartão de crédito", "Cartão de débito", "Transferência");
        if (string.IsNullOrWhiteSpace(meio) || meio == "Cancelar")
            meio = "Dinheiro";

        var pedido = await DisplayPromptAsync("Pedido", "Pedido vinculado (opcional):", placeholder: "Ex.: Pedido #12") ?? string.Empty;
        var referenteA = await DisplayPromptAsync("Recebimento", "Este valor refere-se a... (ex.: parcela 1/3, sinal de 50%):", placeholder: "Referência") ?? string.Empty;
        var infoAdicionais = await DisplayPromptAsync("Informações adicionais", "Informações adicionais (opcional):", placeholder: "Opcional") ?? string.Empty;
        var anotacoes = await DisplayPromptAsync("Anotações", "Anotações (não ficará visível pro seu cliente):", placeholder: "Opcional") ?? string.Empty;

        var novo = new LancamentoFinanceiro
        {
            Tipo = "Receita",
            Status = status,
            Data = DateTime.Today,
            DataPagamento = status == "Recebido" ? DateTime.Today : null,
            Cliente = string.IsNullOrWhiteSpace(cliente) ? "Cliente" : cliente.Trim(),
            Pedido = pedido.Trim(),
            MeioPagamento = meio,
            Valor = valor,
            ReferenteA = referenteA.Trim(),
            InfoAdicionais = infoAdicionais.Trim(),
            Anotacoes = anotacoes.Trim()
        };

        _lancamentosExtras.Add(novo);
        SalvarLancamentosNoPrefs();
        await AtualizarFinanceiroAsync();

        if (status == "Recebido")
        {
            var emitir = await DisplayAlertAsync("Recebimento salvo", $"Recebimento de {FormatarMoeda(valor)} salvo. Deseja emitir o recibo agora?", "Emitir recibo", "OK");
            if (emitir)
                await ExibirDetalheEEmitirReciboAsync(novo);
        }
        else
        {
            await DisplayAlertAsync("Recebimento salvo", $"Recebimento de {FormatarMoeda(valor)} salvo.", "OK");
        }
    }

    private async void OnSalvarCusto(object? sender, TappedEventArgs e)
    {
        try
        {
            await AbrirPaginaCustoAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao abrir CustoPage: {ex.Message}");
        }
    }

    private async Task AbrirPaginaCustoAsync()
    {
        var servico = ObterServico();
        var paginaCusto = servico is not null ? new CustoPage(servico) : new CustoPage();
        await Navigation.PushModalAsync(paginaCusto);
    }

    private async void OnEmitirReciboAtalho(object? sender, TappedEventArgs e)
    {
        try
        {
            var todos = await ObterTodosLancamentosAsync();

            var opcoes = todos
                .Where(l => l.Tipo == "Receita" && l.Status == "Recebido")
                .OrderByDescending(l => l.Data)
                .Select(l => new ReciboOpcao
                {
                    Id = l.Id,
                    Cliente = string.IsNullOrWhiteSpace(l.Cliente) ? "Cliente" : l.Cliente.Trim(),
                    Valor = l.Valor,
                    Data = l.Data,
                    MeioPagamento = l.MeioPagamento,
                    ReferenteA = l.ReferenteA,
                    InfoAdicionais = l.InfoAdicionais
                })
                .ToList();

            await Navigation.PushModalAsync(new ReciboPage(opcoes));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao abrir a tela de recibo: {ex.Message}");
        }
    }

    private async Task ExibirDetalheEEmitirReciboAsync(LancamentoFinanceiro item)
    {
        try
        {
            var modelo = AgendaBoaAPK.Models.DocumentoModel.NovoRecibo(
                item.Cliente,
                item.Valor,
                item.Data,
                item.MeioPagamento,
                item.ReferenteA,
                item.InfoAdicionais,
                item.Id);

            // garante que a rota existe (se você já registrou no AppShell, o erro é ignorado)
            try { Routing.RegisterRoute("documento", typeof(DocumentoPage)); }
            catch (ArgumentException) { }

            await Shell.Current.GoToAsync("documento", new Dictionary<string, object>
            {
                ["Documento"] = modelo
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao abrir o recibo: {ex.Message}");
            await DisplayAlertAsync("Erro", $"Não foi possível abrir o recibo: {ex.Message}", "OK");
        }
    }

    private async void OnVerGraficos(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//gestao");

    private void CarregarLancamentosSalvos()
    {
        try
        {
            var json = Preferences.Default.Get(ChaveLancamentosPrefs, string.Empty);
            if (string.IsNullOrWhiteSpace(json))
                return;

            var itens = JsonSerializer.Deserialize<List<LancamentoFinanceiro>>(json);
            if (itens is not null)
            {
                _lancamentosExtras.Clear();
                _lancamentosExtras.AddRange(itens);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao carregar lançamentos salvos: {ex.Message}");
        }
    }

    private void SalvarLancamentosNoPrefs()
    {
        try
        {
            var json = JsonSerializer.Serialize(_lancamentosExtras);
            Preferences.Default.Set(ChaveLancamentosPrefs, json);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao salvar lançamentos: {ex.Message}");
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

    private static DateTime? ExtrairData(object obj, params string[] nomesPropriedades)
    {
        var tipo = obj.GetType();
        foreach (var nome in nomesPropriedades)
        {
            var val = tipo.GetProperty(nome)?.GetValue(obj);
            if (val is DateTime dt)
                return dt;
            if (val is string s && DateTime.TryParse(s, PtBr, DateTimeStyles.None, out var parsed))
                return parsed;
        }
        return null;
    }

    private static decimal ExtrairDecimal(object obj, params string[] nomesPropriedades)
    {
        var tipo = obj.GetType();
        foreach (var nome in nomesPropriedades)
        {
            var val = tipo.GetProperty(nome)?.GetValue(obj);
            if (val is decimal d) return d;
            if (val is double db) return Convert.ToDecimal(db);
            if (val is float f) return Convert.ToDecimal(f);
            if (val is int i) return i;
            if (val is string s && decimal.TryParse(s, NumberStyles.Any, PtBr, out var parsed))
                return parsed;
        }
        return 0m;
    }

    private static string? ExtrairTexto(object obj, params string[] nomesPropriedades)
    {
        var tipo = obj.GetType();
        foreach (var nome in nomesPropriedades)
        {
            var val = tipo.GetProperty(nome)?.GetValue(obj)?.ToString();
            if (!string.IsNullOrWhiteSpace(val))
                return val.Trim();
        }
        return null;
    }

    private static string FormatarMoeda(decimal valor) => string.Format(PtBr, "{0:C}", valor);
}