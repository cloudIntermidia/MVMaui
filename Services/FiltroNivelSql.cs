namespace PegadaMVM.Services;

/// <summary>Condicao "produto tem uma destas opcoes no nivel", usada na consulta e na cascata dos filtros.</summary>
public static class FiltroNivelSql
{
	/// <summary>
	/// As opcoes vao num IN so, com parametros: um SELECT por opcao passava do limite do SQLite com
	/// mais de 500 marcadas (nivel Linha).
	/// </summary>
	public static string Condicao(string codNivel, IEnumerable<string> atributos, Dictionary<string, object?> parametros, string alias = "")
	{
		var prefixo = alias.Length == 0 ? string.Empty : alias + ".";
		var nomes = atributos.Distinct().Select(atributo => Adicionar(atributo, parametros)).ToList();
		return $"{prefixo}CodNivel = {Adicionar(codNivel, parametros)} AND {prefixo}CodAtributo IN ({string.Join(",", nomes)})";
	}

	private static string Adicionar(string valor, Dictionary<string, object?> parametros)
	{
		var nome = $"Filtro{parametros.Count}";
		parametros[nome] = valor;
		return "@" + nome;
	}
}
