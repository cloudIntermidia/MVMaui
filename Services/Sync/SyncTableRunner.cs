using System.Threading;
using MVMaui.Services.Sync.Contracts;

namespace MVMaui.Services.Sync;

/// <summary>
/// Sincroniza uma unica tabela, bloco a bloco. Reescreve o loop equivalente do app Xamarin
/// de referencia (SincronizacaoPageViewModel.SincronizarDados), corrigindo os dois bugs que
/// causavam blocos "furados" sem nenhum erro visivel:
///
///   1) Falha de rede/timeout nunca mais e silenciosa - o SyncApiClient sempre propaga como
///      excecao (com retry automatico antes disso), em vez de retornar null.
///   2) success=false do servidor e tratado como ERRO, nao mais como "a tabela terminou".
///      So um bloco vazio com success=true e interpretado como fim legitimo dos dados.
///
/// Alem disso, ao final de cada tabela, a quantidade de linhas efetivamente baixadas e
/// comparada com o total que o proprio servidor informou (GetDataRowCount) antes de considerar
/// a tabela como sincronizada - o app original nunca fazia essa checagem de fechamento.
/// </summary>
public class SyncTableRunner
{
	private readonly SyncApiClient _apiClient;
	private readonly LocalSchemaManager _schemaManager;

	public SyncTableRunner(SyncApiClient apiClient, LocalSchemaManager schemaManager)
	{
		_apiClient = apiClient;
		_schemaManager = schemaManager;
	}

	public async Task<SyncTableResult> SincronizarTabelaAsync(
		SyncTableConfig tabela,
		int codUsuario,
		string dataUltimaAtualizacao,
		IProgress<SyncProgress>? progresso,
		CancellationToken cancellationToken)
	{
		var totalEsperado = await _apiClient.BuscarContagemDaTabelaAsync(tabela.NomeTabela, 0, codUsuario, dataUltimaAtualizacao)
			.ConfigureAwait(false);

		if (totalEsperado == 0)
			return SyncTableResult.SemAlteracoes(tabela);

		var tamanhoBloco = Math.Max(tabela.MaxRegister, 1);
		var blocosEsperados = (int)Math.Ceiling(totalEsperado / (double)tamanhoBloco);

		var lastId = 0;
		var totalBaixado = 0;
		var blocoAtual = 0;
		var schemaCriado = false;

		while (true)
		{
			cancellationToken.ThrowIfCancellationRequested();

			var bloco = await _apiClient.BuscarBlocoDeDadosAsync(tabela.NomeTabela, lastId, codUsuario, dataUltimaAtualizacao)
				.ConfigureAwait(false);

			if (bloco.Linhas.Count == 0)
				break; // Fim legitimo dos dados - sinalizado explicitamente pelo servidor (success=true, sem linhas).

			if (!schemaCriado)
			{
				await _schemaManager.GarantirTabelasAsync(tabela.NomeTabelaCliente, bloco.Colunas).ConfigureAwait(false);
				await _schemaManager.LimparStagingAsync(tabela.NomeTabelaCliente).ConfigureAwait(false);
				schemaCriado = true;
			}

			await _schemaManager.InserirNoStagingAsync(tabela.NomeTabelaCliente, bloco.Linhas, bloco.Colunas).ConfigureAwait(false);

			lastId = ObterMaiorId(bloco.Linhas, lastId);
			totalBaixado += bloco.Linhas.Count;
			blocoAtual++;

			progresso?.Report(new SyncProgress(tabela.NomeTabelaCliente, blocoAtual, Math.Max(blocosEsperados, blocoAtual), totalBaixado, totalEsperado));

			if (totalBaixado >= totalEsperado)
				break;
		}

		if (totalBaixado != totalEsperado)
		{
			throw new SyncException(
				$"Tabela '{tabela.NomeTabelaCliente}': esperava {totalEsperado} registro(s) mas baixou {totalBaixado}. " +
				"Sincronizacao desta tabela nao sera considerada concluida - nada sera promovido para a tabela real.");
		}

		return SyncTableResult.Concluida(tabela, totalBaixado);
	}

	private static int ObterMaiorId(IReadOnlyList<Dictionary<string, string?>> linhas, int valorAtual)
	{
		var maior = valorAtual;

		foreach (var linha in linhas)
		{
			if (linha.TryGetValue("ID", out var valor) && int.TryParse(valor, out var id) && id > maior)
				maior = id;
		}

		return maior;
	}
}
