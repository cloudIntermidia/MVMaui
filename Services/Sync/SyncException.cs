namespace MVMaui.Services.Sync;

/// <summary>
/// Erro explicito de sincronizacao. No app Xamarin de referencia, o HttpManager engolia
/// excecoes de rede e retornava null silenciosamente - essa foi a causa raiz identificada
/// do "furo" de blocos (uma tabela parava de baixar no meio e nada acusava erro). Aqui a
/// regra e o oposto: qualquer falha, de rede ou de validacao, sempre vira uma SyncException.
/// Nunca um retorno nulo silencioso.
/// </summary>
public class SyncException : Exception
{
	public SyncException(string message) : base(message)
	{
	}

	public SyncException(string message, Exception innerException) : base(message, innerException)
	{
	}
}
