using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using AgendaBoaAPK.Models;
using AgendaBoaAPK.Services;

namespace AgendaBoaAPK.Views;

public partial class PecasPage : ContentPage
{
    private static readonly CultureInfo CulturaPtBr = new("pt-BR");

    public sealed class ItemCatalogoSelecao : INotifyPropertyChanged
    {
        private bool _selecionado;

        public ItemCatalogoSelecao(PecaItem item)
        {
            Item = item;
        }

        public PecaItem Item { get; }
        public int Id => Item.Id;
        public string Nome => Item.Nome;
        public string Unidade => string.IsNullOrWhiteSpace(Item.Unidade) ? "unidade" : Item.Unidade;
        public decimal Estoque => Item.Estoque;
        public string Descricao => $"Estoque: {Estoque.ToString("N2", CulturaPtBr)} ({Unidade})";
        public decimal Valor => Item.Valor;
        public string PrecoFormatado => Item.ValorTexto;

        public bool Selecionado
        {
            get => _selecionado;
            set
            {
                if (_selecionado == value) return;
                _selecionado = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(BordaCor));
                OnPropertyChanged(nameof(BordaEspessura));
                OnPropertyChanged(nameof(CheckboxFundo));
                OnPropertyChanged(nameof(CheckboxBorda));
            }
        }

        public Color BordaCor => _selecionado
            ? ((Color?)Application.Current?.Resources["CorPrimaria"] ?? Colors.MediumPurple)
            : ((Color?)Application.Current?.Resources["CorDivisor"] ?? Colors.LightGray);

        public double BordaEspessura => _selecionado ? 1.5 : 1.0;

        public Color CheckboxFundo => _selecionado
            ? ((Color?)Application.Current?.Resources["CorPrimaria"] ?? Colors.MediumPurple)
            : Colors.Transparent;

        public Color CheckboxBorda => _selecionado
            ? ((Color?)Application.Current?.Resources["CorPrimaria"] ?? Colors.MediumPurple)
            : ((Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray);

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }

    private readonly record struct UnidadeOpcao(string Sigla, string Nome);

    private static readonly UnidadeOpcao[] Unidades =
    [
        new("unidade", "unidades"),
        new("un.", "unidades"),
        new("cent", "centenas"),
        new("mil", "milhares"),
        new("dz", "dúzias"),
        new("m²", "metros quadrados"),
        new("km²", "quilômetros quadrados"),
        new("ha", "hectares"),
        new("mm", "milímetros"),
        new("cm", "centímetros"),
        new("m", "metros (linear)"),
        new("km", "quilômetros (linear)")
    ];

    private readonly List<ItemCatalogoSelecao> _todosItens = new();
    private readonly ObservableCollection<ItemCatalogoSelecao> _itensFiltrados = new();
    private LocalDataService? _service;
    private int _quantidade = 1;
    private bool _quantidadeTocada;
    private bool _salvarNoCatalogo;
    private bool _filtroPopAtivo;
    private bool _atualizandoCustoLucro;
    private string? _unidadeSelecionada;
    private string? _unidadeRascunho;
    private PecaItem? _pecaEmEdicao;
    private readonly Dictionary<string, (Border Circulo, Label Titulo)> _controlesUnidade = new();

    public PecasPage()
    {
        InitializeComponent();
        if (this.FindByName("listaCatalogo") is CollectionView lista)
            lista.ItemsSource = _itensFiltrados;

        MontarListaUnidades();
        RecalcularValor();
        AtualizarEstadoBotaoCadastro();
        AtualizarBotaoCatalogo();
    }

    public PecasPage(LocalDataService service) : this()
    {
        _service = service;
    }

    private LocalDataService? ObterServico() =>
        _service ??= Handler?.MauiContext?.Services.GetService<LocalDataService>()
            ?? Application.Current?.Handler?.MauiContext?.Services.GetService<LocalDataService>();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CarregarCatalogoAsync();
    }

    private void MontarListaUnidades()
    {
        if (this.FindByName("listaUnidades") is not VerticalStackLayout container) return;

        container.Children.Clear();
        _controlesUnidade.Clear();

        foreach (var u in Unidades)
        {
            var circulo = new Border
            {
                WidthRequest = 24,
                HeightRequest = 24,
                Stroke = (Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray,
                StrokeThickness = 1.5,
                BackgroundColor = Colors.Transparent,
                VerticalOptions = LayoutOptions.Center,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 }
            };

            var lblSigla = new Label
            {
                Text = u.Sigla,
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                TextColor = (Color?)Application.Current?.Resources["CorTexto"] ?? Colors.White
            };

            var lblNome = new Label
            {
                Text = u.Nome,
                FontSize = 14,
                TextColor = (Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray
            };

            var textoStack = new VerticalStackLayout
            {
                Spacing = 1,
                Children = { lblSigla, lblNome }
            };

            var linha = new Grid
            {
                ColumnDefinitions = [new ColumnDefinition(36), new ColumnDefinition(GridLength.Star)],
                ColumnSpacing = 12
            };
            linha.Add(circulo, 0, 0);
            linha.Add(textoStack, 1, 0);

            var tap = new TapGestureRecognizer();
            var siglaAtual = u.Sigla;
            tap.Tapped += (_, _) =>
            {
                _unidadeRascunho = siglaAtual;
                AtualizarVisualUnidades();
            };
            linha.GestureRecognizers.Add(tap);

            _controlesUnidade[u.Sigla] = (circulo, lblSigla);
            container.Children.Add(linha);
        }
    }

    private void AtualizarVisualUnidades()
    {
        var primaria = (Color?)Application.Current?.Resources["CorPrimaria"] ?? Colors.MediumPurple;
        var cinza = (Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray;

        foreach (var par in _controlesUnidade)
        {
            var selecionada = string.Equals(par.Key, _unidadeRascunho, StringComparison.Ordinal);
            par.Value.Circulo.BackgroundColor = selecionada ? primaria : Colors.Transparent;
            par.Value.Circulo.Stroke = selecionada ? primaria : cinza;
            par.Value.Titulo.TextColor = selecionada ? primaria : ((Color?)Application.Current?.Resources["CorTexto"] ?? Colors.White);
        }
    }

    private async void OnVoltar(object? sender, TappedEventArgs e)
    {
        if (_pecaEmEdicao is not null)
        {
            SairModoEdicao();
            DefinirAba(catalogo: true);
            return;
        }

        await Shell.Current.GoToAsync("..");
    }

    private async void OnAbaCatalogo(object? sender, TappedEventArgs e)
    {
        SairModoEdicao();
        DefinirAba(catalogo: true);
        await CarregarCatalogoAsync();
    }

    private void OnAbaCadastrar(object? sender, TappedEventArgs e)
    {
        if (_pecaEmEdicao is not null)
            SairModoEdicao();

        DefinirAba(catalogo: false);
    }

    private void DefinirAba(bool catalogo)
    {
        var primaria = (Color?)Application.Current?.Resources["CorPrimaria"] ?? Colors.MediumPurple;
        var texto = (Color?)Application.Current?.Resources["CorTexto"] ?? Colors.White;

        if (this.FindByName("painelCatalogo") is View pCat) pCat.IsVisible = catalogo;
        if (this.FindByName("painelCadastrar") is View pCad) pCad.IsVisible = !catalogo;
        if (this.FindByName("rodapeCadastrar") is View rodape) rodape.IsVisible = !catalogo;
        if (this.FindByName("btnCatalogoConfirmar") is View btnCat) btnCat.IsVisible = catalogo;

        if (this.FindByName("lblAbaCatalogo") is Label lCat) lCat.TextColor = catalogo ? primaria : texto;
        if (this.FindByName("iconeAbaCatalogo") is Label iCat) iCat.TextColor = catalogo ? primaria : texto;
        if (this.FindByName("linhaAbaCatalogo") is BoxView bCat) bCat.Color = catalogo ? primaria : Colors.Transparent;

        if (this.FindByName("lblAbaCadastrar") is Label lCad)
        {
            lCad.Text = _pecaEmEdicao is not null ? "Editar peça" : "Cadastrar peça";
            lCad.TextColor = !catalogo ? primaria : texto;
        }
        if (this.FindByName("linhaAbaCadastrar") is BoxView bCad) bCad.Color = !catalogo ? primaria : Colors.Transparent;

        if (this.FindByName("lblTituloTopo") is Label topo)
            topo.Text = (!catalogo && _pecaEmEdicao is not null) ? "Editar peça" : "Adicionar peça ao pedido";
    }

    private void EntrarModoEdicao(PecaItem peca)
    {
        _pecaEmEdicao = peca;

        if (this.FindByName("txtNomePeca") is Entry txtNome)
            txtNome.Text = peca.Nome;

        if (this.FindByName("txtDetalhes") is Editor txtDet)
            txtDet.Text = string.Empty;

        _unidadeSelecionada = string.IsNullOrWhiteSpace(peca.Unidade) ? "unidade" : peca.Unidade;
        if (this.FindByName("lblUnidadeMedida") is Label lblUn)
        {
            lblUn.Text = _unidadeSelecionada;
            lblUn.TextColor = (Color?)Application.Current?.Resources["CorTexto"] ?? Colors.White;
        }

        if (this.FindByName("lblPorUnidade") is Label lblPor)
            lblPor.Text = $"por {_unidadeSelecionada}";

        if (this.FindByName("txtPrecoUnitario") is Entry txtPreco)
            txtPreco.Text = peca.Valor > 0 ? peca.Valor.ToString("0.##", CulturaPtBr) : string.Empty;

        LimparCamposCustoLucro();

        _quantidade = peca.Estoque >= 1 ? (int)Math.Round(peca.Estoque) : 1;
        _quantidadeTocada = true;
        AtualizarQuantidadeLabel();

        if (this.FindByName("boxSalvarCatalogo") is View boxCat && boxCat.Parent is View linhaCheck)
            linhaCheck.IsVisible = false;

        if (this.FindByName("btnAdicionarPeca") is Button btn)
            btn.Text = "salvar alterações";

        RecalcularValor();
        AtualizarEstadoBotaoCadastro();
        DefinirAba(catalogo: false);
    }

    private void SairModoEdicao()
    {
        if (_pecaEmEdicao is null) return;
        _pecaEmEdicao = null;

        if (this.FindByName("txtNomePeca") is Entry txtNome)
            txtNome.Text = string.Empty;

        if (this.FindByName("txtDetalhes") is Editor txtDet)
            txtDet.Text = string.Empty;

        if (this.FindByName("txtPrecoUnitario") is Entry txtPreco)
            txtPreco.Text = string.Empty;

        LimparCamposCustoLucro();

        _unidadeSelecionada = null;
        if (this.FindByName("lblUnidadeMedida") is Label lblUn)
        {
            lblUn.Text = "Unidade de medida";
            lblUn.TextColor = (Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray;
        }

        if (this.FindByName("lblPorUnidade") is Label lblPor)
            lblPor.Text = string.Empty;

        _quantidade = 1;
        _quantidadeTocada = false;
        if (this.FindByName("lblQuantidade") is Label lblQtd)
        {
            lblQtd.Text = "Quantidade";
            lblQtd.FontAttributes = FontAttributes.None;
            lblQtd.TextColor = (Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray;
        }

        if (this.FindByName("boxSalvarCatalogo") is View boxCat && boxCat.Parent is View linhaCheck)
            linhaCheck.IsVisible = true;

        if (this.FindByName("btnAdicionarPeca") is Button btn)
            btn.Text = "adicionar essa peça";

        if (this.FindByName("lblAbaCadastrar") is Label lCad)
            lCad.Text = "Cadastrar peça";

        if (this.FindByName("lblTituloTopo") is Label topo)
            topo.Text = "Adicionar peça ao pedido";

        RecalcularValor();
        AtualizarEstadoBotaoCadastro();
    }

    private void LimparCamposCustoLucro()
    {
        _atualizandoCustoLucro = true;
        try
        {
            if (this.FindByName("txtCustoUnitario") is Entry c) c.Text = string.Empty;
            if (this.FindByName("txtMargemLucro") is Entry mg) mg.Text = string.Empty;
            if (this.FindByName("txtMarkup") is Entry mk) mk.Text = string.Empty;
        }
        finally
        {
            _atualizandoCustoLucro = false;
        }
    }

    private void OnToggleCustoLucro(object? sender, TappedEventArgs e)
    {
        if (this.FindByName("painelCustoLucro") is not View painel) return;
        painel.IsVisible = !painel.IsVisible;
        if (this.FindByName("setaCustoLucro") is Label seta)
            seta.Text = painel.IsVisible ? "˄" : "˅";
    }

    private void OnCustoOuLucroAlterado(object? sender, TextChangedEventArgs e)
    {
        if (_atualizandoCustoLucro) return;
        TryParseDecimalPt((this.FindByName("txtCustoUnitario") as Entry)?.Text, out var custo);
        TryParseDecimalPt((this.FindByName("txtMargemLucro") as Entry)?.Text, out var margem);
        TryParseDecimalPt((this.FindByName("txtMarkup") as Entry)?.Text, out var markup);

        if (custo > 0 && margem > 0 && margem < 100)
        {
            var preco = custo / (1m - (margem / 100m));
            DefinirPrecoUnitarioSemLoop(preco);
        }
        else if (custo > 0 && markup > 0)
        {
            var preco = custo * (1m + (markup / 100m));
            DefinirPrecoUnitarioSemLoop(preco);
        }

        RecalcularValor();
        AtualizarEstadoBotaoCadastro();
    }

    private void OnMargemAlterada(object? sender, TextChangedEventArgs e)
    {
        if (_atualizandoCustoLucro) return;
        TryParseDecimalPt((this.FindByName("txtCustoUnitario") as Entry)?.Text, out var custo);
        TryParseDecimalPt((this.FindByName("txtMargemLucro") as Entry)?.Text, out var margem);

        if (custo > 0 && margem > 0 && margem < 100)
        {
            var preco = custo / (1m - (margem / 100m));
            var markupCalc = ((preco - custo) / custo) * 100m;
            _atualizandoCustoLucro = true;
            try
            {
                if (this.FindByName("txtMarkup") is Entry mk)
                    mk.Text = markupCalc.ToString("0.##", CulturaPtBr);
            }
            finally
            {
                _atualizandoCustoLucro = false;
            }
            DefinirPrecoUnitarioSemLoop(preco);
        }

        RecalcularValor();
        AtualizarEstadoBotaoCadastro();
    }

    private void OnMarkupAlterado(object? sender, TextChangedEventArgs e)
    {
        if (_atualizandoCustoLucro) return;
        TryParseDecimalPt((this.FindByName("txtCustoUnitario") as Entry)?.Text, out var custo);
        TryParseDecimalPt((this.FindByName("txtMarkup") as Entry)?.Text, out var markup);

        if (custo > 0 && markup > 0)
        {
            var preco = custo * (1m + (markup / 100m));
            var margemCalc = preco > 0 ? ((preco - custo) / preco) * 100m : 0m;
            _atualizandoCustoLucro = true;
            try
            {
                if (this.FindByName("txtMargemLucro") is Entry mg)
                    mg.Text = margemCalc.ToString("0.##", CulturaPtBr);
            }
            finally
            {
                _atualizandoCustoLucro = false;
            }
            DefinirPrecoUnitarioSemLoop(preco);
        }

        RecalcularValor();
        AtualizarEstadoBotaoCadastro();
    }

    private void DefinirPrecoUnitarioSemLoop(decimal preco)
    {
        if (this.FindByName("txtPrecoUnitario") is not Entry txtPreco) return;
        _atualizandoCustoLucro = true;
        try
        {
            txtPreco.Text = preco.ToString("0.##", CulturaPtBr);
        }
        finally
        {
            _atualizandoCustoLucro = false;
        }
    }

    private async void OnInfoMargem(object? sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Margem de lucro (%)", "Percentual do preço de venda que sobra como lucro após descontar o custo.", "OK");
    }

    private async void OnInfoMarkup(object? sender, TappedEventArgs e)
    {
        await DisplayAlertAsync("Markup (%)", "Percentual aplicado sobre o custo da peça para formar o preço de venda.", "OK");
    }

    private async Task CarregarCatalogoAsync()
    {
        var idsSelecionados = _todosItens.Where(i => i.Selecionado).Select(i => i.Id).ToHashSet();
        _todosItens.Clear();

        var servico = ObterServico();
        if (servico is not null)
        {
            try
            {
                var itens = await servico.GetPecasAsync();
                foreach (var item in itens)
                {
                    var wrapper = new ItemCatalogoSelecao(item)
                    {
                        Selecionado = idsSelecionados.Contains(item.Id)
                    };
                    _todosItens.Add(wrapper);
                }
            }
            catch
            {
                // Mantém lista vazia caso o método ainda não exista
            }
        }

        AplicarFiltroCatalogo();
    }

    private void OnBuscarAlterado(object? sender, TextChangedEventArgs e) => AplicarFiltroCatalogo();

    private void OnToggleFiltroPop(object? sender, TappedEventArgs e)
    {
        _filtroPopAtivo = !_filtroPopAtivo;
        if (this.FindByName("lblFiltroPop") is Label lbl)
            lbl.Text = _filtroPopAtivo ? "Pop ✓" : "Pop";

        AplicarFiltroCatalogo();
    }

    private void AplicarFiltroCatalogo()
    {
        var busca = (this.FindByName("txtBuscar") as Entry)?.Text?.Trim() ?? string.Empty;

        var filtrados = _todosItens.Where(i =>
        {
            var bateBusca = string.IsNullOrWhiteSpace(busca)
                || i.Nome.Contains(busca, StringComparison.OrdinalIgnoreCase)
                || i.Unidade.Contains(busca, StringComparison.OrdinalIgnoreCase);

            var batePop = !_filtroPopAtivo || i.Selecionado || i.Estoque > 0;
            return bateBusca && batePop;
        }).ToList();

        _itensFiltrados.Clear();
        foreach (var item in filtrados)
            _itensFiltrados.Add(item);

        if (this.FindByName("listaCatalogo") is CollectionView lista)
            lista.IsVisible = _itensFiltrados.Count > 0;

        if (this.FindByName("lblCatalogoVazio") is View vazio)
            vazio.IsVisible = _itensFiltrados.Count == 0;

        AtualizarBotaoCatalogo();
    }

    private void OnAlternarSelecaoCatalogo(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is ItemCatalogoSelecao item)
        {
            item.Selecionado = !item.Selecionado;
            AtualizarBotaoCatalogo();
        }
    }

    private void OnEditarCatalogo(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is ItemCatalogoSelecao item)
            EntrarModoEdicao(item.Item);
    }

    private async void OnExcluirCatalogo(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ItemCatalogoSelecao item) return;

        var confirmar = await DisplayAlertAsync("Excluir peça", $"Deseja excluir '{item.Nome}' do catálogo?", "Excluir", "Cancelar");
        if (!confirmar) return;

        var servico = ObterServico();
        if (servico is not null)
        {
            try
            {
                await servico.ExcluirPecaAsync(item.Id);
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Excluir peça", $"Não foi possível excluir: {ex.Message}", "OK");
                return;
            }
        }

        _todosItens.Remove(item);
        AplicarFiltroCatalogo();
    }

    private void AtualizarBotaoCatalogo()
    {
        var totalSelecionados = _todosItens.Count(i => i.Selecionado);
        if (this.FindByName("btnCatalogoConfirmar") is Button btn)
        {
            btn.Text = totalSelecionados == 1
                ? "adicionar 1 peça"
                : $"adicionar {totalSelecionados} peças";

            btn.BackgroundColor = totalSelecionados > 0
                ? ((Color?)Application.Current?.Resources["CorBotaoPrincipal"] ?? Colors.MediumPurple)
                : ((Color?)Application.Current?.Resources["CorBadgeFundo"] ?? Colors.DarkSlateGray);

            btn.TextColor = totalSelecionados > 0
                ? Colors.White
                : ((Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray);
        }
    }

    private async void OnConfirmarCatalogo(object? sender, EventArgs e)
    {
        var escolhidos = _todosItens.Where(i => i.Selecionado).Select(i => i.Item).ToList();
        if (escolhidos.Count == 0) return;

        await Shell.Current.GoToAsync("..", new Dictionary<string, object>
        {
            ["PecasSelecionadasCatalogo"] = escolhidos
        });
    }

    private void OnAbrirUnidades(object? sender, TappedEventArgs e)
    {
        _unidadeRascunho = _unidadeSelecionada;
        AtualizarVisualUnidades();
        if (this.FindByName("painelUnidades") is View painel) painel.IsVisible = true;
    }

    private void OnFecharUnidades(object? sender, TappedEventArgs e)
    {
        if (this.FindByName("painelUnidades") is View painel) painel.IsVisible = false;
    }

    private void OnLimparUnidade(object? sender, EventArgs e)
    {
        _unidadeRascunho = null;
        AtualizarVisualUnidades();
    }

    private void OnConfirmarUnidade(object? sender, EventArgs e)
    {
        _unidadeSelecionada = _unidadeRascunho;
        if (this.FindByName("lblUnidadeMedida") is Label lblUn)
        {
            lblUn.Text = string.IsNullOrWhiteSpace(_unidadeSelecionada) ? "Unidade de medida" : _unidadeSelecionada;
            lblUn.TextColor = string.IsNullOrWhiteSpace(_unidadeSelecionada)
                ? ((Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray)
                : ((Color?)Application.Current?.Resources["CorTexto"] ?? Colors.White);
        }

        if (this.FindByName("lblPorUnidade") is Label lblPor)
            lblPor.Text = string.IsNullOrWhiteSpace(_unidadeSelecionada) ? string.Empty : $"por {_unidadeSelecionada}";

        if (this.FindByName("painelUnidades") is View painel) painel.IsVisible = false;
    }

    private void OnDiminuirQtd(object? sender, TappedEventArgs e)
    {
        _quantidadeTocada = true;
        _quantidade = Math.Max(1, _quantidade - 1);
        AtualizarQuantidadeLabel();
        RecalcularValor();
    }

    private void OnAumentarQtd(object? sender, TappedEventArgs e)
    {
        _quantidadeTocada = true;
        _quantidade += 1;
        AtualizarQuantidadeLabel();
        RecalcularValor();
    }

    private void AtualizarQuantidadeLabel()
    {
        if (this.FindByName("lblQuantidade") is Label lblQtd)
        {
            lblQtd.Text = _quantidade.ToString();
            lblQtd.FontAttributes = FontAttributes.Bold;
            lblQtd.TextColor = (Color?)Application.Current?.Resources["CorTexto"] ?? Colors.White;
        }
    }

    private void OnCampoAlterado(object? sender, TextChangedEventArgs e) => AtualizarEstadoBotaoCadastro();

    private void OnCalcularValor(object? sender, TextChangedEventArgs e)
    {
        RecalcularValor();
        AtualizarEstadoBotaoCadastro();
    }

    private void RecalcularValor()
    {
        var precoTexto = (this.FindByName("txtPrecoUnitario") as Entry)?.Text;
        TryParseDecimalPt(precoTexto, out var precoUnit);
        var qtdEfetiva = _quantidadeTocada ? _quantidade : (precoUnit > 0 ? 1 : 0);
        var total = precoUnit * qtdEfetiva;

        if (this.FindByName("lblValorCalculado") is Label lblVal)
            lblVal.Text = $"R$ {total:F2}";
    }

    private void AtualizarEstadoBotaoCadastro()
    {
        var nomeTexto = (this.FindByName("txtNomePeca") as Entry)?.Text;
        var temNome = !string.IsNullOrWhiteSpace(nomeTexto);

        if (this.FindByName("btnAdicionarPeca") is Button btn)
        {
            btn.BackgroundColor = temNome
                ? ((Color?)Application.Current?.Resources["CorBotaoPrincipal"] ?? Colors.MediumPurple)
                : ((Color?)Application.Current?.Resources["CorBadgeFundo"] ?? Colors.DarkSlateGray);
            btn.TextColor = temNome
                ? Colors.White
                : ((Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray);
        }
    }

    private void OnToggleCatalogo(object? sender, TappedEventArgs e)
    {
        _salvarNoCatalogo = !_salvarNoCatalogo;
        var primaria = (Color?)Application.Current?.Resources["CorPrimaria"] ?? Colors.MediumPurple;
        var cinza = (Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray;

        if (this.FindByName("boxSalvarCatalogo") is Border box)
        {
            box.BackgroundColor = _salvarNoCatalogo ? primaria : Colors.Transparent;
            box.Stroke = _salvarNoCatalogo ? primaria : cinza;
        }

        if (this.FindByName("lblCheckCatalogo") is Label check)
            check.IsVisible = _salvarNoCatalogo;
    }

    private async void OnAdicionarEssaPeca(object? sender, EventArgs e)
    {
        var nome = (this.FindByName("txtNomePeca") as Entry)?.Text?.Trim();
        if (string.IsNullOrWhiteSpace(nome))
        {
            await DisplayAlertAsync("Peça", "Informe o nome da peça.", "OK");
            return;
        }

        var precoTexto = (this.FindByName("txtPrecoUnitario") as Entry)?.Text;
        TryParseDecimalPt(precoTexto, out var precoUnit);
        var qtdEfetiva = _quantidadeTocada ? _quantidade : 1;
        var total = precoUnit * qtdEfetiva;
        var detalhes = (this.FindByName("txtDetalhes") as Editor)?.Text?.Trim();
        var unidadeFinal = string.IsNullOrWhiteSpace(_unidadeSelecionada) ? "unidade" : _unidadeSelecionada;
        var servico = ObterServico();

        if (_pecaEmEdicao is not null)
        {
            var idEditar = _pecaEmEdicao.Id;
            if (servico is not null)
            {
                var (ok, erro) = await servico.AtualizarPecaAsync(idEditar, nome, unidadeFinal, precoUnit, (decimal)qtdEfetiva);
                if (!ok && !string.IsNullOrWhiteSpace(erro))
                {
                    await DisplayAlertAsync("Editar peça", erro, "OK");
                    return;
                }
            }

            SairModoEdicao();
            DefinirAba(catalogo: true);
            await CarregarCatalogoAsync();
            return;
        }

        var sufixoQtd = _quantidadeTocada || !string.IsNullOrWhiteSpace(_unidadeSelecionada)
            ? $" ({qtdEfetiva} {unidadeFinal})"
            : string.Empty;

        var descricaoCompleta = string.IsNullOrWhiteSpace(detalhes)
            ? $"{nome}{sufixoQtd}"
            : $"{nome} — {detalhes}{sufixoQtd}";

        if (_salvarNoCatalogo && servico is not null)
        {
            try
            {
                await servico.CadastrarPecaAsync(nome, unidadeFinal, precoUnit > 0 ? precoUnit : total, (decimal)qtdEfetiva);
            }
            catch
            {
                // Mantém o fluxo caso o método tenha outra assinatura
            }
        }

        var itemPedido = new PecaItem
        {
            Nome = descricaoCompleta,
            Unidade = unidadeFinal,
            Valor = total,
            Estoque = qtdEfetiva
        };

        await Shell.Current.GoToAsync("..", new Dictionary<string, object>
        {
            ["PecaSelecionada"] = itemPedido
        });
    }

    private static bool TryParseDecimalPt(string? texto, out decimal valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto)) return false;
        var limpo = texto.Trim().Replace("R$", "").Trim().Replace(".", "").Replace(",", ".");
        return decimal.TryParse(limpo, NumberStyles.Any, CultureInfo.InvariantCulture, out valor);
    }
}