using System.Collections.Concurrent;
using System.Threading;
using MVMaui.Services.Sync.Contracts;

namespace MVMaui.Services.Sync;

/// <summary>
/// Orquestra uma sincronizacao completa: busca a lista de tabelas a sincronizar, baixa cada
/// uma delas (a primeira tabela sozinha, as demais em paralelo com um limite de concorrencia -
/// o app Xamarin de referencia sincroniza tudo em sequencia, uma tabela de cada vez, o que e
/// mais lento sem necessidade real na maioria dos casos), e so promove os dados para as
/// tabelas reais - e avanca a data de referencia - se NENHUMA tabela falhou. Essa semantica
/// "tudo ou nada" e a mesma do app original; o que muda e que agora um erro real de verdade
/// interrompe e avisa, em vez de passar batido.
///
/// Este motor e deliberadamente generico: nao contem nenhuma regra de negocio especifica de
/// cliente (ex: a logica de "Feira" ou excecoes por nome de tabela do app de referencia).
/// Ponto de extensao natural quando este projeto for replicado para um cliente especifico.
/// </summary>
public class SyncOrchestrator
{
	private const string TipoSincronizacaoPadrao = "A,E,M";

	/// <summary>
	/// Fotos usam um protocolo bem diferente no backend de referencia (busca de IDs por
	/// bloco + download por ID via GetBlocosIDsFotos/GetDataByIDs, em vez de paginacao
	/// sequencial por ID via GetData/GetDataRowCount). Esse fluxo ainda nao foi portado
	/// para este motor generico, entao tabelas de foto sao deliberadamente puladas aqui
	/// (nao e uma omissao silenciosa - decisao de escopo documentada).
	/// </summary>
	private const string FiltroTabelaFoto = "FOTO_PRODUTO";

	private readonly SyncApiClient _apiClient;
	private readonly SyncTableRunner _tableRunner;
	private readonly LocalSchemaManager _schemaManager;
	private readonly SyncSettings _settings;

	public SyncOrchestrator(SyncApiClient apiClient, SyncTableRunner tableRunner, LocalSchemaManager schemaManager, SyncSettings settings)
	{
		_apiClient = apiClient;
		_tableRunner = tableRunner;
		_schemaManager = schemaManager;
		_settings = settings;
	}

	public async Task<SyncResult> SincronizarAsync(
		int codUsuario,
		string dataUltimaAtualizacao,
		IProgress<SyncProgress>? progresso = null,
		CancellationToken cancellationToken = default)
	{
		var dataServidor = await _apiClient.BuscarDataDoServidorAsync().ConfigureAwait(false);

		var todasAsTabelas = await _apiClient.BuscarTabelasParaSincronizarAsync(TipoSincronizacaoPadrao, dataUltimaAtualizacao).ConfigureAwait(false);

		var tabelas = todasAsTabelas
			.Where(t => !t.NomeTabela.Contains(FiltroTabelaFoto, StringComparison.OrdinalIgnoreCase))
			.OrderBy(t => t.Ordem)
			.ToList();

		if (tabelas.Count == 0)
			return SyncResult.SemNada(dataServidor);

		var erros = new ConcurrentDictionary<string, Exception>();
		var concluidas = new ConcurrentBag<SyncTableResult>();

		// A primeira tabela (por Ordem) sincroniza sozinha antes das demais. No app de
		// referencia isso importa porque a primeira tabela costuma ser a de Usuario, cujo
		// resultado pode influenciar como as tabelas seguintes sao filtradas. Esse tipo de
		// dependencia entre tabelas e regra de negocio especifica - fica de fora deste motor
		// generico - mas o encadeamento em si (1a tabela primeiro, resto depois) e mantido
		// como uma protecao razoavel por padrao.
		var primeira = tabelas[0];
		var restante = tabelas.Skip(1).ToList();

		await SincronizarUmaTabelaAsync(primeira, codUsuario, dataUltimaAtualizacao, progresso, erros, concluidas, cancellationToken)
			.ConfigureAwait(false);

		if (erros.IsEmpty && restante.Count > 0)
		{
			await ExecutarComConcorrenciaAsync(
				restante,
				_settings.ConcorrenciaMaxima,
				tabela => SincronizarUmaTabelaAsync(tabela, codUsuario, dataUltimaAtualizacao, progresso, erros, concluidas, cancellationToken))
				.ConfigureAwait(false);
		}

		if (!erros.IsEmpty)
			return SyncResult.ComErros(erros.Select(e => $"{e.Key}: {e.Value.Message}").ToList());

		var nomesParaPromover = concluidas
			.Where(c => c.TeveDados)
			.Select(c => c.Tabela.NomeTabelaCliente)
			.Distinct()
			.ToList();

		if (nomesParaPromover.Count > 0)
			await _schemaManager.PromoverTodasAsync(nomesParaPromover).ConfigureAwait(false);

		return SyncResult.Sucesso(dataServidor, concluidas.Sum(c => c.LinhasSincronizadas));
	}

	private async Task SincronizarUmaTabelaAsync(
		SyncTableConfig tabela,
		int codUsuario,
		string dataUltimaAtualizacao,
		IProgress<SyncProgress>? progresso,
		ConcurrentDictionary<string, Exception> erros,
		ConcurrentBag<SyncTableResult> concluidas,
		CancellationToken cancellationToken)
	{
		try
		{
			var resultado = await _tableRunner.SincronizarTabelaAsync(tabela, codUsuario, dataUltimaAtualizacao, progresso, cancellationToken)
				.ConfigureAwait(false);
			concluidas.Add(resultado);
		}
		catch (Exception ex)
		{
			erros[tabela.NomeTabelaCliente] = ex;
		}
	}

	private static async Task ExecutarComConcorrenciaAsync<T>(IReadOnlyList<T> itens, int concorrenciaMaxima, Func<T, Task> acao)
	{
		using var semaforo = new SemaphoreSlim(Math.Max(1, concorrenciaMaxima));

		var tarefas = itens.Select(async item =>
		{
			await semaforo.WaitAsync().ConfigureAwait(false);
			try
			{
				await acao(item).ConfigureAwait(false);
			}
			finally
			{
				semaforo.Release();
			}
		});

		await Task.WhenAll(tarefas).ConfigureAwait(false);
	}
}
