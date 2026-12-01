using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using AgendaBoaAPK.Models;

namespace AgendaBoaAPK.Views;

public partial class ServicosPedidoPage : ContentPage, IQueryAttributable
{
    public sealed class ServicoDoPedidoItem : INotifyPropertyChanged
    {
        private int _quantidade = 1;

        public ServicoDoPedidoItem(string nome, string descricao, decimal precoUnitario, int quantidade = 1, string unidadeTexto = "por un.")
        {
            Nome = nome;
            Descricao = string.IsNullOrWhiteSpace(descricao) ? "Sem detalhes" : descricao;
            PrecoUnitario = precoUnitario;
            _quantidade = Math.Max(1, quantidade);
            UnidadeTexto = unidadeTexto;
        }

        public string Nome { get; }
        public string Descricao { get; }
        public decimal PrecoUnitario { get; }
        public string UnidadeTexto { get; }

        public string PrecoFormatado => $"R$ {PrecoUnitario.ToString("F2", new CultureInfo("pt-BR"))}";

        public int Quantidade
        {
            get => _quantidade;
            set
            {
                var ajustada = Math.Max(1, value);
                if (_quantidade == ajustada) return;
                _quantidade = ajustada;
                OnPropertyChanged();
                OnPropertyChanged(nameof(QuantidadeTexto));
                OnPropertyChanged(nameof(ValorTotalFormatado));
            }
        }

        public string QuantidadeTexto => _quantidade.ToString("F2", new CultureInfo("pt-BR"));

        public decimal ValorTotal => PrecoUnitario * _quantidade;

        public string ValorTotalFormatado => $"R$ {ValorTotal.ToString("F2", new CultureInfo("pt-BR"))}";

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }

    private readonly ObservableCollection<ServicoDoPedidoItem> _itens = new();

    public ServicosPedidoPage()
    {
        InitializeComponent();
        if (this.FindByName("listaItensPedido") is CollectionView lista)
            lista.ItemsSource = _itens;

        AtualizarSubtotal();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("ServicosSelecionadosCatalogo", out var listaObj) && listaObj is IEnumerable<ServicoItem> selecionados)
        {
            foreach (var servico in selecionados)
                AdicionarServicoAoPedido(servico);

            query.Remove("ServicosSelecionadosCatalogo");
        }

        if (query.TryGetValue("ServicoSelecionado", out var obj) && obj is ServicoItem servicoUnico)
        {
            AdicionarServicoAoPedido(servicoUnico);
            query.Remove("ServicoSelecionado");
        }
    }

    private void AdicionarServicoAoPedido(ServicoItem servico)
    {
        _itens.Add(new ServicoDoPedidoItem(
            nome: servico.Nome,
            descricao: servico.Descricao,
            precoUnitario: servico.Valor,
            quantidade: 1));

        AtualizarSubtotal();
    }

    private void OnDiminuirQtd(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is ServicoDoPedidoItem item)
        {
            item.Quantidade--;
            AtualizarSubtotal();
        }
    }

    private void OnAumentarQtd(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is ServicoDoPedidoItem item)
        {
            item.Quantidade++;
            AtualizarSubtotal();
        }
    }

    private void OnRemoverItem(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is ServicoDoPedidoItem item)
        {
            _itens.Remove(item);
            AtualizarSubtotal();
        }
    }

    private void AtualizarSubtotal()
    {
        var subtotal = _itens.Sum(i => i.ValorTotal);
        if (this.FindByName("lblSubtotal") is Label lblSub)
            lblSub.Text = $"Subtotal: R$ {subtotal.ToString("F2", new CultureInfo("pt-BR"))}";

        if (this.FindByName("lblVazio") is View vazio)
            vazio.IsVisible = _itens.Count == 0;

        if (this.FindByName("listaItensPedido") is CollectionView lista)
            lista.IsVisible = _itens.Count > 0;

        if (this.FindByName("btnSalvar") is Button btn)
        {
            var temItens = _itens.Count > 0;
            btn.BackgroundColor = temItens
                ? ((Color?)Application.Current?.Resources["CorBotaoPrincipal"] ?? Colors.MediumPurple)
                : ((Color?)Application.Current?.Resources["CorBadgeFundo"] ?? Colors.DarkSlateGray);
            btn.TextColor = temItens
                ? Colors.White
                : ((Color?)Application.Current?.Resources["CorCinza"] ?? Colors.Gray);
        }
    }

    private async void OnVoltar(object? sender, TappedEventArgs e) => await Shell.Current.GoToAsync("..");

    private async void OnAdicionarServicos(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(ServicosPage));

    private async void OnSalvar(object? sender, EventArgs e)
    {
        if (_itens.Count == 0)
        {
            await Shell.Current.GoToAsync("..");
            return;
        }

        var servicosFinais = _itens.Select(i => new ServicoItem
        {
            Nome = i.Quantidade > 1 ? $"{i.Nome} ({i.Quantidade} un.)" : i.Nome,
            Valor = i.ValorTotal,
            Descricao = i.Descricao
        }).ToList();

        await Shell.Current.GoToAsync("..", new Dictionary<string, object>
        {
            ["ServicosPedidoConfirmados"] = servicosFinais
        });
    }
}