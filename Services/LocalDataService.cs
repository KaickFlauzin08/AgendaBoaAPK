using System.Globalization;
using System.Text;
using AgendaBoaAPK.Models;
using SQLite;

namespace AgendaBoaAPK.Services;

// ======================= TABELAS =======================
public class ClienteDb
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string? Origem { get; set; }
    public bool PessoaJuridica { get; set; }
    public string? Documento { get; set; }
    public string? Telefone { get; set; }
    public string? Email { get; set; }
    public string? Endereco { get; set; }      // coluna antiga (mantida para não perder dados)
    public string? Cep { get; set; }
    public string? Logradouro { get; set; }
    public string? Numero { get; set; }
    public string? Complemento { get; set; }
    public string? Bairro { get; set; }
    public string? Cidade { get; set; }
    public string? Estado { get; set; }
    public string? Aniversario { get; set; }
    public string? Anotacoes { get; set; }
    public DateTime CriadoEm { get; set; }
}

public class ServicoDb
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public string Nome { get; set; } = "";
    public decimal Valor { get; set; }
    public string? Descricao { get; set; }
}

public class PecaDb
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Unidade { get; set; } = "unidade";
    public decimal Valor { get; set; }
    public decimal Estoque { get; set; }
}

public class CompromissoDb
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public int? ClienteId { get; set; }
    public string Titulo { get; set; } = "";
    public DateTime DataHora { get; set; }
    public string Status { get; set; } = "Agendado";   // Agendado, Concluído, Cancelado
    public string? Observacao { get; set; }
}

public class RecebimentoDb
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public int? ClienteId { get; set; }
    public string? Descricao { get; set; }
    public decimal Valor { get; set; }
    public DateTime DataHora { get; set; }
    public string? Forma { get; set; }
    public string Status { get; set; } = "Recebido";   // Recebido, A receber, Em atraso
}

public class CustoDb
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public string? Descricao { get; set; }
    public decimal Valor { get; set; }
    public DateTime DataHora { get; set; }
    public string Status { get; set; } = "Pago";       // Pago, Previsto, Em atraso
}

public class ConfigDb
{
    [PrimaryKey] public string Chave { get; set; } = "";
    public string? Valor { get; set; }
}

// ======================= SERVIÇO =======================
public class LocalDataService
{
    private SQLiteAsyncConnection? _db;
    private static string Caminho => Path.Combine(FileSystem.AppDataDirectory, "agendaboa.db3");
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    private async Task<SQLiteAsyncConnection> DbAsync()
    {
        if (_db is not null) return _db;

        await _dbLock.WaitAsync();
        try
        {
            if (_db is not null) return _db;

            var db = new SQLiteAsyncConnection(Caminho);
            await db.CreateTableAsync<ClienteDb>();
            await db.CreateTableAsync<ServicoDb>();
            await db.CreateTableAsync<PecaDb>();
            await db.CreateTableAsync<CompromissoDb>();
            await db.CreateTableAsync<RecebimentoDb>();
            await db.CreateTableAsync<CustoDb>();
            await db.CreateTableAsync<ConfigDb>();

            _db = db;
            return db;
        }
        finally { _dbLock.Release(); }
    }

    private async Task FecharBancoAsync()
    {
        await _dbLock.WaitAsync();
        try
        {
            if (_db is not null)
            {
                await _db.CloseAsync();
                _db = null;
            }
        }
        finally { _dbLock.Release(); }
    }

    private static string? Limpar(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    // ---------- Clientes ----------
    private static ClienteItem ParaItem(ClienteDb c) => new()
    {
        Id = c.Id,
        Nome = c.Nome,
        Origem = c.Origem,
        PessoaJuridica = c.PessoaJuridica,
        Documento = c.Documento,
        Telefone = c.Telefone,
        Email = c.Email,
        Cep = c.Cep,
        Logradouro = c.Logradouro ?? c.Endereco,
        Numero = c.Numero,
        Complemento = c.Complemento,
        Bairro = c.Bairro,
        Cidade = c.Cidade,
        Estado = c.Estado,
        Aniversario = c.Aniversario,
        Anotacoes = c.Anotacoes
    };

    private static void Copiar(ClienteItem de, ClienteDb para)
    {
        para.Nome = de.Nome.Trim();
        para.Origem = Limpar(de.Origem);
        para.PessoaJuridica = de.PessoaJuridica;
        para.Documento = Limpar(de.Documento);
        para.Telefone = Limpar(de.Telefone);
        para.Email = Limpar(de.Email);
        para.Endereco = null;
        para.Cep = Limpar(de.Cep);
        para.Logradouro = Limpar(de.Logradouro);
        para.Numero = Limpar(de.Numero);
        para.Complemento = Limpar(de.Complemento);
        para.Bairro = Limpar(de.Bairro);
        para.Cidade = Limpar(de.Cidade);
        para.Estado = Limpar(de.Estado)?.ToUpperInvariant();
        para.Aniversario = Limpar(de.Aniversario);
        para.Anotacoes = Limpar(de.Anotacoes);
    }

    private static string? Validar(ClienteItem c)
    {
        if ((c.Nome ?? "").Trim().Length < 2) return "Digite o nome do cliente.";
        var niver = Limpar(c.Aniversario);
        if (niver is not null && !DateTime.TryParseExact(niver, "dd/MM/yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            return "Aniversário inválido. Use o formato dd/mm/aaaa.";
        return null;
    }

    public async Task<List<ClienteItem>> GetClientesAsync()
    {
        var db = await DbAsync();
        var lista = await db.Table<ClienteDb>().ToListAsync();
        return lista
            .OrderBy(c => c.Nome, StringComparer.CurrentCultureIgnoreCase)
            .Select(ParaItem).ToList();
    }

    public async Task<(bool, string?)> CadastrarClienteAsync(ClienteItem cliente)
    {
        var erro = Validar(cliente);
        if (erro is not null) return (false, erro);

        var db = await DbAsync();
        var novo = new ClienteDb { CriadoEm = DateTime.Now };
        Copiar(cliente, novo);
        await db.InsertAsync(novo);
        return (true, null);
    }

    public async Task<(bool, string?)> AtualizarClienteAsync(ClienteItem cliente)
    {
        var erro = Validar(cliente);
        if (erro is not null) return (false, erro);

        var db = await DbAsync();
        var c = await db.FindAsync<ClienteDb>(cliente.Id);
        if (c is null) return (false, "Cliente não encontrado.");

        Copiar(cliente, c);
        await db.UpdateAsync(c);
        return (true, null);
    }

    public async Task<(bool, string?)> ExcluirClienteAsync(int id)
    {
        var db = await DbAsync();

        var comps = await db.Table<CompromissoDb>().Where(x => x.ClienteId == id).ToListAsync();
        foreach (var x in comps) { x.ClienteId = null; await db.UpdateAsync(x); }

        var recs = await db.Table<RecebimentoDb>().Where(x => x.ClienteId == id).ToListAsync();
        foreach (var x in recs) { x.ClienteId = null; await db.UpdateAsync(x); }

        await db.DeleteAsync<ClienteDb>(id);
        return (true, null);
    }

    // ---------- Configurações ----------
    public async Task<string?> LerConfigAsync(string chave)
    {
        var db = await DbAsync();
        var c = await db.FindAsync<ConfigDb>(chave);
        return c?.Valor;
    }

    public async Task SalvarConfigAsync(string chave, string? valor)
    {
        var db = await DbAsync();
        await db.InsertOrReplaceAsync(new ConfigDb { Chave = chave, Valor = valor });
    }

    // ---------- Serviços ----------
    public async Task<List<ServicoItem>> GetServicosAsync()
    {
        var db = await DbAsync();
        var lista = await db.Table<ServicoDb>().OrderBy(s => s.Nome).ToListAsync();
        return lista.Select(s => new ServicoItem { Id = s.Id, Nome = s.Nome, Valor = s.Valor, Descricao = s.Descricao }).ToList();
    }

    public async Task<(bool, string?)> CadastrarServicoAsync(string nome, decimal valor, string? descricao)
    {
        nome = (nome ?? "").Trim();
        if (nome.Length < 2) return (false, "Digite o nome do serviço.");
        var db = await DbAsync();
        await db.InsertAsync(new ServicoDb { Nome = nome, Valor = valor, Descricao = Limpar(descricao) });
        return (true, null);
    }

    public async Task<(bool, string?)> AtualizarServicoAsync(int id, string nome, decimal valor, string? descricao)
    {
        nome = (nome ?? "").Trim();
        if (nome.Length < 2) return (false, "Digite o nome do serviço.");

        var db = await DbAsync();
        var s = await db.FindAsync<ServicoDb>(id);
        if (s is null) return (false, "Serviço não encontrado.");
        s.Nome = nome;
        s.Valor = valor;
        s.Descricao = Limpar(descricao);
        await db.UpdateAsync(s);
        return (true, null);
    }

    public async Task<(bool, string?)> ExcluirServicoAsync(int id)
    {
        var db = await DbAsync();
        await db.DeleteAsync<ServicoDb>(id);
        return (true, null);
    }

    // ---------- Peças ----------
    public async Task<List<PecaItem>> GetPecasAsync()
    {
        var db = await DbAsync();
        var lista = await db.Table<PecaDb>().OrderBy(p => p.Nome).ToListAsync();
        return lista.Select(p => new PecaItem { Id = p.Id, Nome = p.Nome, Unidade = p.Unidade, Valor = p.Valor, Estoque = p.Estoque }).ToList();
    }

    public async Task<(bool, string?)> CadastrarPecaAsync(string nome, string unidade, decimal valor, decimal estoque)
    {
        nome = (nome ?? "").Trim();
        if (nome.Length < 2) return (false, "Digite o nome da peça.");
        var unidadeLimpa = string.IsNullOrWhiteSpace(unidade) ? "unidade" : unidade.Trim();

        var db = await DbAsync();
        var existentes = await db.Table<PecaDb>().ToListAsync();
        var existente = existentes.FirstOrDefault(p =>
            string.Equals(p.Nome, nome, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(p.Unidade, unidadeLimpa, StringComparison.OrdinalIgnoreCase));

        if (existente is not null)
        {
            existente.Valor = valor;
            existente.Estoque = estoque;
            await db.UpdateAsync(existente);
            return (true, null);
        }

        await db.InsertAsync(new PecaDb
        {
            Nome = nome,
            Unidade = unidadeLimpa,
            Valor = valor,
            Estoque = estoque
        });
        return (true, null);
    }

    public async Task<(bool, string?)> AtualizarPecaAsync(int id, string nome, string unidade, decimal valor, decimal estoque)
    {
        nome = (nome ?? "").Trim();
        if (nome.Length < 2) return (false, "Digite o nome da peça.");

        var db = await DbAsync();
        var p = await db.FindAsync<PecaDb>(id);
        if (p is null) return (false, "Peça não encontrada.");
        p.Nome = nome;
        p.Unidade = string.IsNullOrWhiteSpace(unidade) ? "unidade" : unidade.Trim();
        p.Valor = valor;
        p.Estoque = estoque;
        await db.UpdateAsync(p);
        return (true, null);
    }

    public async Task<(bool, string?)> ExcluirPecaAsync(int id)
    {
        var db = await DbAsync();
        await db.DeleteAsync<PecaDb>(id);
        return (true, null);
    }

    // ---------- Recebimentos / Pedidos ----------
    public async Task SalvarRecebimentoAsync(int? clienteId, string? descricao, decimal valor, DateTime dataHora, string? forma, string status = "A receber")
    {
        var db = await DbAsync();
        await db.InsertAsync(new RecebimentoDb
        {
            ClienteId = clienteId,
            Descricao = Limpar(descricao),
            Valor = valor,
            DataHora = dataHora,
            Forma = Limpar(forma),
            Status = string.IsNullOrWhiteSpace(status) ? "A receber" : status.Trim()
        });
    }

    public async Task<List<RecebimentoDb>> GetRecebimentosAsync()
    {
        var db = await DbAsync();
        return await db.Table<RecebimentoDb>()
            .OrderByDescending(r => r.DataHora)
            .ToListAsync();
    }

    public async Task MarcarRecebimentoPagoAsync(int id, bool pago)
    {
        var db = await DbAsync();
        var r = await db.FindAsync<RecebimentoDb>(id);
        if (r is null) return;

        r.Status = pago ? "Recebido" : "A receber";
        await db.UpdateAsync(r);
    }

    public async Task ExcluirRecebimentoAsync(int id)
    {
        var db = await DbAsync();
        await db.DeleteAsync<RecebimentoDb>(id);
    }

    public async Task<List<PedidoItem>> GetPedidosAsync()
    {
        var db = await DbAsync();
        var recebimentos = await db.Table<RecebimentoDb>()
            .OrderByDescending(r => r.DataHora)
            .ToListAsync();
        var clientes = await db.Table<ClienteDb>().ToListAsync();
        var mapaClientes = clientes.ToDictionary(c => c.Id, c => c.Nome);

        return recebimentos.Select(r => new PedidoItem
        {
            Id = r.Id,
            ClienteId = r.ClienteId,
            ClienteNome = (r.ClienteId.HasValue && mapaClientes.TryGetValue(r.ClienteId.Value, out var nome))
                ? nome
                : "Cliente avulso",
            Descricao = string.IsNullOrWhiteSpace(r.Descricao) ? "Pedido" : r.Descricao,
            Valor = r.Valor,
            DataHora = r.DataHora,
            Forma = string.IsNullOrWhiteSpace(r.Forma) ? "Pix" : r.Forma,
            Status = string.IsNullOrWhiteSpace(r.Status) ? "A receber" : r.Status
        }).ToList();
    }

    public async Task AlternarStatusPedidoAsync(int id)
    {
        var db = await DbAsync();
        var r = await db.FindAsync<RecebimentoDb>(id);
        if (r is null) return;

        r.Status = string.Equals(r.Status, "Recebido", StringComparison.OrdinalIgnoreCase)
            ? "A receber"
            : "Recebido";
        await db.UpdateAsync(r);
    }

    public async Task ExcluirPedidoAsync(int id)
    {
        var db = await DbAsync();
        await db.DeleteAsync<RecebimentoDb>(id);
    }

    public async Task AtualizarStatusPedidoAsync(int id, string novoStatus)
    {
        var db = await DbAsync();
        var r = await db.FindAsync<RecebimentoDb>(id);
        if (r is null) return;

        r.Status = string.IsNullOrWhiteSpace(novoStatus) ? "Pendente" : novoStatus.Trim();
        await db.UpdateAsync(r);
    }

    // ---------- Backup & Restauração ----------
    private static readonly byte[] CabecalhoSqlite = Encoding.ASCII.GetBytes("SQLite format 3\0");

    private static void LimparTemporarios(string prefixo)
    {
        try
        {
            foreach (var f in Directory.GetFiles(FileSystem.CacheDirectory, prefixo + "*"))
            {
                try { File.Delete(f); } catch { }
            }
        }
        catch { }
    }

    public async Task<string> CriarBackupAsync()
    {
        LimparTemporarios("backup-agendaboa-");

        var destino = Path.Combine(FileSystem.CacheDirectory, $"backup-agendaboa-{DateTime.Now:yyyyMMdd-HHmmss}.db3");
        if (File.Exists(destino)) File.Delete(destino);

        try
        {
            var db = await DbAsync();
            await db.ExecuteAsync($"VACUUM INTO '{destino.Replace("'", "''")}'");
        }
        catch
        {
            await FecharBancoAsync();
            File.Copy(Caminho, destino, overwrite: true);
            await DbAsync();
        }

        var erro = ValidarBanco(destino);
        if (erro is not null)
            throw new InvalidOperationException("O backup foi gerado com problema: " + erro);

        return destino;
    }

    private static string? ValidarBanco(string caminho)
    {
        try
        {
            var info = new FileInfo(caminho);
            if (!info.Exists || info.Length < 512)
                return "O arquivo está vazio ou é pequeno demais para ser um backup.";

            var inicio = new byte[CabecalhoSqlite.Length];
            using (var fs = File.OpenRead(caminho))
            {
                if (fs.Read(inicio, 0, inicio.Length) < inicio.Length || !inicio.SequenceEqual(CabecalhoSqlite))
                    return "Esse arquivo não é um backup válido (não é um banco SQLite).";
            }

            var conn = new SQLiteConnection(caminho, SQLiteOpenFlags.ReadOnly);
            try
            {
                var integridade = conn.ExecuteScalar<string>("PRAGMA integrity_check");
                if (!string.Equals(integridade, "ok", StringComparison.OrdinalIgnoreCase))
                    return "O arquivo de backup está danificado.";

                var tabelas = conn.ExecuteScalar<int>(
                    "SELECT count(*) FROM sqlite_master WHERE type='table' AND name IN ('ClienteDb','ServicoDb','PecaDb','CompromissoDb')");
                if (tabelas < 4)
                    return "Esse arquivo não é um backup deste aplicativo.";
            }
            finally { conn.Close(); }

            return null;
        }
        catch (Exception ex)
        {
            return "Não foi possível ler o arquivo: " + ex.Message;
        }
    }

    public async Task<(bool Sucesso, string? Erro)> RestaurarBackupAsync(FileResult arquivo)
    {
        var temp = Path.Combine(FileSystem.CacheDirectory, "restaurar-temp.db3");
        var seguranca = Path.Combine(FileSystem.CacheDirectory, "banco-antes-da-restauracao.db3");

        try
        {
            using (var origem = await arquivo.OpenReadAsync())
            using (var destino = File.Create(temp))
            {
                await origem.CopyToAsync(destino);
            }

            var erro = ValidarBanco(temp);
            if (erro is not null) return (false, erro);

            await FecharBancoAsync();
            var tinhaBanco = File.Exists(Caminho);
            if (tinhaBanco) File.Copy(Caminho, seguranca, overwrite: true);

            foreach (var extra in new[] { "-wal", "-shm", "-journal" })
            {
                try { File.Delete(Caminho + extra); } catch { }
            }
            File.Copy(temp, Caminho, overwrite: true);

            try
            {
                await DbAsync();
            }
            catch (Exception ex)
            {
                await FecharBancoAsync();
                if (tinhaBanco) File.Copy(seguranca, Caminho, overwrite: true);
                await DbAsync();
                return (false, "Não foi possível abrir o backup. Seus dados atuais foram mantidos. (" + ex.Message + ")");
            }

            return (true, null);
        }
        catch (Exception ex)
        {
            try { await DbAsync(); } catch { }
            return (false, ex.Message);
        }
        finally
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
        }
    }
}