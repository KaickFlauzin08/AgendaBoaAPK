using AgendaBoaAPK.Models;
using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace AgendaBoaAPK.Services;

// Gera o PDF do documento sem biblioteca nenhuma (só texto, retângulos, linhas e a logo).
// Usa as fontes padrão do PDF (Helvetica), por isso não precisa instalar nada.
public static class DocumentoPdf
{
    private const float LarguraPg = 595f, AlturaPg = 842f, Margem = 48f, TopoPg = 40f;

    // largura de cada caractere (Helvetica), em milésimos do tamanho da letra
    private static readonly int[] LarguraNormal = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278, 556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556, 1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778, 667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556, 333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556, 556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584, 761, 556, 556, 222, 556, 333, 1000, 556, 556, 333, 1000, 667, 333, 1000, 556, 611, 556, 556, 222, 222, 333, 333, 350, 556, 1000, 333, 1000, 500, 333, 944, 556, 500, 667, 278, 333, 556, 556, 556, 556, 260, 556, 333, 737, 370, 556, 584, 333, 737, 333, 400, 584, 333, 333, 333, 556, 537, 278, 333, 333, 365, 556, 834, 834, 834, 611, 667, 667, 667, 667, 667, 667, 1000, 722, 667, 667, 667, 667, 278, 278, 278, 278, 722, 722, 778, 778, 778, 778, 778, 584, 778, 722, 722, 722, 722, 667, 667, 611, 556, 556, 556, 556, 556, 556, 889, 500, 556, 556, 556, 556, 278, 278, 278, 278, 556, 556, 556, 556, 556, 556, 556, 584, 611, 556, 556, 556, 556, 500, 556, 500 };
    private static readonly int[] LarguraNegrito = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 278, 333, 474, 556, 556, 889, 722, 238, 333, 333, 389, 584, 278, 333, 278, 278, 556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 333, 333, 584, 584, 584, 611, 975, 722, 722, 722, 722, 667, 611, 778, 722, 278, 556, 722, 611, 833, 722, 778, 667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 333, 278, 333, 584, 556, 333, 556, 611, 556, 611, 556, 333, 611, 611, 278, 278, 556, 278, 889, 611, 611, 611, 611, 389, 556, 333, 611, 556, 778, 556, 556, 500, 389, 280, 389, 584, 761, 556, 556, 278, 556, 500, 1000, 556, 556, 333, 1000, 667, 333, 1000, 556, 611, 556, 556, 278, 278, 500, 500, 350, 556, 1000, 333, 1000, 556, 333, 944, 556, 500, 667, 278, 333, 556, 556, 556, 556, 280, 556, 333, 737, 370, 556, 584, 333, 737, 333, 400, 584, 333, 333, 333, 611, 556, 278, 333, 333, 365, 556, 834, 834, 834, 611, 722, 722, 722, 722, 722, 722, 1000, 722, 667, 667, 667, 667, 278, 278, 278, 278, 722, 722, 778, 778, 778, 778, 778, 584, 778, 722, 722, 722, 722, 667, 667, 611, 556, 556, 556, 556, 556, 556, 889, 556, 556, 556, 556, 556, 278, 278, 278, 278, 611, 611, 611, 611, 611, 611, 611, 584, 611, 611, 611, 611, 611, 556, 611, 556 };

    private static string Cor(string hex)
    {
        hex = hex.TrimStart('#');
        float Canal(int i) => Convert.ToInt32(hex.Substring(i, 2), 16) / 255f;
        return string.Format(CultureInfo.InvariantCulture, "{0:0.###} {1:0.###} {2:0.###}", Canal(0), Canal(2), Canal(4));
    }

    private static readonly string CPrincipal = Cor(DocTema.Principal);
    private static readonly string CClaro = Cor(DocTema.Claro);
    private static readonly string CZebra = Cor(DocTema.Zebra);
    private static readonly string CLinha = Cor(DocTema.Linha);
    private static readonly string CTexto = Cor(DocTema.Texto);
    private static readonly string CSuave = Cor(DocTema.Suave);
    private static readonly string CBranco = Cor(DocTema.Branco);

    private static float Largura(string texto, float tamanho, bool negrito)
    {
        var tabela = negrito ? LarguraNegrito : LarguraNormal;
        float soma = 0;
        foreach (var ch in texto) soma += tabela[ch < 256 ? ch : '?'];
        return soma * tamanho / 1000f;
    }

    private static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    private static string Escapar(string t)
    {
        var sb = new StringBuilder();
        foreach (var ch in t)
        {
            var c = ch;
            if (c == '\u2013' || c == '\u2014') c = '-';
            else if (c == '\u2022') c = '-';
            else if (c > 255 || c < 32) c = '?';
            if (c == '\\' || c == '(' || c == ')') sb.Append('\\');
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static string Cortar(string t, float max, float tam, bool neg)
    {
        if (Largura(t, tam, neg) <= max) return t;
        while (t.Length > 1 && Largura(t + "...", tam, neg) > max) t = t[..^1];
        return t + "...";
    }

    private static List<string> Quebrar(string texto, float max, float tam, bool neg)
    {
        var linhas = new List<string>();
        var atual = "";
        foreach (var palavra in texto.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var tentativa = atual.Length == 0 ? palavra : atual + " " + palavra;
            if (Largura(tentativa, tam, neg) <= max || atual.Length == 0) atual = tentativa;
            else { linhas.Add(atual); atual = palavra; }
        }
        if (atual.Length > 0) linhas.Add(atual);
        return linhas;
    }

    private static List<string> Limitar(List<string> linhas, int maximo, float max, float tam, bool neg)
    {
        if (linhas.Count <= maximo) return linhas;
        var r = linhas.GetRange(0, maximo);
        r[maximo - 1] = Cortar(r[maximo - 1] + "...", max, tam, neg);
        return r;
    }

    private class ImagemPdf
    {
        public int W, H;
        public byte[] Dados = Array.Empty<byte>();
        public bool Jpeg;
        public bool Cinza;
        public byte[]? Alpha;
    }

    private static byte[]? LerStream(Stream? stream)
    {
        if (stream is null) return null;
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.Length > 0 ? ms.ToArray() : null;
    }

    public static async Task<byte[]?> CarregarLogoAsync()
    {
        string[] nomes =
        [
            "logo_denilson.jpg",
            "logo_denilson.jpeg",
            "logo_denilson.png",
            "logo.jpg",
            "logo.jpeg",
            "logo.png"
        ];

        string[] caminhos =
        [
            ..nomes,
            ..nomes.Select(n => $"Images/{n}"),
            ..nomes.Select(n => $"Resources/Images/{n}"),
            ..nomes.Select(n => $"drawable/{Path.GetFileNameWithoutExtension(n).ToLowerInvariant()}{Path.GetExtension(n).ToLowerInvariant()}")
        ];

        foreach (var caminho in caminhos)
        {
            try
            {
                using var arquivo = await FileSystem.OpenAppPackageFileAsync(caminho);
                var bytes = LerStream(arquivo);
                if (bytes is not null) return bytes;
            }
            catch { }
        }

#if ANDROID
        try
        {
            var ctx = Android.App.Application.Context;
            var assets = ctx.Assets;
            if (assets is not null)
            {
                foreach (var caminho in caminhos)
                {
                    try
                    {
                        using var s = assets.Open(caminho);
                        var bytes = LerStream(s);
                        if (bytes is not null) return bytes;
                    }
                    catch { }
                }
            }

            foreach (var nome in nomes)
            {
                var resName = Path.GetFileNameWithoutExtension(nome).ToLowerInvariant();
                var resId = ctx.Resources?.GetIdentifier(resName, "drawable", ctx.PackageName) ?? 0;
                if (resId != 0)
                {
                    using var s = ctx.Resources?.OpenRawResource(resId);
                    var bytes = LerStream(s);
                    if (bytes is not null) return bytes;
                }
            }
        }
        catch { }
#endif

        foreach (var nome in nomes)
        {
            foreach (var pasta in new[] { AppContext.BaseDirectory, Path.Combine(AppContext.BaseDirectory, "Resources", "Images") })
            {
                try
                {
                    var full = Path.Combine(pasta, nome);
                    if (File.Exists(full))
                    {
                        var bytes = await File.ReadAllBytesAsync(full);
                        if (bytes.Length > 0) return bytes;
                    }
                }
                catch { }
            }
        }

        return null;
    }

    private static byte[]? ResolverLogo(DocumentoModel d)
    {
        if (d.Logo is { Length: > 0 })
            return d.Logo;

        try
        {
            return Task.Run(CarregarLogoAsync).GetAwaiter().GetResult();
        }
        catch
        {
            return null;
        }
    }

    private static ImagemPdf? LerImagem(byte[]? b)
    {
        if (b is null || b.Length < 16) return null;
        try
        {
            if (b[0] == 0xFF && b[1] == 0xD8) return LerJpeg(b);
            if (b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return LerPng(b);
        }
        catch { }
        return null;
    }

    private static ImagemPdf? LerJpeg(byte[] b)
    {
        int i = 2;
        while (i + 9 < b.Length)
        {
            if (b[i] != 0xFF) { i++; continue; }
            int m = b[i + 1];
            if (m == 0xFF) { i++; continue; }
            if (m == 0xD8 || m == 0x01 || (m >= 0xD0 && m <= 0xD7)) { i += 2; continue; }
            int tamanho = (b[i + 2] << 8) | b[i + 3];
            if (m == 0xC0 || m == 0xC1 || m == 0xC2)
            {
                int altura = (b[i + 5] << 8) | b[i + 6];
                int largura = (b[i + 7] << 8) | b[i + 8];
                int componentes = b[i + 9];
                if (largura <= 0 || altura <= 0) return null;
                if (componentes != 1 && componentes != 3) return null;
                return new ImagemPdf { W = largura, H = altura, Dados = b, Jpeg = true, Cinza = componentes == 1 };
            }
            i += 2 + tamanho;
        }
        return null;
    }

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return (pa <= pb && pa <= pc) ? a : (pb <= pc ? b : c);
    }

    private static byte[] Comprimir(byte[] dados)
    {
        using var saida = new MemoryStream();
        using (var z = new ZLibStream(saida, CompressionLevel.Optimal, true))
            z.Write(dados, 0, dados.Length);
        return saida.ToArray();
    }

    private static ImagemPdf? LerPng(byte[] b)
    {
        int pos = 8, w = 0, h = 0, bits = 0, tipo = 0, entrelacado = 0;
        var idat = new MemoryStream();
        byte[] plte = Array.Empty<byte>(), trns = Array.Empty<byte>();

        while (pos + 8 <= b.Length)
        {
            int tam = (b[pos] << 24) | (b[pos + 1] << 16) | (b[pos + 2] << 8) | b[pos + 3];
            string nome = Encoding.ASCII.GetString(b, pos + 4, 4);
            int dados = pos + 8;
            if (tam < 0 || dados + tam > b.Length) break;

            if (nome == "IHDR")
            {
                w = (b[dados] << 24) | (b[dados + 1] << 16) | (b[dados + 2] << 8) | b[dados + 3];
                h = (b[dados + 4] << 24) | (b[dados + 5] << 16) | (b[dados + 6] << 8) | b[dados + 7];
                bits = b[dados + 8];
                tipo = b[dados + 9];
                entrelacado = b[dados + 12];
            }
            else if (nome == "PLTE") plte = b[dados..(dados + tam)];
            else if (nome == "tRNS") trns = b[dados..(dados + tam)];
            else if (nome == "IDAT") idat.Write(b, dados, tam);
            else if (nome == "IEND") break;

            pos = dados + tam + 4;
        }

        if (entrelacado != 0 || (bits != 8 && bits != 16) || w <= 0 || h <= 0) return null;
        if ((long)w * h > 16_000_000) return null;
        int canais = tipo switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, 6 => 4, _ => 0 };
        if (canais == 0 || (tipo == 3 && (bits != 8 || plte.Length < 3))) return null;

        int bpc = bits / 8;
        int bpp = canais * bpc;
        int stride = w * bpp;
        int linhaTotal = stride + 1;
        if ((long)h * linhaTotal > 80_000_000) return null;

        var img = new byte[h * linhaTotal];
        idat.Position = 0;
        using (var z = new ZLibStream(idat, CompressionMode.Decompress))
        {
            int lido = 0;
            while (lido < img.Length)
            {
                int n = z.Read(img, lido, img.Length - lido);
                if (n <= 0) break;
                lido += n;
            }
            if (lido < img.Length) return null;
        }

        for (int y = 0; y < h; y++)
        {
            int filtro = img[y * linhaTotal];
            int lin = y * linhaTotal + 1;
            int ant = (y - 1) * linhaTotal + 1;
            for (int x = 0; x < stride; x++)
            {
                int v = img[lin + x];
                int esq = x >= bpp ? img[lin + x - bpp] : 0;
                int cima = y > 0 ? img[ant + x] : 0;
                int diag = (x >= bpp && y > 0) ? img[ant + x - bpp] : 0;
                switch (filtro)
                {
                    case 1: v += esq; break;
                    case 2: v += cima; break;
                    case 3: v += (esq + cima) / 2; break;
                    case 4: v += Paeth(esq, cima, diag); break;
                }
                img[lin + x] = (byte)(v & 255);
            }
        }

        int f = 1;
        while (Math.Max(w, h) / f > 700) f++;
        int nw = w / f, nh = h / f;
        if (nw < 1 || nh < 1) return null;

        var cores = new byte[nw * nh * 3];
        var alfa = new byte[nw * nh];
        bool temAlfa = false;

        for (int y = 0; y < nh; y++)
        {
            for (int x = 0; x < nw; x++)
            {
                long sr = 0, sg = 0, sb = 0, sa = 0;
                int qtd = 0;
                for (int dy = 0; dy < f; dy++)
                {
                    for (int dx = 0; dx < f; dx++)
                    {
                        int p = (y * f + dy) * linhaTotal + 1 + (x * f + dx) * bpp;
                        int r, g, bl;
                        int al = 255;
                        switch (tipo)
                        {
                            case 6:
                                r = img[p]; g = img[p + bpc]; bl = img[p + 2 * bpc]; al = img[p + 3 * bpc];
                                break;
                            case 2:
                                r = img[p]; g = img[p + bpc]; bl = img[p + 2 * bpc];
                                break;
                            case 0:
                                r = img[p]; g = r; bl = r;
                                break;
                            case 4:
                                r = img[p]; g = r; bl = r; al = img[p + bpc];
                                break;
                            default:
                                {
                                    int idx = img[p];
                                    int i3 = idx * 3;
                                    if (i3 + 2 < plte.Length) { r = plte[i3]; g = plte[i3 + 1]; bl = plte[i3 + 2]; }
                                    else { r = 0; g = 0; bl = 0; }
                                    if (idx < trns.Length) al = trns[idx];
                                    break;
                                }
                        }
                        sr += r * al; sg += g * al; sb += bl * al; sa += al;
                        qtd++;
                    }
                }
                int o = y * nw + x;
                if (sa > 0)
                {
                    cores[o * 3] = (byte)(sr / sa);
                    cores[o * 3 + 1] = (byte)(sg / sa);
                    cores[o * 3 + 2] = (byte)(sb / sa);
                }
                else
                {
                    cores[o * 3] = 255; cores[o * 3 + 1] = 255; cores[o * 3 + 2] = 255;
                }
                alfa[o] = (byte)(sa / qtd);
                if (alfa[o] < 255) temAlfa = true;
            }
        }

        return new ImagemPdf { W = nw, H = nh, Dados = Comprimir(cores), Alpha = temAlfa ? Comprimir(alfa) : null };
    }

    private class Escritor
    {
        public readonly List<StringBuilder> Paginas = new();
        public StringBuilder Atual = new();
        public float Y;

        public Escritor() => Nova();

        public void Nova() { Atual = new StringBuilder(); Paginas.Add(Atual); Y = TopoPg; }

        public bool Garantir(float altura)
        {
            if (Y + altura > AlturaPg - Margem - 24) { Nova(); return true; }
            return false;
        }

        public void Retangulo(float x, float topo, float w, float h, string cor)
            => Atual.Append($"{cor} rg {N(x)} {N(AlturaPg - topo - h)} {N(w)} {N(h)} re f\n");

        public void Arredondado(float x, float topo, float w, float h, float r, string cor)
        {
            float y = AlturaPg - topo - h;
            r = Math.Min(r, Math.Min(w, h) / 2f);
            float kr = 0.5523f * r;
            Atual.Append($"{cor} rg {N(x + r)} {N(y)} m {N(x + w - r)} {N(y)} l " +
                $"{N(x + w - r + kr)} {N(y)} {N(x + w)} {N(y + r - kr)} {N(x + w)} {N(y + r)} c {N(x + w)} {N(y + h - r)} l " +
                $"{N(x + w)} {N(y + h - r + kr)} {N(x + w - r + kr)} {N(y + h)} {N(x + w - r)} {N(y + h)} c {N(x + r)} {N(y + h)} l " +
                $"{N(x + r - kr)} {N(y + h)} {N(x)} {N(y + h - r + kr)} {N(x)} {N(y + h - r)} c {N(x)} {N(y + r)} l " +
                $"{N(x)} {N(y + r - kr)} {N(x + r - kr)} {N(y)} {N(x + r)} {N(y)} c h f\n");
        }

        public void Texto(string t, float x, float baseY, float tam, bool neg, string cor)
            => Atual.Append($"BT /{(neg ? "F2" : "F1")} {N(tam)} Tf {cor} rg {N(x)} {N(AlturaPg - baseY)} Td ({Escapar(t)}) Tj ET\n");

        public void TextoDireita(string t, float xDireita, float baseY, float tam, bool neg, string cor)
            => Texto(t, xDireita - Largura(t, tam, neg), baseY, tam, neg, cor);

        public void TextoCentro(string t, float xCentro, float baseY, float tam, bool neg, string cor)
            => Texto(t, xCentro - Largura(t, tam, neg) / 2f, baseY, tam, neg, cor);

        public void Linha(float x1, float y1, float x2, float y2, float espessura, string cor)
            => Atual.Append($"{cor} RG {N(espessura)} w {N(x1)} {N(AlturaPg - y1)} m {N(x2)} {N(AlturaPg - y2)} l S\n");

        public void Imagem(float x, float topo, float w, float h)
            => Atual.Append($"q {N(w)} 0 0 {N(h)} {N(x)} {N(AlturaPg - topo - h)} cm /Im1 Do Q\n");
    }

    public static byte[] Gerar(DocumentoModel d)
    {
        var e = new Escritor();
        var imagem = LerImagem(ResolverLogo(d));
        float x0 = Margem, x1 = LarguraPg - Margem, larg = x1 - x0;
        float xi = x0 + 10, xd = x1 - 10;

        const float caixaLogo = 46f;
        if (imagem is not null)
        {
            float escala = Math.Min(160f / imagem.W, caixaLogo / imagem.H);
            e.Imagem(x0, e.Y, imagem.W * escala, imagem.H * escala);
        }
        e.TextoDireita("EMISSÃO", x1, e.Y + 12, 6.5f, true, CSuave);
        e.TextoDireita(d.Data, x1, e.Y + 28, 12, true, CTexto);
        e.Y += caixaLogo + 16;

        e.Arredondado(x0, e.Y, larg, 38, 7, CPrincipal);
        e.Texto(Cortar(d.Tipo, 300, 16, true), x0 + 16, e.Y + 24, 16, true, CBranco);
        if (!string.IsNullOrWhiteSpace(d.Codigo))
        {
            var numero = "Nº " + d.Codigo;
            float larguraPilula = Largura(numero, 9.5f, true) + 22;
            e.Arredondado(x1 - 10 - larguraPilula, e.Y + 9, larguraPilula, 20, 10, CBranco);
            e.Texto(numero, x1 - 10 - larguraPilula + 11, e.Y + 22.6f, 9.5f, true, CPrincipal);
        }
        e.Y += 38 + 24;

        void Secao(string titulo)
        {
            e.Garantir(70);
            e.Texto(titulo, x0, e.Y + 11, 11.5f, true, CPrincipal);
            e.Linha(x0, e.Y + 19, x1, e.Y + 19, 0.75f, CLinha);
            e.Retangulo(x0, e.Y + 18.1f, 36, 1.9f, CPrincipal);
            e.Y += 28;
        }

        (string t, float x, bool dir)[] colunasAtuais = Array.Empty<(string, float, bool)>();
        void Cabecalho((string t, float x, bool dir)[] colunas)
        {
            colunasAtuais = colunas;
            e.Retangulo(x0, e.Y, larg, 18, CClaro);
            foreach (var (t, x, dir) in colunas)
            {
                if (dir) e.TextoDireita(t.ToUpperInvariant(), x, e.Y + 12, 6.5f, true, CSuave);
                else e.Texto(t.ToUpperInvariant(), x, e.Y + 12, 6.5f, true, CSuave);
            }
            e.Y += 18;
        }

        if (d.EhRecibo)
        {
            var declLinhas = Limitar(Quebrar(d.Declaracao, larg - 20, 11f, false), 6, larg - 20, 11f, false);
            float alturaDecl = declLinhas.Count * 16;
            e.Garantir(alturaDecl + 80);
            Secao("Declaração");
            for (int k = 0; k < declLinhas.Count; k++)
                e.Texto(declLinhas[k], xi, e.Y + 12 + k * 16, 11f, false, CTexto);
            e.Y += alturaDecl + 16;

            e.Garantir(70);
            const float largValor = 230f;
            float xv = x1 - largValor;
            e.Arredondado(xv, e.Y, largValor, 44, 8, CClaro);
            e.Arredondado(xv + 6, e.Y + 6, largValor - 12, 32, 6, CPrincipal);
            e.Texto("VALOR RECEBIDO", xv + 18, e.Y + 26, 8.5f, true, CBranco);
            e.TextoDireita(DocumentoModel.Moeda(d.Total), x1 - 18, e.Y + 26.5f, 12, true, CBranco);
            e.Y += 44 + 24;

            var meiosRecibo = string.IsNullOrWhiteSpace(d.MeiosPagamento) ? "Dinheiro." : d.MeiosPagamento;
            var blocosRecibo = new List<(string rotulo, List<string> linhas)>
            {
                ("MEIOS DE PAGAMENTO", Limitar(Quebrar(meiosRecibo, larg - 40, 8.5f, false), 4, larg - 40, 8.5f, false))
            };
            if (!string.IsNullOrWhiteSpace(d.ReferenteA))
                blocosRecibo.Add(("REFERENTE A", Limitar(Quebrar(d.ReferenteA, larg - 40, 8.5f, false), 4, larg - 40, 8.5f, false)));
            if (!string.IsNullOrWhiteSpace(d.InfoAdicionais))
                blocosRecibo.Add(("INFORMAÇÕES ADICIONAIS", Limitar(Quebrar(d.InfoAdicionais, larg - 40, 8.5f, false), 6, larg - 40, 8.5f, false)));

            float altCaixa = 16;
            foreach (var bloco in blocosRecibo) altCaixa += 20 + bloco.linhas.Count * 12;

            e.Garantir(altCaixa + 40);
            Secao("Pagamento");
            e.Arredondado(x0, e.Y, larg, altCaixa, 6, CClaro);
            e.Retangulo(x0, e.Y + 8, 3, altCaixa - 16, CPrincipal);
            float yb = e.Y + 8;
            foreach (var bloco in blocosRecibo)
            {
                e.Texto(bloco.rotulo, x0 + 16, yb + 12, 6.5f, true, CSuave);
                for (int k = 0; k < bloco.linhas.Count; k++)
                    e.Texto(bloco.linhas[k], x0 + 16, yb + 28 + k * 12, 8.5f, false, CTexto);
                yb += 20 + bloco.linhas.Count * 12;
            }
            e.Y += altCaixa + 18;
        }
        else
        {
            Secao("Serviços");
            Cabecalho(new[] { ("Descrição", xi, false), ("Preço", xd, true) });
            if (d.Servicos.Count == 0)
            {
                e.Texto("Nenhum serviço adicionado.", xi, e.Y + 17, 8.5f, false, CSuave);
                e.Y += 26;
            }
            for (int i = 0; i < d.Servicos.Count; i++)
            {
                var s = d.Servicos[i];
                const float largDesc = 340f;
                var nomeLinhas = Limitar(Quebrar(s.Descricao, largDesc, 8.5f, true), 2, largDesc, 8.5f, true);
                if (nomeLinhas.Count == 0) nomeLinhas.Add("");
                var detLinhas = s.Detalhe.Length > 0
                    ? Limitar(Quebrar(s.Detalhe, largDesc, 7.5f, false), 3, largDesc, 7.5f, false)
                    : new List<string>();
                float altura = 8 + nomeLinhas.Count * 11 + (detLinhas.Count > 0 ? 2 + detLinhas.Count * 9.5f : 0) + 7;

                if (e.Garantir(altura + 18)) Cabecalho(colunasAtuais);
                if (i % 2 == 1) e.Retangulo(x0, e.Y, larg, altura, CZebra);
                for (int k = 0; k < nomeLinhas.Count; k++) e.Texto(nomeLinhas[k], xi, e.Y + 16 + k * 11, 8.5f, true, CTexto);
                e.TextoDireita(DocumentoModel.Moeda(s.Preco), xd, e.Y + 16, 8.5f, true, CTexto);
                for (int k = 0; k < detLinhas.Count; k++) e.Texto(detLinhas[k], xi, e.Y + 17 + nomeLinhas.Count * 11 + k * 9.5f, 7.5f, false, CSuave);
                e.Y += altura;
            }
            e.Y += 14;

            Secao("Peças");
            float cDesc = xi, cUn = xi + 120, cPrecoUn = xi + 232, cMedida = xi + 332, cQtd = xi + 392;
            Cabecalho(new[]
            {
                ("Descrição", cDesc, false), ("Unidade", cUn, false), ("Preço unitário", cPrecoUn, true),
                ("Medida", cMedida, true), ("Qtd.", cQtd, true), ("Preço", xd, true)
            });
            if (d.Pecas.Count == 0)
            {
                e.Texto("Nenhuma peça adicionada.", xi, e.Y + 17, 8.5f, false, CSuave);
                e.Y += 26;
            }
            for (int i = 0; i < d.Pecas.Count; i++)
            {
                var p = d.Pecas[i];
                const float largDesc = 112f;
                var nomeLinhas = Limitar(Quebrar(p.Descricao, largDesc, 8.5f, true), 2, largDesc, 8.5f, true);
                if (nomeLinhas.Count == 0) nomeLinhas.Add("");
                var detLinhas = p.Detalhe.Length > 0
                    ? Limitar(Quebrar(p.Detalhe, largDesc, 7.5f, false), 3, largDesc, 7.5f, false)
                    : new List<string>();
                float altura = 8 + nomeLinhas.Count * 11 + (detLinhas.Count > 0 ? 2 + detLinhas.Count * 9.5f : 0) + 7;

                if (e.Garantir(altura + 18)) Cabecalho(colunasAtuais);
                if (i % 2 == 1) e.Retangulo(x0, e.Y, larg, altura, CZebra);
                for (int k = 0; k < nomeLinhas.Count; k++) e.Texto(nomeLinhas[k], cDesc, e.Y + 16 + k * 11, 8.5f, true, CTexto);
                e.Texto(Cortar(p.Unidade, 38, 8.5f, false), cUn, e.Y + 16, 8.5f, false, CTexto);
                if (p.PrecoUnitario > 0) e.TextoDireita(DocumentoModel.Moeda(p.PrecoUnitario), cPrecoUn, e.Y + 16, 8.5f, false, CTexto);
                e.TextoDireita(Cortar(p.Medida, 98, 8.5f, false), cMedida, e.Y + 16, 8.5f, false, CTexto);
                e.TextoDireita(Cortar(p.Quantidade, 56, 8.5f, false), cQtd, e.Y + 16, 8.5f, false, CTexto);
                e.TextoDireita(DocumentoModel.Moeda(p.Preco), xd, e.Y + 16, 8.5f, true, CTexto);
                for (int k = 0; k < detLinhas.Count; k++) e.Texto(detLinhas[k], cDesc, e.Y + 17 + nomeLinhas.Count * 11 + k * 9.5f, 7.5f, false, CSuave);
                e.Y += altura;
            }
            e.Y += 16;

            e.Garantir(96);
            const float largCartao = 230f;
            float xt = x1 - largCartao;
            e.Arredondado(xt, e.Y, largCartao, 86, 8, CClaro);
            e.Texto("Serviços", xt + 14, e.Y + 20, 8.5f, false, CSuave);
            e.TextoDireita(DocumentoModel.Moeda(d.TotalServicos), x1 - 14, e.Y + 20, 8.5f, false, CTexto);
            e.Texto("Peças", xt + 14, e.Y + 38, 8.5f, false, CSuave);
            e.TextoDireita(DocumentoModel.Moeda(d.TotalPecas), x1 - 14, e.Y + 38, 8.5f, false, CTexto);
            e.Arredondado(xt + 6, e.Y + 48, largCartao - 12, 32, 6, CPrincipal);
            e.Texto("TOTAL", xt + 18, e.Y + 68, 8.5f, true, CBranco);
            e.TextoDireita(DocumentoModel.Moeda(d.Total), x1 - 18, e.Y + 68.5f, 12, true, CBranco);
            e.Y += 86 + 24;

            Secao("Pagamento");
            if (!string.IsNullOrWhiteSpace(d.MeiosPagamento))
            {
                var meios = Quebrar(d.MeiosPagamento, larg - 40, 8.5f, false);
                float alturaCaixa = 36 + meios.Count * 12;
                e.Garantir(alturaCaixa);
                e.Arredondado(x0, e.Y, larg, alturaCaixa, 6, CClaro);
                e.Retangulo(x0, e.Y + 8, 3, alturaCaixa - 16, CPrincipal);
                e.Texto("MEIOS DE PAGAMENTO", x0 + 16, e.Y + 20, 6.5f, true, CSuave);
                for (int k = 0; k < meios.Count; k++) e.Texto(meios[k], x0 + 16, e.Y + 36 + k * 12, 8.5f, false, CTexto);
                e.Y += alturaCaixa;
            }
            e.Y += 18;
        }

        e.Garantir(80);
        e.TextoCentro(d.Data, LarguraPg / 2f, e.Y + 8, 8.5f, true, CTexto);
        e.Y += 44;
        e.Linha(LarguraPg / 2f - 130, e.Y, LarguraPg / 2f + 130, e.Y, 0.6f, CSuave);
        e.TextoCentro("Assinatura", LarguraPg / 2f, e.Y + 12, 7.5f, false, CSuave);

        for (int i = 0; i < e.Paginas.Count; i++)
        {
            e.Atual = e.Paginas[i];
            e.Linha(x0, AlturaPg - Margem + 2, x1, AlturaPg - Margem + 2, 0.5f, CLinha);
            e.Texto(Cortar(d.Titulo, 300, 7.5f, false), x0, AlturaPg - Margem + 15, 7.5f, false, CSuave);
            e.TextoDireita($"Página {i + 1}/{e.Paginas.Count}", x1, AlturaPg - Margem + 15, 7.5f, false, CSuave);
        }

        return Montar(e.Paginas, imagem);
    }

    private static byte[] Montar(List<StringBuilder> paginas, ImagemPdf? imagem)
    {
        int extra = imagem is null ? 0 : (imagem.Alpha is null ? 1 : 2);
        int total = 4 + extra + paginas.Count * 2;
        var posicoes = new int[total + 1];
        var ms = new MemoryStream();

        void Escrever(string s) { var b = Encoding.Latin1.GetBytes(s); ms.Write(b, 0, b.Length); }
        void Objeto(int n, string corpo)
        {
            posicoes[n] = (int)ms.Position;
            Escrever($"{n} 0 obj\n{corpo}\nendobj\n");
        }
        void ObjetoComDados(int n, string dicionario, byte[] dados)
        {
            posicoes[n] = (int)ms.Position;
            Escrever($"{n} 0 obj\n{dicionario}\nstream\n");
            ms.Write(dados, 0, dados.Length);
            Escrever("\nendstream\nendobj\n");
        }

        Escrever("%PDF-1.4\n");
        int primeiraPagina = 5 + extra;
        var filhos = string.Join(" ", Enumerable.Range(0, paginas.Count).Select(i => $"{primeiraPagina + i * 2} 0 R"));
        Objeto(1, "<< /Type /Catalog /Pages 2 0 R >>");
        Objeto(2, $"<< /Type /Pages /Kids [{filhos}] /Count {paginas.Count} >>");
        Objeto(3, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        Objeto(4, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");

        string recursos = "/Font << /F1 3 0 R /F2 4 0 R >>";
        if (imagem is not null)
        {
            string espaco = imagem.Cinza ? "DeviceGray" : "DeviceRGB";
            string filtro = imagem.Jpeg ? "DCTDecode" : "FlateDecode";
            string mascara = imagem.Alpha is null ? "" : " /SMask 6 0 R";
            ObjetoComDados(5,
                $"<< /Type /XObject /Subtype /Image /Width {imagem.W} /Height {imagem.H} /ColorSpace /{espaco} " +
                $"/BitsPerComponent 8 /Filter /{filtro} /Length {imagem.Dados.Length}{mascara} >>",
                imagem.Dados);
            if (imagem.Alpha is not null)
            {
                ObjetoComDados(6,
                    $"<< /Type /XObject /Subtype /Image /Width {imagem.W} /Height {imagem.H} /ColorSpace /DeviceGray " +
                    $"/BitsPerComponent 8 /Filter /FlateDecode /Length {imagem.Alpha.Length} >>",
                    imagem.Alpha);
            }
            recursos += " /XObject << /Im1 5 0 R >>";
        }

        for (int i = 0; i < paginas.Count; i++)
        {
            int pag = primeiraPagina + i * 2, cont = pag + 1;
            var conteudo = paginas[i].ToString();
            Objeto(pag, $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {N(LarguraPg)} {N(AlturaPg)}] " +
                        $"/Resources << {recursos} >> /Contents {cont} 0 R >>");
            Objeto(cont, $"<< /Length {Encoding.Latin1.GetByteCount(conteudo)} >>\nstream\n{conteudo}endstream");
        }

        int xref = (int)ms.Position;
        var sb = new StringBuilder();
        sb.Append($"xref\n0 {total + 1}\n0000000000 65535 f \n");
        for (int n = 1; n <= total; n++) sb.Append($"{posicoes[n]:D10} 00000 n \n");
        sb.Append($"trailer\n<< /Size {total + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF");
        Escrever(sb.ToString());

        return ms.ToArray();
    }
}