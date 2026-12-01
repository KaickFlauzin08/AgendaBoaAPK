using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using AgendaBoaAPK.Models;

namespace AgendaBoaAPK.Views;

public partial class PecasPedidoPage : ContentPage, IQueryAttributable
{
    private static readonly CultureInfo CulturaPtBr = new("pt-BR");

    public sealed class PecaDoPedidoItem : INotifyPropertyChanged
    {
        private decimal _quantidade = 1m;
        private decimal _altura = 1m;
        private decimal _largura = 1m;
        private string _alturaTexto = "1,00";
        private string _larguraTexto = "1,00";

        public PecaDoPedidoItem(string nome, string unidade, decimal precoUnitario, decimal quantidade = 1m)
        {
            Nome = nome;
            Unidade = string.IsNullOrWhiteSpace(unidade) ? "un." : unidade;
            PrecoUnitario = precoUnitario;
            _quantidade = quantidade > 0 ? quantidade : 1m;
            _alturaTexto = _altura.ToString("N2", CulturaPtBr);
            _larguraTexto = _largura.ToString("N2", CulturaPtBr);
        }

        public string Nome { get; }
        public string Unidade { get; }
        public string Descricao => $"Unidade: {Unidade}";
        public decimal PrecoUnitario { get; }
        public string UnidadeTexto => $"por {Unidade}";

        public string PrecoFormatado => $"R$ {PrecoUnitario.ToString("N2", CulturaPtBr)}";

        public string AlturaTexto
        {
            get => _alturaTexto;
            set
            {
                if (_alturaTexto == value) return;
                _alturaTexto = value;
                if (TryParseDecimalPt(value, out var parsed) && parsed > 0)
                    _altura = parsed;
                else if (string.IsNullOrWhiteSpace(value))
                    _altura = 1m;

                OnPropertyChanged();
                OnPropertyChanged(nameof(ValorTotal));
                OnPropertyChanged(nameof(ValorTotalFormatado));
            }
        }

        public string LarguraTexto
        {
            get => _larguraTexto;
            set
            {
                if (_larguraTexto == value) return;
                _larguraTexto = value;
                if (TryParseDecimalPt(value, out var parsed) && parsed > 0)
                    _largura = parsed;
                else if (string.IsNullOrWhiteSpace(value))
                    _largura = 1m;

                OnPropertyChanged();
                OnPropertyChanged(nameof(ValorTotal));
                OnPropertyChanged(nameof(ValorTotalFormatado));
            }
        }

        public void LimparAltura()
        {
            _altura = 1m;
            _alturaTexto = "1,00";
            OnPropertyChanged(nameof(AlturaTexto));
            OnPropertyChanged(nameof(ValorTotal));
            OnPropertyChanged(nameof(ValorTotalFormatado));
        }

        public void LimparLargura()
        {
            _largura = 1m;
            _larguraTexto = "1,00";
            OnPropertyChanged(nameof(LarguraTexto));
            OnPropertyChanged(nameof(ValorTotal));
            OnPropertyChanged(nameof(ValorTotalFormatado));
        }

        public decimal Quantidade
        {
            get => _quantidade;
            set
            {
                var ajustada = value > 1m ? value : 1m;
                if (_quantidade == ajustada) return;
                _quantidade = ajustada;
                OnPropertyChanged();
                OnPropertyChanged(nameof(QuantidadeTexto));
                OnPropertyChanged(nameof(ValorTotal));
                OnPropertyChanged(nameof(ValorTotalFormatado));
            }
        }

        public string QuantidadeTexto => _quantidade.ToString("N2", CulturaPtBr);

        public decimal ValorTotal => PrecoUnitario * _quantidade * _altura * _largura;

        public string ValorTotalFormatado => $"R$ {ValorTotal.ToString("N2", CulturaPtBr)}";

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));

        private static bool TryParseDecimalPt(string? texto, out decimal valor)
        {
            valor = 0;
            if (string.IsNullOrWhiteSpace(texto)) return false;
            var limpo = texto.Trim().Replace("R$", "").Trim().Replace(".", "").Replace(",", ".");
            return decimal.TryParse(limpo, NumberStyles.Any, CultureInfo.InvariantCulture, out valor);
        }
    }

    private readonly ObservableCollection<PecaDoPedidoItem> _itens = new();

    public PecasPedidoPage()
    {
        InitializeComponent();
        if (this.FindByName("listaItensPedido") is CollectionView lista)
            lista.ItemsSource = _itens;

        AtualizarSubtotal();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("PecasSelecionadasCatalogo", out var listaObj) && listaObj is IEnumerable<PecaItem> selecionadas)
        {
            foreach (var peca in selecionadas)
                AdicionarPecaAoPedido(peca);

            query.Remove("PecasSelecionadasCatalogo");
        }

        if (query.TryGetValue("PecaSelecionada", out var obj) && obj is PecaItem pecaUnica)
        {
            AdicionarPecaAoPedido(pecaUnica);
            query.Remove("PecaSelecionada");
        }
    }

    private void AdicionarPecaAoPedido(PecaItem peca)
    {
        _itens.Add(new PecaDoPedidoItem(
            nome: peca.Nome,
            unidade: peca.Unidade,
            precoUnitario: peca.Valor,
            quantidade: 1m));

        AtualizarSubtotal();
    }

    private void OnLimparAltura(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is PecaDoPedidoItem item)
        {
            item.LimparAltura();
            AtualizarSubtotal();
        }
    }

    private void OnLimparLargura(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is PecaDoPedidoItem item)
        {
            item.LimparLargura();
            AtualizarSubtotal();
        }
    }

    private void OnDimensaoAlterada(object? sender, EventArgs e) => AtualizarSubtotal();

    private void OnDiminuirQtd(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is PecaDoPedidoItem item)
        {
            item.Quantidade -= 1m;
            AtualizarSubtotal();
        }
    }

    private void OnAumentarQtd(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is PecaDoPedidoItem item)
        {
            item.Quantidade += 1m;
            AtualizarSubtotal();
        }
    }

    private void OnRemoverItem(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is PecaDoPedidoItem item)
        {
            _itens.Remove(item);
            AtualizarSubtotal();
        }
    }

    private void AtualizarSubtotal()
    {
        var subtotal = _itens.Sum(i => i.ValorTotal);
        if (this.FindByName("lblSubtotal") is Label lblSub)
            lblSub.Text = $"Subtotal: R$ {subtotal.ToString("N2", CulturaPtBr)}";

        if (this.FindByName("lblVazio") is View vazio)
            vazio.IsVisible = _itens.Count == 0;

        if (this.FindByName("listaItensPedido") is CollectionView lista)
            lista.IsVisible = _itens.Count > 0;
    }

    private async void OnVoltar(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");

    private async void OnAdicionarPecas(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(PecasPage));

    private async void OnSalvar(object? sender, EventArgs e)
    {
        if (_itens.Count == 0)
        {
            await Shell.Current.GoToAsync("..");
            return;
        }

        var pecasFinais = _itens.Select(i => new PecaItem
        {
            Nome = i.Quantidade > 1m ? $"{i.Nome} ({i.Quantidade.ToString("0.##", CulturaPtBr)} {i.Unidade})" : i.Nome,
            Unidade = i.Unidade,
            Valor = i.ValorTotal,
            Estoque = i.Quantidade
        }).ToList();

        await Shell.Current.GoToAsync("..", new Dictionary<string, object>
        {
            ["PecasPedidoConfirmadas"] = pecasFinais
        });
    }
}