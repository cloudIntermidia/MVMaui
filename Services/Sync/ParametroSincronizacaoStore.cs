using MVMaui.Data;
using MVMaui.Models;

namespace MVMaui.Services.Sync;

/// <summary>
/// Armazenamento local simples de parametros de sincronizacao (chave/valor) - por enquanto
/// so a data da ultima sincronizacao e o codigo do usuario. Cria sua propria tabela sob
/// demanda, seguindo a mesma ideia do DatabaseService (infra minima, cresce conforme
/// necessario).
/// </summary>
public class ParametroSincronizacaoStore
{
	private readonly DatabaseService _databaseService;
	private bool _tabelaGarantida;

	public ParametroSincronizacaoStore(DatabaseService databaseService)
	{
		_databaseService = databaseService;
	}

	private async Task GarantirTabelaAsync()
	{
		if (_tabelaGarantida)
			return;

		var conexao = await _databaseService.ObterConexaoAsync();
		await conexao.CreateTableAsync<ParametroSincronizacao>();
		_tabelaGarantida = true;
	}

	public async Task<string?> ObterValorAsync(string chave)
	{
		await GarantirTabelaAsync();
		var conexao = await _databaseService.ObterConexaoAsync();
		var parametro = await conexao.Table<ParametroSincronizacao>().Where(p => p.Chave == chave).FirstOrDefaultAsync();
		return parametro?.Valor;
	}

	public async Task SalvarValorAsync(string chave, string valor)
	{
		await GarantirTabelaAsync();
		var conexao = await _databaseService.ObterConexaoAsync();
		await conexao.InsertOrReplaceAsync(new ParametroSincronizacao { Chave = chave, Valor = valor });
	}
}
