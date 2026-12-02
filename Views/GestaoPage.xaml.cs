using System.Collections;
using System.Diagnostics;
using System.Globalization;
using AgendaBoaAPK.Services;

namespace AgendaBoaAPK.Views;

public partial class GestaoPage : ContentPage
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    private LocalDataService? _service;
    private string _periodoSelecionado = "Mês atual";
    private DateTime _mesEspecifico = DateTime.Today;

    public GestaoPage()
    {
        InitializeComponent();
        _service = Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();
        DestacarPeriodoNoMenu(_periodoSelecionado);
    }

    public GestaoPage(LocalDataService service) : this()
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
            await AtualizarPainelAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao carregar Gestão: {ex.Message}");
        }
    }

    private void OnAbrirMenuPeriodo(object? sender, TappedEventArgs e)
    {
        DestacarPeriodoNoMenu(_periodoSelecionado);
        overlayPeriodo.IsVisible = true;
    }

    private void OnFecharMenuPeriodo(object? sender, TappedEventArgs e)
    {
        overlayPeriodo.IsVisible = false;
    }

    private async void OnEscolherPeriodo(object? sender, TappedEventArgs e)
    {
        try
        {
            var escolha = e.Parameter?.ToString() ?? _periodoSelecionado;
            overlayPeriodo.IsVisible = false;

            if (escolha == "Selecionar mês específico")
            {
                var meses = Enumerable.Range(0, 12)
                    .Select(i => new DateTime(DateTime.Today.Year, i + 1, 1).ToString("MMMM/yyyy", PtBr))
                    .ToArray();

                var mesEscolhido = await DisplayActionSheetAsync("Selecionar mês específico", "Cancelar", null, meses);
                if (string.IsNullOrWhiteSpace(mesEscolhido) || mesEscolhido == "Cancelar")
                    return;

                if (DateTime.TryParseExact(mesEscolhido, "MMMM/yyyy", PtBr, DateTimeStyles.None, out var dataMes))
                    _mesEspecifico = dataMes;
            }

            _periodoSelecionado = escolha;
            lblPeriodoAtual.Text = escolha == "Selecionar mês específico"
                ? _mesEspecifico.ToString("MMMM/yyyy", PtBr)
                : escolha;

            DestacarPeriodoNoMenu(_periodoSelecionado);
            await AtualizarPainelAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao escolher período: {ex.Message}");
        }
    }

    private void DestacarPeriodoNoMenu(string periodo)
    {
        var itens = new[]
        {
            (itemPeriodoHoje, "Hoje"),
            (itemPeriodoMesAtual, "Mês atual"),
            (itemPeriodoMesPassado, "Mês passado"),
            (itemPeriodo30Dias, "Últimos 30 dias"),
            (itemPeriodo3Meses, "Últimos 3 meses"),
            (itemPeriodoProximos3, "Próximos 3 meses"),
            (itemPeriodoEsteAno, "Este ano"),
            (itemPeriodoAnoPassado, "Ano passado"),
            (itemPeriodoMesEspecifico, "Selecionar mês específico")
        };

        foreach (var (border, nome) in itens)
        {
            border.BackgroundColor = string.Equals(nome, periodo, StringComparison.OrdinalIgnoreCase)
                ? Color.FromArgb("#EFEDF9")
                : Colors.Transparent;
        }
    }

    private async void OnInfoCard(object? sender, TappedEventArgs e)
    {
        var msg = e.Parameter?.ToString();
        if (!string.IsNullOrWhiteSpace(msg))
            await DisplayAlertAsync("Informação", msg, "OK");
    }

    private (DateTime Inicio, DateTime Fim) ObterIntervaloAtual()
    {
        var hoje = DateTime.Today;
        var inicioMes = new DateTime(hoje.Year, hoje.Month, 1);

        return _periodoSelecionado switch
        {
            "Hoje" => (hoje, hoje.AddDays(1).AddTicks(-1)),
            "Mês atual" => (inicioMes, inicioMes.AddMonths(1).AddTicks(-1)),
            "Mês passado" => (inicioMes.AddMonths(-1), inicioMes.AddTicks(-1)),
            "Últimos 30 dias" => (hoje.AddDays(-29), hoje.AddDays(1).AddTicks(-1)),
            "Últimos 3 meses" => (inicioMes.AddMonths(-2), inicioMes.AddMonths(1).AddTicks(-1)),
            "Próximos 3 meses" => (inicioMes, inicioMes.AddMonths(3).AddTicks(-1)),
            "Este ano" => (new DateTime(hoje.Year, 1, 1), new DateTime(hoje.Year, 12, 31, 23, 59, 59)),
            "Ano passado" => (new DateTime(hoje.Year - 1, 1, 1), new DateTime(hoje.Year - 1, 12, 31, 23, 59, 59)),
            "Selecionar mês específico" => (
                new DateTime(_mesEspecifico.Year, _mesEspecifico.Month, 1),
                new DateTime(_mesEspecifico.Year, _mesEspecifico.Month, 1).AddMonths(1).AddTicks(-1)
            ),
            _ => (inicioMes, inicioMes.AddMonths(1).AddTicks(-1))
        };
    }

    private async Task AtualizarPainelAsync()
    {
        var servico = ObterServico();
        var (inicio, fim) = ObterIntervaloAtual();

        var clientes = servico is not null ? await servico.GetClientesAsync() : new();
        var pedidos = servico is not null ? await servico.GetPedidosAsync() : new();
        var custos = await ObterCustosOpcionalAsync(servico);

        var clientesNoPeriodo = clientes
            .Where(c => EstaNoPeriodo(ExtrairData(c, "DataCadastro", "CriadoEm", "Data"), inicio, fim, considerarSemDataNoPeriodo: true))
            .ToList();

        var pedidosNoPeriodo = pedidos
            .Where(p => EstaNoPeriodo(ExtrairData(p, "Data", "DataPedido", "DataCriacao", "CriadoEm"), inicio, fim, considerarSemDataNoPeriodo: true))
            .ToList();

        var custosNoPeriodo = custos
            .Where(c => EstaNoPeriodo(ExtrairData(c, "Data", "DataVencimento", "CriadoEm"), inicio, fim, considerarSemDataNoPeriodo: true))
            .ToList();

        decimal receitaTotal = 0m;
        decimal recebidoTotal = 0m;
        decimal emAtrasoTotal = 0m;
        decimal aReceberTotal = 0m;

        var porMeioPagamento = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var porClienteConcluido = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        foreach (var pedido in pedidosNoPeriodo)
        {
            var valor = ExtrairDecimal(pedido, "ValorTotal", "Valor", "Total", "Preco", "ValorRestante", "Saldo");
            var status = ExtrairTexto(pedido, "Status", "Situacao") ?? string.Empty;
            var meio = ExtrairTexto(pedido, "FormaPagamento", "MeioPagamento", "Pagamento") ?? "Não informado";
            var clienteNome = ExtrairTexto(pedido, "ClienteNome", "NomeCliente", "Cliente") ?? "Cliente";

            receitaTotal += valor;

            var pago = status.Contains("Pago", StringComparison.OrdinalIgnoreCase)
                || status.Contains("Conclu", StringComparison.OrdinalIgnoreCase)
                || status.Contains("Recebido", StringComparison.OrdinalIgnoreCase);

            var atrasado = status.Contains("Atraso", StringComparison.OrdinalIgnoreCase)
                || status.Contains("Vencid", StringComparison.OrdinalIgnoreCase)
                || status.Contains("Devendo", StringComparison.OrdinalIgnoreCase);

            if (pago)
            {
                recebidoTotal += valor;
                porMeioPagamento[meio] = porMeioPagamento.GetValueOrDefault(meio) + valor;
                porClienteConcluido[clienteNome] = porClienteConcluido.GetValueOrDefault(clienteNome) + valor;
            }
            else if (atrasado)
            {
                emAtrasoTotal += valor;
                aReceberTotal += valor;
            }
            else
            {
                aReceberTotal += valor;
            }
        }

        decimal custoTotal = 0m;
        decimal custosPagos = 0m;
        decimal custosPrevistos = 0m;

        foreach (var custo in custosNoPeriodo)
        {
            var valor = ExtrairDecimal(custo, "Valor", "ValorTotal", "Total");
            var status = ExtrairTexto(custo, "Status", "Situacao") ?? string.Empty;
            custoTotal += valor;

            if (status.Contains("Pago", StringComparison.OrdinalIgnoreCase) || status.Contains("Quitad", StringComparison.OrdinalIgnoreCase))
                custosPagos += valor;
            else
                custosPrevistos += valor;
        }

        var origens = clientesNoPeriodo
            .Select(c => ExtrairTexto(c, "Origem", "Canal", "ComoConheceu") ?? "Não informado")
            .Where(o => !string.IsNullOrWhiteSpace(o))
            .GroupBy(o => o, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .Select(g => string.Format(PtBr, "{0}: {1}", g.Key, g.Count()))
            .ToList();

        var topClientes = porClienteConcluido
            .OrderByDescending(kv => kv.Value)
            .Take(5)
            .Select((kv, idx) => string.Format(PtBr, "{0}. {1} ({2:C})", idx + 1, kv.Key, kv.Value))
            .ToList();

        var dataRef = clientesNoPeriodo
            .Select(c => ExtrairData(c, "DataCadastro", "CriadoEm", "Data"))
            .FirstOrDefault(d => d.HasValue) ?? DateTime.Today;

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            ConfigurarCard(
                receitaTotal > 0 || custoTotal > 0,
                lblGraficoReceitaCusto,
                lblDetalheReceitaCusto,
                lblLegendaReceitaCusto,
                string.Format(PtBr, "Receita: {0:C} • Custo: {1:C}", receitaTotal, custoTotal));

            ConfigurarCard(
                recebidoTotal > 0 || custosPagos > 0,
                lblGraficoRecebidoCustos,
                lblDetalheRecebidoCustos,
                lblLegendaRecebidoCustos,
                string.Format(PtBr, "Recebido: {0:C} • Custos pagos: {1:C}", recebidoTotal, custosPagos));

            ConfigurarCard(
                porMeioPagamento.Count > 0,
                lblGraficoMeiosPagamento,
                lblDetalheMeiosPagamento,
                lblLegendaMeiosPagamento,
                string.Join(" • ", porMeioPagamento.Select(kv => string.Format(PtBr, "{0}: {1:C}", kv.Key, kv.Value))));

            ConfigurarCard(
                recebidoTotal > 0 || emAtrasoTotal > 0,
                lblGraficoRecebidoAtraso,
                lblDetalheRecebidoAtraso,
                lblLegendaRecebidoAtraso,
                string.Format(PtBr, "Recebido: {0:C} • Em atraso: {1:C}", recebidoTotal, emAtrasoTotal));

            ConfigurarCard(
                custosPagos > 0,
                lblGraficoCustosPagos,
                lblDetalheCustosPagos,
                lblLegendaCustosPagos,
                string.Format(PtBr, "{0:C}", custosPagos));

            ConfigurarCard(
                aReceberTotal > 0 || custosPrevistos > 0,
                lblGraficoAReceberPrevistos,
                lblDetalheAReceberPrevistos,
                lblLegendaAReceberPrevistos,
                string.Format(PtBr, "A receber: {0:C} • Previstos: {1:C}", aReceberTotal, custosPrevistos));

            ConfigurarCard(
                topClientes.Count > 0,
                lblGraficoTopClientes,
                lblDetalheTopClientes,
                lblLegendaTopClientes,
                string.Join("\n", topClientes));

            // Card Clientes novos com barra e rodapé igual à captura
            var qtdNovos = clientesNoPeriodo.Count;
            var maxEixo = Math.Max(1, qtdNovos);
            lblEixoTopoClientes.Text = string.Format(PtBr, "{0}", maxEixo);
            barraClientesNovos.HeightRequest = qtdNovos > 0 ? 105 : 0;
            lblDataReferenciaClientes.Text = string.Format(PtBr, "{0:dd/MM/yyyy}", dataRef);
            lblVariacaoClientesNovos.Text = string.Format(PtBr, "+{0}", qtdNovos);

            ConfigurarCard(
                origens.Count > 0,
                lblGraficoClientesOrigem,
                lblDetalheClientesOrigem,
                lblLegendaClientesOrigem,
                string.Join(" • ", origens));
        });
    }

    private static void ConfigurarCard(
        bool possuiDados,
        Label iconeVazio,
        Label detalheValor,
        Label legendaInferior,
        string resumo)
    {
        if (possuiDados)
        {
            iconeVazio.IsVisible = false;
            detalheValor.IsVisible = true;
            detalheValor.Text = resumo;
            legendaInferior.Text = resumo;
        }
        else
        {
            iconeVazio.IsVisible = true;
            detalheValor.IsVisible = false;
            detalheValor.Text = string.Empty;
            legendaInferior.Text = "Nenhuma informação disponível";
        }
    }

    private static async Task<List<object>> ObterCustosOpcionalAsync(LocalDataService? servico)
    {
        if (servico is null)
            return new List<object>();

        var metodo = servico.GetType().GetMethod("GetCustosAsync")
            ?? servico.GetType().GetMethod("GetDespesasAsync");

        if (metodo is null || metodo.GetParameters().Length != 0)
            return new List<object>();

        try
        {
            var retorno = metodo.Invoke(servico, null);
            if (retorno is not Task task)
                return new List<object>();

            await task.ConfigureAwait(false);

            var tipoTask = task.GetType();
            if (!tipoTask.IsGenericType)
                return new List<object>();

            var resultProp = tipoTask.GetProperty("Result");
            if (resultProp?.GetValue(task) is IEnumerable enumerable)
                return enumerable.Cast<object>().ToList();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Custos opcionais indisponíveis: {ex.Message}");
        }

        return new List<object>();
    }

    private static bool EstaNoPeriodo(DateTime? data, DateTime inicio, DateTime fim, bool considerarSemDataNoPeriodo) =>
        data.HasValue ? (data.Value >= inicio && data.Value <= fim) : considerarSemDataNoPeriodo;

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
}