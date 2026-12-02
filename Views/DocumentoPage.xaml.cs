using AgendaBoaAPK.Models;
using AgendaBoaAPK.Services;
using System.Globalization;
using RoundRectangle = Microsoft.Maui.Controls.Shapes.RoundRectangle;

namespace AgendaBoaAPK.Views;

public partial class DocumentoPage : ContentPage, IQueryAttributable
{
    private DocumentoModel? _modelo;
    private double _zoom = 1;
    private double _larguraBase = 360;

    public DocumentoPage()
    {
        InitializeComponent();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("Documento", out var obj) && obj is DocumentoModel m)
        {
            _modelo = m;
            Title = m.EhRecibo ? "Recibo" : "Documento";
            MontarSeguro();
            _ = CarregarLogoAsync();   // a logo entra na folha assim que for lida
        }
    }

    // Lê a logo de Resources/Raw (logo.png ou logo.jpg) e redesenha a folha
    private async Task CarregarLogoAsync()
    {
        try
        {
            if (_modelo is null || _modelo.Logo is not null) return;
            var bytes = await DocumentoPdf.CarregarLogoAsync();
            if (bytes is null || _modelo is null) return;
            _modelo.Logo = bytes;
            MontarSeguro();
        }
        catch
        {
            // sem logo, a folha continua funcionando normalmente
        }
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width > 0 && Math.Abs(_larguraBase - (width - 32)) > 1)
        {
            _larguraBase = width - 32;
            MontarSeguro();
        }
    }

    // Toque duplo: alterna entre folha inteira e folha ampliada
    private void OnZoom(object? sender, TappedEventArgs e)
    {
        _zoom = _zoom > 1 ? 1 : 2.2;
        MontarSeguro();
    }

    private async void OnCompartilhar(object? sender, TappedEventArgs e)
    {
        if (_modelo is null) return;
        try
        {
            _modelo.Logo ??= await DocumentoPdf.CarregarLogoAsync();

            var bytes = DocumentoPdf.Gerar(_modelo);
            var caminho = Path.Combine(FileSystem.CacheDirectory, _modelo.NomeArquivo);
            await File.WriteAllBytesAsync(caminho, bytes);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = _modelo.Titulo,
                File = new ShareFile(caminho, "application/pdf")
            });
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Documento", "Não foi possível gerar o PDF: " + ex.Message, "OK");
        }
    }

    // ------------------------------------------------------------------
    // Desenha a folha na tela (mesmo desenho do PDF, só que em Labels)
    // ------------------------------------------------------------------
    private static Color Cor(string hex) => Color.FromArgb(hex);

    private Label Txt(string texto, double pt, double k, bool negrito = false, string cor = DocTema.Texto,
        TextAlignment alinhamento = TextAlignment.Start) => new()
    {
        Text = texto,
        FontSize = Math.Max(3, pt * k),
        FontAttributes = negrito ? FontAttributes.Bold : FontAttributes.None,
        TextColor = Cor(cor),
        HorizontalTextAlignment = alinhamento,
        LineBreakMode = LineBreakMode.TailTruncation
    };

    private static View Espaco(double altura) => new BoxView { HeightRequest = altura, Color = Colors.Transparent };

    private static RoundRectangle Cantos(double raio) => new() { CornerRadius = new CornerRadius(raio) };

    // Título de seção: texto colorido + filete fino com um pedaço mais grosso no começo
    private View Secao(string titulo, double k)
    {
        var v = new VerticalStackLayout { Spacing = 0 };
        v.Add(Txt(titulo, 11.5, k, true, DocTema.Principal));

        var filete = new Grid { HeightRequest = 2 * k, Margin = new Thickness(0, 6 * k, 0, 10 * k) };
        filete.Add(new BoxView
        {
            Color = Cor(DocTema.Linha),
            HeightRequest = Math.Max(1, 0.75 * k),
            VerticalOptions = LayoutOptions.End
        }, 0, 0);
        filete.Add(new BoxView
        {
            Color = Cor(DocTema.Principal),
            WidthRequest = 36 * k,
            HeightRequest = 2 * k,
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.End
        }, 0, 0);
        v.Add(filete);
        return v;
    }

    // Se der algum erro ao desenhar a folha, mostra a mensagem em vez de fechar o app
    private void MontarSeguro()
    {
        try { Montar(); }
        catch (Exception ex)
        {
            Dispatcher.Dispatch(async () =>
                await DisplayAlertAsync("Documento", "Erro ao desenhar a folha:\n" + ex.GetType().Name + ": " + ex.Message, "OK"));
        }
    }

    private void Montar()
    {
        if (_modelo is null) return;

        var d = _modelo;
        double largura = _larguraBase * _zoom;
        double k = largura / 595.0;                 // a folha A4 tem 595 pontos de largura
        double margem = 48 * k;

        folha.WidthRequest = largura;
        folha.MinimumHeightRequest = largura * 842.0 / 595.0;

        var coluna = new VerticalStackLayout { Spacing = 0 };

        // topo: logo à esquerda, data de emissão à direita
        var topo = new Grid
        {
            HeightRequest = 46 * k,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        var bytesLogo = d.Logo;
        if (bytesLogo is not null)
        {
            topo.Add(new Image
            {
                Source = ImageSource.FromStream(() => new MemoryStream(bytesLogo)),
                Aspect = Aspect.AspectFit,
                HeightRequest = 46 * k,
                MaximumWidthRequest = 160 * k,
                HorizontalOptions = LayoutOptions.Start,
                VerticalOptions = LayoutOptions.Start
            }, 0, 0);
        }
        var emissao = new VerticalStackLayout { Spacing = 0, HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start };
        emissao.Add(Txt("EMISSÃO", 6.5, k, true, DocTema.Suave, TextAlignment.End));
        emissao.Add(Txt(d.Data, 12, k, true, DocTema.Texto, TextAlignment.End));
        topo.Add(emissao, 1, 0);
        coluna.Add(topo);
        coluna.Add(Espaco(16 * k));

        // faixa do título: tipo do documento + número em uma "pílula" branca
        var faixa = new Border
        {
            BackgroundColor = Cor(DocTema.Principal),
            StrokeThickness = 0,
            StrokeShape = Cantos(7 * k),
            HeightRequest = 38 * k,
            Padding = new Thickness(16 * k, 0, 10 * k, 0)
        };
        var gridFaixa = new Grid
        {
            VerticalOptions = LayoutOptions.Center,
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        var tituloFaixa = Txt(d.Tipo, 16, k, true, DocTema.Branco);
        tituloFaixa.VerticalOptions = LayoutOptions.Center;
        gridFaixa.Add(tituloFaixa, 0, 0);
        if (!string.IsNullOrWhiteSpace(d.Codigo))
        {
            var numero = Txt("Nº " + d.Codigo, 9.5, k, true, DocTema.Principal);
            numero.VerticalOptions = LayoutOptions.Center;
            var pilulaNumero = new Border
            {
                BackgroundColor = Cor(DocTema.Branco),
                StrokeThickness = 0,
                StrokeShape = Cantos(10 * k),
                HeightRequest = 20 * k,
                Padding = new Thickness(11 * k, 0),
                VerticalOptions = LayoutOptions.Center,
                Content = numero
            };
            gridFaixa.Add(pilulaNumero, 1, 0);
        }
        faixa.Content = gridFaixa;
        coluna.Add(faixa);
        coluna.Add(Espaco(24 * k));

        if (d.EhRecibo)
        {
            MontarCorpoRecibo(coluna, d, k);
        }
        else
        {
            // serviços
            coluna.Add(Secao("Serviços", k));
            var colsServicos = new[] { "*", "A" };
            coluna.Add(Linha(k, new[] { ("Descrição", 0, false, false), ("Preço", 1, true, false) }, colsServicos, cabecalho: true));
            if (d.Servicos.Count == 0) coluna.Add(Vazio("Nenhum serviço adicionado.", k));
            for (int i = 0; i < d.Servicos.Count; i++)
            {
                var s = d.Servicos[i];
                coluna.Add(Item(k, i % 2 == 1, s.Detalhe, Linha(k, new[]
                {
                    (s.Descricao, 0, false, true), (DocumentoModel.Moeda(s.Preco), 1, true, true)
                }, colsServicos)));
            }
            coluna.Add(Espaco(14 * k));

            // peças (as colunas têm as mesmas larguras, em pontos, do PDF)
            coluna.Add(Secao("Peças", k));
            var colsPecas = new[] { "120", "40", "72", "100", "60", "*" };
            coluna.Add(Linha(k, new[]
            {
                ("Descrição", 0, false, false), ("Unidade", 1, false, false), ("Preço unitário", 2, true, false),
                ("Medida", 3, true, false), ("Qtd.", 4, true, false), ("Preço", 5, true, false)
            }, colsPecas, cabecalho: true));
            if (d.Pecas.Count == 0) coluna.Add(Vazio("Nenhuma peça adicionada.", k));
            for (int i = 0; i < d.Pecas.Count; i++)
            {
                var p = d.Pecas[i];
                coluna.Add(Item(k, i % 2 == 1, p.Detalhe, Linha(k, new[]
                {
                    (p.Descricao, 0, false, true), (p.Unidade, 1, false, false),
                    (p.PrecoUnitario > 0 ? DocumentoModel.Moeda(p.PrecoUnitario) : "", 2, true, false),
                    (p.Medida, 3, true, false), (p.Quantidade, 4, true, false), (DocumentoModel.Moeda(p.Preco), 5, true, true)
                }, colsPecas)));
            }
            coluna.Add(Espaco(16 * k));

            // quadro de totais
            var cartao = new Border
            {
                BackgroundColor = Cor(DocTema.Claro),
                StrokeThickness = 0,
                StrokeShape = Cantos(8 * k),
                WidthRequest = 230 * k,
                HorizontalOptions = LayoutOptions.End,
                Padding = new Thickness(6 * k)
            };
            var interno = new VerticalStackLayout { Spacing = 0 };
            interno.Add(LinhaTotal(k, "Serviços", DocumentoModel.Moeda(d.TotalServicos)));
            interno.Add(LinhaTotal(k, "Peças", DocumentoModel.Moeda(d.TotalPecas)));
            var gridTotal = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
            };
            var rotuloTotal = Txt("TOTAL", 8.5, k, true, DocTema.Branco);
            rotuloTotal.VerticalOptions = LayoutOptions.Center;
            var valorTotal = Txt(DocumentoModel.Moeda(d.Total), 12, k, true, DocTema.Branco, TextAlignment.End);
            valorTotal.VerticalOptions = LayoutOptions.Center;
            gridTotal.Add(rotuloTotal, 0, 0);
            gridTotal.Add(valorTotal, 1, 0);
            interno.Add(new Border
            {
                BackgroundColor = Cor(DocTema.Principal),
                StrokeThickness = 0,
                StrokeShape = Cantos(6 * k),
                Padding = new Thickness(12 * k, 9 * k),
                Margin = new Thickness(0, 4 * k, 0, 0),
                Content = gridTotal
            });
            cartao.Content = interno;
            coluna.Add(cartao);
            coluna.Add(Espaco(24 * k));

            // pagamento
            coluna.Add(Secao("Pagamento", k));
            if (!string.IsNullOrWhiteSpace(d.MeiosPagamento))
            {
                var textoPg = new VerticalStackLayout { Spacing = 4 * k, Padding = new Thickness(13 * k, 9 * k, 12 * k, 9 * k) };
                textoPg.Add(Txt("MEIOS DE PAGAMENTO", 6.5, k, true, DocTema.Suave));
                var meios = Txt(d.MeiosPagamento, 8.5, k);
                meios.LineBreakMode = LineBreakMode.WordWrap;
                textoPg.Add(meios);

                var gridPg = new Grid
                {
                    ColumnSpacing = 0,
                    ColumnDefinitions = { new ColumnDefinition(new GridLength(3 * k)), new ColumnDefinition(GridLength.Star) }
                };
                gridPg.Add(new BoxView { Color = Cor(DocTema.Principal), Margin = new Thickness(0, 8 * k) }, 0, 0);
                gridPg.Add(textoPg, 1, 0);

                coluna.Add(new Border
                {
                    BackgroundColor = Cor(DocTema.Claro),
                    StrokeThickness = 0,
                    StrokeShape = Cantos(6 * k),
                    Content = gridPg
                });
            }
        }

        // data, linha de assinatura e o rótulo "Assinatura"
        coluna.Add(Espaco(18 * k));
        var dataCentro = Txt(d.Data, 8.5, k, true, DocTema.Texto, TextAlignment.Center);
        dataCentro.HorizontalOptions = LayoutOptions.Center;
        coluna.Add(dataCentro);
        coluna.Add(Espaco(36 * k));
        coluna.Add(new BoxView
        {
            HeightRequest = Math.Max(1, 0.6 * k),
            WidthRequest = 260 * k,
            Color = Cor(DocTema.Suave),
            HorizontalOptions = LayoutOptions.Center
        });
        var assinatura = Txt("Assinatura", 7.5, k, false, DocTema.Suave, TextAlignment.Center);
        assinatura.HorizontalOptions = LayoutOptions.Center;
        assinatura.Margin = new Thickness(0, 4 * k, 0, 0);
        coluna.Add(assinatura);

        // rodapé: filete, nome do documento e página
        var rodape = new VerticalStackLayout { Spacing = 0 };
        rodape.Add(new BoxView { HeightRequest = Math.Max(1, 0.5 * k), Color = Cor(DocTema.Linha) });
        var linhaRodape = new Grid
        {
            Margin = new Thickness(0, 5 * k, 0, 0),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        linhaRodape.Add(Txt(d.Titulo, 7.5, k, false, DocTema.Suave), 0, 0);
        linhaRodape.Add(Txt("Página 1/1", 7.5, k, false, DocTema.Suave, TextAlignment.End), 1, 0);
        rodape.Add(linhaRodape);

        var raiz = new Grid
        {
            Padding = new Thickness(margem, 40 * k, margem, 34 * k),
            RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) }
        };
        raiz.Add(coluna, 0, 0);
        raiz.Add(rodape, 0, 1);

        folha.Content = raiz;
    }

    // Corpo do recibo: declaração, valor recebido e pagamento.
    // A folha, a faixa do título, a assinatura e o rodapé são os mesmos do documento.
    private void MontarCorpoRecibo(VerticalStackLayout coluna, DocumentoModel d, double k)
    {
        // declaração
        coluna.Add(Secao("Declaração", k));
        var declaracao = Txt(d.Declaracao, 11, k);
        declaracao.LineBreakMode = LineBreakMode.WordWrap;
        declaracao.MaxLines = 6;
        declaracao.Margin = new Thickness(10 * k, 0);
        coluna.Add(declaracao);
        coluna.Add(Espaco(16 * k));

        // quadro do valor recebido (mesmo estilo do quadro de totais)
        var gridValor = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        var rotuloValor = Txt("VALOR RECEBIDO", 8.5, k, true, DocTema.Branco);
        rotuloValor.VerticalOptions = LayoutOptions.Center;
        var valorRecebido = Txt(DocumentoModel.Moeda(d.Total), 12, k, true, DocTema.Branco, TextAlignment.End);
        valorRecebido.VerticalOptions = LayoutOptions.Center;
        gridValor.Add(rotuloValor, 0, 0);
        gridValor.Add(valorRecebido, 1, 0);

        coluna.Add(new Border
        {
            BackgroundColor = Cor(DocTema.Claro),
            StrokeThickness = 0,
            StrokeShape = Cantos(8 * k),
            WidthRequest = 230 * k,
            HorizontalOptions = LayoutOptions.End,
            Padding = new Thickness(6 * k),
            Content = new Border
            {
                BackgroundColor = Cor(DocTema.Principal),
                StrokeThickness = 0,
                StrokeShape = Cantos(6 * k),
                Padding = new Thickness(12 * k, 9 * k),
                Content = gridValor
            }
        });
        coluna.Add(Espaco(24 * k));

        // pagamento
        coluna.Add(Secao("Pagamento", k));
        var textoPg = new VerticalStackLayout { Spacing = 8 * k, Padding = new Thickness(13 * k, 9 * k, 12 * k, 9 * k) };

        void Bloco(string rotulo, string texto, int maxLinhas)
        {
            var v = new VerticalStackLayout { Spacing = 4 * k };
            v.Add(Txt(rotulo, 6.5, k, true, DocTema.Suave));
            var t = Txt(texto, 8.5, k);
            t.LineBreakMode = LineBreakMode.WordWrap;
            t.MaxLines = maxLinhas;
            v.Add(t);
            textoPg.Add(v);
        }

        Bloco("MEIOS DE PAGAMENTO", string.IsNullOrWhiteSpace(d.MeiosPagamento) ? "Dinheiro." : d.MeiosPagamento, 4);
        if (!string.IsNullOrWhiteSpace(d.ReferenteA)) Bloco("REFERENTE A", d.ReferenteA, 4);
        if (!string.IsNullOrWhiteSpace(d.InfoAdicionais)) Bloco("INFORMAÇÕES ADICIONAIS", d.InfoAdicionais, 6);

        var gridPg = new Grid
        {
            ColumnSpacing = 0,
            ColumnDefinitions = { new ColumnDefinition(new GridLength(3 * k)), new ColumnDefinition(GridLength.Star) }
        };
        gridPg.Add(new BoxView { Color = Cor(DocTema.Principal), Margin = new Thickness(0, 8 * k) }, 0, 0);
        gridPg.Add(textoPg, 1, 0);

        coluna.Add(new Border
        {
            BackgroundColor = Cor(DocTema.Claro),
            StrokeThickness = 0,
            StrokeShape = Cantos(6 * k),
            Content = gridPg
        });
    }

    private View Vazio(string texto, double k)
    {
        var l = Txt(texto, 8.5, k, false, DocTema.Suave);
        l.Margin = new Thickness(10 * k, 6 * k, 0, 6 * k);
        return l;
    }

    // Uma linha de item: a linha de colunas + o detalhe pequeno embaixo; as linhas pares/ímpares alternam de cor
    private View Item(double k, bool zebra, string detalhe, View linha)
    {
        var caixa = new VerticalStackLayout
        {
            Spacing = 0,
            Padding = new Thickness(0, 5 * k),
            BackgroundColor = zebra ? Cor(DocTema.Zebra) : Colors.Transparent
        };
        caixa.Add(linha);
        if (!string.IsNullOrEmpty(detalhe))
        {
            var det = Txt(detalhe, 7.5, k, false, DocTema.Suave);
            det.LineBreakMode = LineBreakMode.WordWrap;
            det.MaxLines = 3;
            det.Margin = new Thickness(10 * k, 2 * k, 10 * k, 0);
            caixa.Add(det);
        }
        return caixa;
    }

    // Uma linha de tabela: cada célula = (texto, número da coluna, alinhada à direita?, negrito?)
    // Colunas: "*" = ocupa o resto, "A" = só o necessário, número = largura em pontos do PDF
    private View Linha(double k, (string texto, int coluna, bool direita, bool negrito)[] celulas, string[] colunas,
        bool cabecalho = false)
    {
        var g = new Grid { Padding = new Thickness(10 * k, 0), ColumnSpacing = 0 };
        if (cabecalho)
        {
            g.BackgroundColor = Cor(DocTema.Claro);
            g.HeightRequest = 18 * k;
        }
        foreach (var c in colunas)
            g.ColumnDefinitions.Add(new ColumnDefinition(c == "*" ? GridLength.Star
                : c == "A" ? GridLength.Auto : new GridLength(double.Parse(c, CultureInfo.InvariantCulture) * k)));

        foreach (var (texto, coluna, direita, negrito) in celulas)
        {
            var alinhamento = direita ? TextAlignment.End : TextAlignment.Start;
            Label l;
            if (cabecalho)
            {
                l = Txt(texto.ToUpperInvariant(), 6.5, k, true, DocTema.Suave, alinhamento);
                l.VerticalOptions = LayoutOptions.Center;
            }
            else
            {
                l = Txt(texto, 8.5, k, negrito, DocTema.Texto, alinhamento);
                if (coluna == 0)
                {
                    // a descrição pode ocupar até 2 linhas, como no PDF
                    l.LineBreakMode = LineBreakMode.WordWrap;
                    l.MaxLines = 2;
                }
            }
            g.Add(l, coluna, 0);
        }
        return g;
    }

    private View LinhaTotal(double k, string rotulo, string valor)
    {
        var g = new Grid
        {
            Padding = new Thickness(8 * k, 5 * k),
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }
        };
        g.Add(Txt(rotulo, 8.5, k, false, DocTema.Suave), 0, 0);
        g.Add(Txt(valor, 8.5, k, false, DocTema.Texto, TextAlignment.End), 1, 0);
        return g;
    }
}
