using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using AgendaBoaAPK.Services;

namespace AgendaBoaAPK.Views;

public partial class LancamentosStatusPage : ContentPage
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private const string ChaveLancamentosPrefs = "AgendaBoa_Financeiro_Lancamentos_v1";

    private readonly string _statusChave;
    private readonly LocalDataService? _service;
    private bool _mostrarDetalhes;
    private bool _ordenarPorValorDesc;
    private string _filtroTexto = string.Empty;
    private List<ItemVisualLancamento> _itensAtuais = new();

    public sealed class ItemVisualLancamento
    {
        public string Id { get; set; } = string.Empty;
        public string Tipo { get; set; } = "Receita";
        public string Status { get; set; } = "Recebido";
        public DateTime Data { get; set; } = DateTime.Today;
        public string GrupoData { get; set; } = "Hoje";
        public string NomePrincipal { get; set; } = "Cliente";
        public decimal Valor { get; set; }
        public string ValorFormatado { get; set; } = "R$ 0,00";
        public string MeioPagamento { get; set; } = "Dinheiro";
        public string Categoria { get; set; } = "Outros";
        public string ReferenteA { get; set; } = string.Empty;
        public string InfoAdicionais { get; set; } = string.Empty;
    }

    private sealed class LancamentoArmazenado
    {
        public string Id { get; set; } = string.Empty;
        public string Tipo { get; set; } = "Receita";
        public string Status { get; set; } = "Recebido";
        public DateTime Data { get; set; } = DateTime.Today;
        public string Pedido { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public string MeioPagamento { get; set; } = "Dinheiro";
        public string Categoria { get; set; } = "Outros";
        public decimal Valor { get; set; }
        public string ReferenteA { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public string InfoAdicionais { get; set; } = string.Empty;
    }

    public LancamentosStatusPage(string statusChave, LocalDataService? service = null)
    {
        InitializeComponent();
        _statusChave = string.IsNullOrWhiteSpace(statusChave) ? "Recebido" : statusChave;
        _service = service ?? Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();
        ConfigurarTextosDoStatus();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await CarregarListaAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao carregar lista de status: {ex.Message}");
        }
    }

    private bool EhCusto =>
        _statusChave.StartsWith("Custo", StringComparison.OrdinalIgnoreCase)
        || string.Equals(_statusChave, "Pago", StringComparison.OrdinalIgnoreCase)
        || string.Equals(_statusChave, "Previsto", StringComparison.OrdinalIgnoreCase);

    private void ConfigurarTextosDoStatus()
    {
        if (string.Equals(_statusChave, "Recebido", StringComparison.OrdinalIgnoreCase))
        {
            lblTituloTopo.Text = "Recebido";
            lblTituloVazio.Text = "Nenhum recebimento por aqui";
            lblSubtituloVazio.Text = "Comece lançando um valor recebido.";
            btnAcaoPrincipal.Text = "lançar recebimento";
        }
        else if (string.Equals(_statusChave, "A receber", StringComparison.OrdinalIgnoreCase))
        {
            lblTituloTopo.Text = "A receber";
            lblTituloVazio.Text = "Quanto você tem pra receber?";
            lblSubtituloVazio.Text = "Você pode lançar aqui seus valores a receber.";
            btnAcaoPrincipal.Text = "lançar recebimento";
        }
        else if (string.Equals(_statusChave, "Receita em atraso", StringComparison.OrdinalIgnoreCase)
            || string.Equals(_statusChave, "Em atraso", StringComparison.OrdinalIgnoreCase))
        {
            lblTituloTopo.Text = "Em atraso";
            lblTituloVazio.Text = "Quanto seus clientes estão te devendo?";
            lblSubtituloVazio.Text = "Comece lançando um valor em atraso.";
            btnAcaoPrincipal.Text = "lançar recebimento";
        }
        else if (string.Equals(_statusChave, "Pago", StringComparison.OrdinalIgnoreCase))
        {
            lblTituloTopo.Text = "Custos pagos";
            lblTituloVazio.Text = "Mantenha seus custos sob controle";
            lblSubtituloVazio.Text = "Comece lançando um custo";
            btnAcaoPrincipal.Text = "novo custo";
        }
        else if (string.Equals(_statusChave, "Previsto", StringComparison.OrdinalIgnoreCase))
        {
            lblTituloTopo.Text = "Custos previstos";
            lblTituloVazio.Text = "Mantenha seus custos sob controle";
            lblSubtituloVazio.Text = "Comece lançando um custo";
            btnAcaoPrincipal.Text = "novo custo";
        }
        else
        {
            lblTituloTopo.Text = "Custos em atraso";
            lblTituloVazio.Text = "Mantenha seus custos sob controle";
            lblSubtituloVazio.Text = "Comece lançando um custo";
            btnAcaoPrincipal.Text = "novo custo";
        }
    }

    private async Task CarregarListaAsync()
    {
        var brutos = new List<LancamentoArmazenado>();

        var json = Preferences.Default.Get(ChaveLancamentosPrefs, string.Empty);
        if (!string.IsNullOrWhiteSpace(json))
        {
            var salvos = JsonSerializer.Deserialize<List<LancamentoArmazenado>>(json);
            if (salvos is not null)
                brutos.AddRange(salvos);
        }

        if (!EhCusto && _service is not null)
        {
            try
            {
                var pedidos = await _service.GetPedidosAsync();
                foreach (var p in pedidos)
                {
                    var valor = ExtrairDecimal(p, "ValorTotal", "Valor", "Total", "Preco", "ValorRestante", "Saldo");
                    if (valor <= 0m)
                        continue;

                    var stBruto = ExtrairTexto(p, "Status", "Situacao") ?? "A receber";
                    var stNorm = stBruto.Contains("Pago", StringComparison.OrdinalIgnoreCase)
                        || stBruto.Contains("Conclu", StringComparison.OrdinalIgnoreCase)
                        || stBruto.Contains("Recebido", StringComparison.OrdinalIgnoreCase)
                        ? "Recebido"
                        : (stBruto.Contains("Atras", StringComparison.OrdinalIgnoreCase)
                            || stBruto.Contains("Vencid", StringComparison.OrdinalIgnoreCase)
                            || stBruto.Contains("Devendo", StringComparison.OrdinalIgnoreCase)
                            ? "Receita em atraso"
                            : "A receber");

                    brutos.Add(new LancamentoArmazenado
                    {
                        Id = ExtrairTexto(p, "Id", "Codigo") ?? Guid.NewGuid().ToString("N"),
                        Tipo = "Receita",
                        Status = stNorm,
                        Data = ExtrairData(p, "Data", "DataPedido", "DataCriacao", "CriadoEm") ?? DateTime.Today,
                        Cliente = ExtrairTexto(p, "ClienteNome", "NomeCliente", "Cliente") ?? "Cliente",
                        Descricao = ExtrairTexto(p, "Descricao", "Servico", "Titulo", "Codigo") ?? "Pedido",
                        MeioPagamento = ExtrairTexto(p, "FormaPagamento", "MeioPagamento", "Pagamento") ?? "Dinheiro",
                        Valor = valor
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao carregar pedidos na lista de status: {ex.Message}");
            }
        }

        var filtrados = brutos
            .Where(x => StatusCorresponde(x.Status, _statusChave))
            .Where(x => string.IsNullOrWhiteSpace(_filtroTexto)
                || x.Cliente.Contains(_filtroTexto, StringComparison.OrdinalIgnoreCase)
                || x.Descricao.Contains(_filtroTexto, StringComparison.OrdinalIgnoreCase)
                || x.Categoria.Contains(_filtroTexto, StringComparison.OrdinalIgnoreCase))
            .ToList();

        filtrados = _ordenarPorValorDesc
            ? filtrados.OrderByDescending(x => x.Valor).ToList()
            : filtrados.OrderByDescending(x => x.Data).ToList();

        _itensAtuais = filtrados.Select(x =>
        {
            var baseNome = !string.IsNullOrWhiteSpace(x.Cliente)
                ? x.Cliente
                : (!string.IsNullOrWhiteSpace(x.Descricao) ? x.Descricao : x.Categoria);

            var detalheExtra = _mostrarDetalhes
                ? $" • {x.MeioPagamento} • {x.Data:dd/MM/yyyy}"
                : string.Empty;

            return new ItemVisualLancamento
            {
                Id = x.Id,
                Tipo = x.Tipo,
                Status = x.Status,
                Data = x.Data,
                GrupoData = x.Data.Date == DateTime.Today ? "Hoje" : x.Data.ToString("dd/MM/yyyy", PtBr),
                NomePrincipal = baseNome + detalheExtra,
                Valor = x.Valor,
                ValorFormatado = FormatarMoeda(x.Valor),
                MeioPagamento = x.MeioPagamento,
                Categoria = x.Categoria,
                ReferenteA = x.ReferenteA,
                InfoAdicionais = x.InfoAdicionais
            };
        }).ToList();

        cvLancamentos.ItemsSource = _itensAtuais;
        var temItens = _itensAtuais.Count > 0;
        layoutVazio.IsVisible = !temItens;
        layoutPreenchido.IsVisible = temItens;
        lblTotal.Text = FormatarMoeda(_itensAtuais.Sum(i => i.Valor));
    }

    private static bool StatusCorresponde(string itemStatus, string alvoStatus)
    {
        if (string.Equals(itemStatus, alvoStatus, StringComparison.OrdinalIgnoreCase))
            return true;

        if (string.Equals(alvoStatus, "Em atraso", StringComparison.OrdinalIgnoreCase)
            && string.Equals(itemStatus, "Receita em atraso", StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    private async void OnVoltarClicked(object? sender, TappedEventArgs e)
    {
        try
        {
            if (Navigation.NavigationStack.Count > 1)
                await Navigation.PopAsync();
            else if (Navigation.ModalStack.Count > 0)
                await Navigation.PopModalAsync();
            else
                await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro ao voltar da lista de status: {ex.Message}");
        }
    }

    private async void OnFiltroOrdemDetalhesClicked(object? sender, TappedEventArgs e)
    {
        var escolha = await DisplayActionSheetAsync(
            "Filtro, ordem e detalhes",
            "Fechar",
            null,
            "Filtrar por nome/descrição",
            _ordenarPorValorDesc ? "Ordenar por data mais recente" : "Ordenar por maior valor",
            _mostrarDetalhes ? "Ocultar detalhes na linha" : "Mostrar detalhes na linha",
            "Limpar filtro e ordem");

        if (escolha == "Filtrar por nome/descrição")
        {
            var termo = await DisplayPromptAsync("Filtrar", "Digite cliente, descrição ou categoria:", initialValue: _filtroTexto);
            if (termo is not null)
                _filtroTexto = termo.Trim();
        }
        else if (escolha == "Ordenar por data mais recente" || escolha == "Ordenar por maior valor")
        {
            _ordenarPorValorDesc = !_ordenarPorValorDesc;
        }
        else if (escolha == "Ocultar detalhes na linha" || escolha == "Mostrar detalhes na linha")
        {
            _mostrarDetalhes = !_mostrarDetalhes;
        }
        else if (escolha == "Limpar filtro e ordem")
        {
            _filtroTexto = string.Empty;
            _ordenarPorValorDesc = false;
            _mostrarDetalhes = false;
        }

        await CarregarListaAsync();
    }

    private async void OnItemLancamentoTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            if (e.Parameter is not ItemVisualLancamento item)
                return;

            if (!EhCusto)
            {
                if (!string.Equals(item.Status, "Recebido", StringComparison.OrdinalIgnoreCase))
                {
                    await DisplayAlertAsync(
                        "Recibo",
                        "Só é possível emitir recibo de um valor que já foi recebido.",
                        "OK");
                    return;
                }

                var modelo = AgendaBoaAPK.Models.DocumentoModel.NovoRecibo(
                    item.NomePrincipal,
                    item.Valor,
                    item.Data,
                    item.MeioPagamento,
                    item.ReferenteA,
                    item.InfoAdicionais,
                    item.Id);

                // esta lista foi aberta como modal: fecha antes de abrir o documento
                if (Navigation.ModalStack.Count > 0)
                    await Navigation.PopModalAsync();

                // garante que a rota existe (se você já registrou no AppShell, o erro é ignorado)
                try { Routing.RegisterRoute("documento", typeof(DocumentoPage)); }
                catch (ArgumentException) { }

                await Shell.Current.GoToAsync("documento", new Dictionary<string, object>
                {
                    ["Documento"] = modelo
                });
            }
            else
            {
                await DisplayAlertAsync(
                    item.NomePrincipal,
                    $"Categoria: {item.Categoria}\nData: {item.Data:dd/MM/yyyy}\nMeio: {item.MeioPagamento}\nValor: {item.ValorFormatado}",
                    "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Erro ao abrir recibo: {ex.Message}");
        }
    }

    private async void OnAcaoPrincipalClicked(object? sender, EventArgs e)
    {
        try
        {
            if (EhCusto)
            {
                var paginaCusto = _service is not null ? new CustoPage(_service) : new CustoPage();
                await Navigation.PushModalAsync(paginaCusto);
                return;
            }

            // abre o formulário "Recebimento" que já existe no DetalhePedidoPage,
            // já com o status da lista em que você está
            var statusForm = _statusChave.Trim().ToLowerInvariant() switch
            {
                "a receber" => "Pendente",
                "receita em atraso" or "em atraso" => "Atrasado",
                _ => "Recebido"
            };

            // esta lista foi aberta como modal: fecha antes de abrir o formulário
            if (Navigation.ModalStack.Count > 0)
                await Navigation.PopModalAsync();

            await Shell.Current.GoToAsync(nameof(DetalhePedidoPage), new Dictionary<string, object>
            {
                ["DataEmissao"] = DateTime.Now.ToString("dd/MM/yyyy", PtBr),
                ["AbrirRecebimento"] = true,
                ["StatusRecebimento"] = statusForm
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Erro na ação principal da lista: {ex.Message}");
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