using System.Globalization;
using System.Text;
using MVMaui.Data;
using MVMaui.Services.Sync.Contracts;

namespace MVMaui.Services.Sync;

/// <summary>
/// Cria e mantem, em tempo de execucao, as tabelas SQLite locais necessarias para sincronizar
/// - tanto a tabela real (ex: TBT_CLIENTE) quanto uma tabela de staging (SYNC_TBT_CLIENTE) onde
/// os blocos baixados ficam ate a sincronizacao inteira terminar com sucesso. As colunas vem do
/// TableColumnInfo que o proprio servidor manda a cada bloco - por isso este motor nao depende
/// de um modelo de banco escrito a mao para cada tabela do cliente. Quando voce tiver o
/// modelo real das tabelas, ele pode ser usado para validacao/otimizacao adicional, mas nao e
/// necessario para o motor funcionar.
///
/// Assume que toda tabela sincronizavel tem uma coluna "ID" inteira (mesma premissa do app
/// Xamarin de referencia, que usa ID como cursor de paginacao).
/// </summary>
public class LocalSchemaManager
{
	private readonly DatabaseService _databaseService;
	private readonly HashSet<string> _tabelasJaVerificadas = new(StringComparer.OrdinalIgnoreCase);

	public LocalSchemaManager(DatabaseService databaseService)
	{
		_databaseService = databaseService;
	}

	public static string NomeTabelaStaging(string nomeTabelaCliente) => $"SYNC_{nomeTabelaCliente}";

	/// <summary>
	/// Garante que a tabela real e sua tabela de staging existam, com as colunas informadas.
	/// Idempotente dentro do processo (so recria a definicao na primeira vez que ve essa tabela).
	/// </summary>
	public async Task GarantirTabelasAsync(string nomeTabelaCliente, IReadOnlyList<TableColumnInfo> colunas)
	{
		if (_tabelasJaVerificadas.Contains(nomeTabelaCliente))
			return;

		if (colunas.Count == 0)
		{
			throw new SyncException(
				$"Servidor nao informou colunas (tableinfo) para a tabela '{nomeTabelaCliente}' - " +
				"nao e possivel criar o schema local sem isso.");
		}

		var definicaoColunas = MontarDefinicaoColunas(colunas);
		var conexao = await _databaseService.ObterConexaoAsync();

		await conexao.ExecuteAsync($"CREATE TABLE IF NOT EXISTS {nomeTabelaCliente} ({definicaoColunas});");
		await conexao.ExecuteAsync($"CREATE TABLE IF NOT EXISTS {NomeTabelaStaging(nomeTabelaCliente)} ({definicaoColunas});");

		_tabelasJaVerificadas.Add(nomeTabelaCliente);
	}

	public async Task LimparStagingAsync(string nomeTabelaCliente)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		await conexao.ExecuteAsync($"DELETE FROM {NomeTabelaStaging(nomeTabelaCliente)};");
	}

	/// <summary>
	/// Grava um bloco inteiro na tabela de staging dentro de uma unica transacao (o app Xamarin
	/// de referencia grava uma linha por vez sem transacao explicita por bloco - agrupar assim
	/// e bem mais rapido no SQLite, alem de manter o bloco inteiro atomico).
	/// </summary>
	public async Task InserirNoStagingAsync(string nomeTabelaCliente, IReadOnlyList<Dictionary<string, string?>> linhas, IReadOnlyList<TableColumnInfo> colunas)
	{
		if (linhas.Count == 0)
			return;

		var nomeTabelaStaging = NomeTabelaStaging(nomeTabelaCliente);
		var nomesColunas = colunas.Select(c => c.ColumnName).ToList();
		var tipoPorColuna = colunas.ToDictionary(c => c.ColumnName, c => c.DataType, StringComparer.OrdinalIgnoreCase);

		var listaColunasSql = string.Join(", ", nomesColunas.Select(c => $"[{c}]"));
		var placeholders = string.Join(", ", nomesColunas.Select(_ => "?"));
		var sql = $"INSERT OR REPLACE INTO {nomeTabelaStaging} ({listaColunasSql}) VALUES ({placeholders});";

		var conexao = await _databaseService.ObterConexaoAsync();

		await conexao.RunInTransactionAsync(connection =>
		{
			foreach (var linha in linhas)
			{
				var valores = nomesColunas
					.Select(nomeColuna => ConverterValor(
						linha.TryGetValue(nomeColuna, out var valorBruto) ? valorBruto : null,
						tipoPorColuna.TryGetValue(nomeColuna, out var tipo) ? tipo : "System.String"))
					.ToArray();

				connection.Execute(sql, valores);
			}
		});
	}

	/// <summary>
	/// Promove todas as tabelas de staging listadas para as tabelas reais, numa unica
	/// transacao (tudo-ou-nada). So deve ser chamado depois que TODAS as tabelas da
	/// sincronizacao terminaram sem erro - e o mesmo criterio "seguro por padrao" do
	/// app Xamarin de referencia.
	/// </summary>
	public async Task PromoverTodasAsync(IEnumerable<string> nomesTabelasCliente)
	{
		var lista = nomesTabelasCliente.ToList();
		if (lista.Count == 0)
			return;

		var conexao = await _databaseService.ObterConexaoAsync();

		await conexao.RunInTransactionAsync(connection =>
		{
			foreach (var nomeTabelaCliente in lista)
			{
				connection.Execute($"INSERT OR REPLACE INTO {nomeTabelaCliente} SELECT * FROM {NomeTabelaStaging(nomeTabelaCliente)};");
			}
		});
	}

	private static string MontarDefinicaoColunas(IReadOnlyList<TableColumnInfo> colunas)
	{
		var sb = new StringBuilder();

		foreach (var coluna in colunas)
		{
			if (sb.Length > 0)
				sb.Append(", ");

			var tipoSqlite = MapearTipoSqlite(coluna.DataType);
			var ehChavePrimaria = string.Equals(coluna.ColumnName, "ID", StringComparison.OrdinalIgnoreCase);

			sb.Append($"[{coluna.ColumnName}] {tipoSqlite}");
			if (ehChavePrimaria)
				sb.Append(" PRIMARY KEY");
		}

		return sb.ToString();
	}

	/// <summary>
	/// Mapeia o "System.X" que o servidor manda para o tipo de armazenamento do SQLite.
	/// O SQLite e dinamicamente tipado (type affinity) - isso e mais uma dica do que uma
	/// restricao rigida, mas ajuda em comparacoes e ordenacao corretas.
	/// </summary>
	private static string MapearTipoSqlite(string dataType) => dataType switch
	{
		"System.Int16" or "System.Int32" or "System.Int64" or "System.Boolean" => "INTEGER",
		"System.Decimal" or "System.Double" or "System.Single" or "System.Float" => "REAL",
		_ => "TEXT",
	};

	private static object? ConverterValor(string? valorBruto, string dataType)
	{
		if (valorBruto is null)
			return null;

		try
		{
			return dataType switch
			{
				"System.Int16" or "System.Int32" => int.Parse(valorBruto, CultureInfo.InvariantCulture),
				"System.Int64" => long.Parse(valorBruto, CultureInfo.InvariantCulture),
				"System.Boolean" => valorBruto is "1" or "true" or "True",
				"System.Decimal" => decimal.Parse(valorBruto.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture),
				"System.Double" or "System.Single" or "System.Float" => double.Parse(valorBruto.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture),
				"System.DateTime" => DateTime.Parse(valorBruto, CultureInfo.InvariantCulture).ToString("yyyy-MM-ddTHH:mm:ss"),
				_ => valorBruto,
			};
		}
		catch (FormatException)
		{
			// Valor nao bate com o tipo declarado pelo servidor - guarda como texto em vez
			// de derrubar o bloco inteiro por causa de um unico campo malformado.
			return valorBruto;
		}
	}
}
