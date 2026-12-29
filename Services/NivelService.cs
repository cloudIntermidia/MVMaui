using PegadaMVM.Data;
using PegadaMVM.Data.Queries;
using PegadaMVM.Idiomas;
using PegadaMVM.Models;

namespace PegadaMVM.Services;

/// <summary>
/// Filtros do Catalogo: a configuracao dos niveis (TBT_NIVEL) e as opcoes de cada um
/// (TBT_NIVEL_ATRIBUTO), traduzidas. Porte de NivelRepository.GetConfiguracaoNivel/GetNivel.
/// </summary>
public class NivelService
{
	private const string NivelColecao = "8";

	/// <summary>Colecao, Tipo Catalogo, Cabedal, Forro e Solado mostram tambem opcoes sem produto, como no PegadaIOS.</summary>
	private static readonly string[] NiveisComTodasAsOpcoes = [NivelColecao, "9", "10", "11", "12"];

	/// <summary>Titulos fixos do app, que valem no lugar do cadastrado (CatalogoPageViewModel.LoadConfiguracaoNivel).</summary>
	private static readonly Dictionary<string, string> ChaveTitulo = new()
	{
		["1"] = "CatalogoFiltroGenero",
		["2"] = "CatalogoFiltroPublico",
		["7"] = "CatalogoFiltroFabrica",
		["8"] = "CatalogoFiltroColecao",
		["9"] = "CatalogoLblTipoCatalogo",
		["10"] = "CatalogoFiltroCabedal",
		["11"] = "CatalogoFiltroForro",
		["12"] = "CatalogoFiltroSolado",
	};

	private readonly DatabaseService _databaseService;

	public NivelService(DatabaseService databaseService)
	{
		_databaseService = databaseService;
	}

	/// <summary>Niveis do filtro na ordem configurada (TBT_NIVEL.Ordem).</summary>
	public async Task<List<NivelConfig>> GetConfiguracaoNivelAsync(string? codMarca)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var (sql, parametros) = ManagerQuery.MakeSql("NIV_CONFIGURACAO_GET", "Query", new { CodIdioma = Traducao.Instancia.Idioma, CodMarca = codMarca });
		var niveis = await conexao.QueryAsync<NivelConfig>(sql, parametros);

		foreach (var nivel in niveis)
		{
			if (ChaveTitulo.TryGetValue(nivel.CodNivel, out var chave))
				nivel.Titulo = Traducao.Instancia[chave];
		}

		return niveis;
	}

	/// <summary>Opcoes de um nivel. Com selecao nos niveis anteriores, so as que tem produto na combinacao.</summary>
	public async Task<List<NivelAtributo>> GetNivelAsync(string codNivel, IEnumerable<NivelAtributo> selecionadosAnteriores)
	{
		var conexao = await _databaseService.ObterConexaoAsync();
		var idioma = Traducao.Instancia.Idioma;
		var parametros = new Dictionary<string, object?> { ["CodNivel"] = codNivel, ["CodIdioma"] = idioma };
		var todasAsOpcoes = NiveisComTodasAsOpcoes.Contains(codNivel);
		var colunaProduto = todasAsOpcoes ? "PLC.CodProduto" : "P.CodProduto";

		var cascata = string.Concat(selecionadosAnteriores
			.GroupBy(f => f.CodNivel)
			.Select(nivel => $" AND EXISTS (SELECT 1 FROM TBT_NIVEL_PRODUTO NPC WHERE NPC.CodProduto = {colunaProduto} AND NPC.IndAtivo = 1"
				+ $" AND {FiltroNivelSql.Condicao(nivel.Key, nivel.Select(f => f.CodAtributo), parametros, "NPC")})"));

		if (todasAsOpcoes && cascata.Length > 0)
		{
			cascata = "AND EXISTS (SELECT 1 FROM TBT_NIVEL_PRODUTO PLC INNER JOIN TBT_PRODUTO PC ON PC.CodProduto = PLC.CodProduto"
				+ $" WHERE PLC.CodNivel = PNA.CodNivel AND PLC.CodAtributo = PNA.CodAtributo AND PLC.IndAtivo = 1{cascata})";
		}

		var fragmentos = new Dictionary<string, string>
		{
			["Cascata"] = cascata,
			["Ordem"] = codNivel != NivelColecao ? "PNA.Descricao"
				: idioma == Traducao.IdiomaPadrao ? "CAST(PNA.CodAtributo AS INTEGER) DESC"
				: "CAST(IFNULL(NI.Descricao, PNA.Descricao) AS INTEGER) DESC",
		};

		var (sql, valores) = ManagerQuery.MakeSql(todasAsOpcoes ? "NIV_ATRIBUTOS_TODOS_GET" : "NIV_ATRIBUTOS_GET", "Query", parametros, fragmentos);
		return await conexao.QueryAsync<NivelAtributo>(sql, valores);
	}
}
