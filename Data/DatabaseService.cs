using MVMaui.Models;
using SQLite;

namespace MVMaui.Data;

/// <summary>
/// Conexao com o banco SQLite local. Comeca minima, so com a tabela de Usuario
/// (o que a tela de Login precisa). Cada modulo novo adiciona suas proprias tabelas aqui,
/// conforme a regra combinada de "telas primeiro, infra depois".
/// </summary>
public class DatabaseService
{
	private const string NomeArquivoBanco = "mvmaui.db3";
	private SQLiteAsyncConnection? _conexao;

	/// <summary>
	/// Exposto como publico para que outros modulos de infraestrutura (ex: o motor de
	/// Sincronizacao, em Services/Sync) possam criar/gravar suas proprias tabelas na mesma
	/// conexao, sem duplicar a logica de abrir/cachear o SQLiteAsyncConnection.
	/// </summary>
	public async Task<SQLiteAsyncConnection> ObterConexaoAsync()
	{
		if (_conexao is not null)
			return _conexao;

		var caminhoBanco = Path.Combine(FileSystem.AppDataDirectory, NomeArquivoBanco);
		_conexao = new SQLiteAsyncConnection(caminhoBanco);

		await _conexao.CreateTableAsync<Usuario>();
		await SeedUsuarioTesteAsync(_conexao);

		return _conexao;
	}

	/// <summary>
	/// Enquanto nao existe o modulo de Sincronizacao, cria um usuario de teste
	/// na primeira execucao para dar pra testar o Login de ponta a ponta.
	/// Remover assim que a sincronizacao real existir.
	/// </summary>
	private static async Task SeedUsuarioTesteAsync(SQLiteAsyncConnection conexao)
	{
		var existeAlgumUsuario = await conexao.Table<Usuario>().CountAsync() > 0;
		if (existeAlgumUsuario)
			return;

		await conexao.InsertAsync(new Usuario
		{
			Login = "teste",
			Senha = "1234",
			Nome = "Usuario de Teste"
		});
	}

	public async Task<Usuario?> BuscarUsuarioAsync(string login, string senha)
	{
		var conexao = await ObterConexaoAsync();
		return await conexao.Table<Usuario>()
			.Where(u => u.Login == login && u.Senha == senha)
			.FirstOrDefaultAsync();
	}
}
