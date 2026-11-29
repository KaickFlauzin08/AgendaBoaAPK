using AgendaBoaAPK.Models;
using AgendaBoaAPK.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Globalization;
using System.Text.Json;

namespace AgendaBoaAPK.ViewModels;

public partial class NovoClienteViewModel : ObservableObject, IQueryAttributable
{
    private readonly LocalDataService _service;
    private int _id;   // 0 = cliente novo

    [ObservableProperty] private string _titulo = "Cliente";

    // ---- campos do formulário ----
    [ObservableProperty] private string _nome = "";
    [ObservableProperty] private string? _origem;
    [ObservableProperty] private string _documento = "";
    [ObservableProperty] private string _telefone = "";
    [ObservableProperty] private string _email = "";
    [ObservableProperty] private string _cep = "";
    [ObservableProperty] private string _logradouro = "";
    [ObservableProperty] private string _numero = "";
    [ObservableProperty] private string _complemento = "";
    [ObservableProperty] private string _bairro = "";
    [ObservableProperty] private string _cidade = "";
    [ObservableProperty] private string _estado = "";
    [ObservableProperty] private string _anotacoes = "";

    // ---- Aniversário (escolhido no calendário) ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoAniversario))]
    private DateTime _aniversarioData = new(1990, 1, 1);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoAniversario))]
    private bool _temAniversario;

    public DateTime HojeMaximo => DateTime.Today;

    public string TextoAniversario =>
        TemAniversario ? AniversarioData.ToString("dd/MM/yyyy") : "Aniversário";

    // Quando a pessoa escolhe uma data no calendário, marca que tem aniversário
    partial void OnAniversarioDataChanged(DateTime value) => TemAniversario = true;

    // ---- Busca de CEP (ViaCEP) ----
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(8) };
    private string _ultimoCepBuscado = "";

    [ObservableProperty] private bool _buscandoCep;
    [ObservableProperty] private string _avisoCep = "";

    partial void OnCepChanged(string value)
    {
        var digitos = new string((value ?? "").Where(char.IsDigit).ToArray());
        AvisoCep = "";
        if (digitos.Length == 8 && digitos != _ultimoCepBuscado)
        {
            _ultimoCepBuscado = digitos;
            _ = BuscarCepAsync(digitos);
        }
        else if (digitos.Length < 8)
        {
            _ultimoCepBuscado = "";
        }
    }

    private async Task BuscarCepAsync(string cep)
    {
        try
        {
            BuscandoCep = true;
            var json = await _http.GetStringAsync($"https://viacep.com.br/ws/{cep}/json/");
            using var doc = JsonDocument.Parse(json);
            var raiz = doc.RootElement;

            if (raiz.TryGetProperty("erro", out _))
            {
                AvisoCep = "CEP não encontrado. Preencha o endereço manualmente.";
                return;
            }

            string Ler(string nome) =>
                raiz.TryGetProperty(nome, out var v) ? (v.GetString() ?? "") : "";

            Logradouro = Ler("logradouro");
            Bairro = Ler("bairro");
            Cidade = Ler("localidade");
            Estado = Ler("uf");
            var comp = Ler("complemento");
            if (comp.Length > 0 && Complemento.Length == 0) Complemento = comp;
        }
        catch
        {
            AvisoCep = "Sem internet ou CEP indisponível. Preencha o endereço manualmente.";
        }
        finally
        {
            BuscandoCep = false;
        }
    }

    [RelayCommand]
    private void LimparAniversario() => TemAniversario = false;

    // ---- Pessoa física / jurídica ----
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PessoaJuridica), nameof(TextoDocumento))]
    private bool _pessoaFisica = true;

    public bool PessoaJuridica
    {
        get => !PessoaFisica;
        set => PessoaFisica = !value;
    }

    public string TextoDocumento => PessoaFisica ? "CPF" : "CNPJ";

    // ---- seções que abrem e fecham ----
    [ObservableProperty] private bool _tipoAberto = true;
    [ObservableProperty] private bool _contatoAberto = true;
    [ObservableProperty] private bool _enderecoAberto;
    [ObservableProperty] private bool _detalhesAberto;

    public string[] Origens { get; } =
    {
        "Indicação", "Instagram", "Facebook", "Google", "WhatsApp",
        "Já era cliente", "Passou na porta", "Outro"
    };

    public NovoClienteViewModel(LocalDataService service) => _service = service;

    // Chamado pelo Shell quando a tela abre pelo botão de lápis
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("Cliente", out var obj) && obj is ClienteItem c)
        {
            _id = c.Id;
            Nome = c.Nome;
            Origem = c.Origem;
            PessoaFisica = !c.PessoaJuridica;
            Documento = c.Documento ?? "";
            Telefone = c.Telefone ?? "";
            Email = c.Email ?? "";
            // evita buscar o CEP de novo (e apagar o que o usuário editou) ao abrir para editar
            _ultimoCepBuscado = new string((c.Cep ?? "").Where(char.IsDigit).ToArray());
            Cep = c.Cep ?? "";
            Logradouro = c.Logradouro ?? "";
            Numero = c.Numero ?? "";
            Complemento = c.Complemento ?? "";
            Bairro = c.Bairro ?? "";
            Cidade = c.Cidade ?? "";
            Estado = c.Estado ?? "";
            if (DateTime.TryParseExact(c.Aniversario, "dd/MM/yyyy", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var data))
            {
                AniversarioData = data;
                TemAniversario = true;
            }
            Anotacoes = c.Anotacoes ?? "";

            // abre as seções que já têm algo preenchido
            EnderecoAberto = Logradouro.Length > 0 || Cidade.Length > 0 || Cep.Length > 0;
            DetalhesAberto = TemAniversario || Anotacoes.Length > 0;
        }
    }

    [RelayCommand]
    private void Alternar(string? secao)
    {
        switch (secao)
        {
            case "tipo": TipoAberto = !TipoAberto; break;
            case "contato": ContatoAberto = !ContatoAberto; break;
            case "endereco": EnderecoAberto = !EnderecoAberto; break;
            case "detalhes": DetalhesAberto = !DetalhesAberto; break;
        }
    }

    [RelayCommand]
    private async Task Fechar() => await Shell.Current.GoToAsync("..");

    [RelayCommand]
    private async Task Salvar()
    {
        var cliente = new ClienteItem
        {
            Id = _id,
            Nome = Nome,
            Origem = Origem,
            PessoaJuridica = PessoaJuridica,
            Documento = Documento,
            Telefone = Telefone,
            Email = Email,
            Cep = Cep,
            Logradouro = Logradouro,
            Numero = Numero,
            Complemento = Complemento,
            Bairro = Bairro,
            Cidade = Cidade,
            Estado = Estado,
            Aniversario = TemAniversario ? AniversarioData.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "",
            Anotacoes = Anotacoes
        };

        var (ok, erro) = _id == 0
            ? await _service.CadastrarClienteAsync(cliente)
            : await _service.AtualizarClienteAsync(cliente);

        if (!ok)
        {
            await Shell.Current.DisplayAlertAsync("Cliente", erro ?? "Não foi possível salvar.", "OK");
            return;
        }

        await Shell.Current.GoToAsync("..");
    }
}
