using System.Net.Http;
using MVMaui.Services.Sync.Contracts;

namespace MVMaui.Services.Sync;

/// <summary>
/// Fala diretamente com o backend de sincronizacao - o mesmo servidor/contrato ja usado pelo
/// app Xamarin de referencia (endpoints GetTablesConfiguration, GetDataRowCount, GetData,
/// GetCurrentDateTime). Usa um HttpClient unico, compartilhado e configurado uma vez
/// (registrado no MauiProgram), em vez de um "new HttpClient()" por chamada como no app
/// original - isso evita reabrir conexao/TLS a cada requisicao.
///
/// Nenhum metodo aqui engole excecao: qualquer falha de rede, HTTP ou de parsing sempre
/// vira uma SyncException (com retry automatico antes de desistir). Essa e a correcao central
/// do bug identificado no HttpManager do app Xamarin.
/// </summary>
public class SyncApiClient
{
	private readonly HttpClient _httpClient;
	private readonly SyncSettings _settings;

	public SyncApiClient(HttpClient httpClient, SyncSettings settings)
	{
		_httpClient = httpClient;
		_settings = settings;

		if (_httpClient.Timeout != _settings.TimeoutPorChamada)
			_httpClient.Timeout = _settings.TimeoutPorChamada;
	}

	public Task<List<SyncTableConfig>> BuscarTabelasParaSincronizarAsync(string syncType, string dataUltimaAtualizacao) =>
		ExecutarAsync(
			$"{_settings.BaseUrl}/GetTablesConfiguration?devicetype={_settings.DeviceType}&SyncType={syncType}",
			$"GetTablesConfiguration({syncType})",
			envelope =>
			{
				if (!envelope.IsSuccess)
					throw new SyncException("Servidor recusou GetTablesConfiguration (success=false).");

				return envelope.GetValue<List<SyncTableConfig>>("tables") ?? new List<SyncTableConfig>();
			});

	public Task<int> BuscarContagemDaTabelaAsync(string nomeTabela, int lastId, int codUsuario, string dataUltimaSincronizacao) =>
		ExecutarAsync(
			$"{_settings.BaseUrl}/GetDataRowCount?devicetype={_settings.DeviceType}&tablename={nomeTabela}&lastID={lastId}&userID={codUsuario}&dataUltimaSincronizacao={dataUltimaSincronizacao}",
			$"GetDataRowCount({nomeTabela})",
			envelope =>
			{
				if (!envelope.IsSuccess)
					throw new SyncException($"Servidor recusou GetDataRowCount para '{nomeTabela}' (success=false).");

				return envelope.GetInt("rowcount") ?? 0;
			});

	/// <summary>
	/// Baixa um bloco de linhas a partir de lastId. Um bloco com zero linhas e success=true
	/// significa "fim legitimo da tabela". success=false vira excecao - NUNCA e tratado
	/// como fim de tabela (esse era exatamente o bug do app Xamarin).
	/// </summary>
	public Task<SyncDataBlock> BuscarBlocoDeDadosAsync(string nomeTabela, int lastId, int codUsuario, string dataUltimaSincronizacao) =>
		ExecutarAsync(
			$"{_settings.BaseUrl}/GetData?devicetype={_settings.DeviceType}&tablename={nomeTabela}&lastID={lastId}&userID={codUsuario}&dataUltimaSincronizacao={dataUltimaSincronizacao}",
			$"GetData({nomeTabela}, lastID={lastId})",
			envelope =>
			{
				if (!envelope.IsSuccess)
					throw new SyncException($"Servidor recusou GetData para '{nomeTabela}' (success=false) no bloco a partir do ID {lastId}.");

				var linhas = envelope.GetRows("data");
				var colunas = envelope.GetValue<List<TableColumnInfo>>("tableinfo") ?? new List<TableColumnInfo>();

				return new SyncDataBlock(linhas, colunas);
			});

	public Task<DateTime> BuscarDataDoServidorAsync() =>
		ExecutarAsync(
			$"{_settings.BaseUrl}/GetCurrentDateTime",
			"GetCurrentDateTime",
			envelope =>
			{
				var valor = envelope.GetString("currentDateTime");
				if (valor is null || !DateTime.TryParse(valor, out var data))
					throw new SyncException("Servidor nao retornou uma data valida em GetCurrentDateTime.");

				return data;
			});

	private async Task<T> ExecutarAsync<T>(string url, string descricaoOperacao, Func<SyncEnvelope, T> converter)
	{
		if (!_settings.TemBaseUrlConfigurada)
		{
			throw new SyncException(
				"BaseUrl de sincronizacao nao configurada. Configure SyncSettings.BaseUrl (ex: no MauiProgram) " +
				"com o endereco do servidor antes de sincronizar.");
		}

		return await RetryHelper.ExecutarComRetryAsync(
			async () =>
			{
				using var resposta = await _httpClient.GetAsync(url);

				if (!resposta.IsSuccessStatusCode)
					throw new SyncException($"HTTP {(int)resposta.StatusCode} ao chamar {descricaoOperacao}.");

				var json = await resposta.Content.ReadAsStringAsync();
				var envelope = SyncEnvelope.Parse(json);
				return converter(envelope);
			},
			_settings.MaxTentativas,
			_settings.EsperaEntreTentativas,
			descricaoOperacao);
	}
}
