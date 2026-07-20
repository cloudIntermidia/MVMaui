namespace MVMaui.Services.Sync;

/// <summary>Snapshot de progresso reportado durante a sincronizacao, para a UI se atualizar.</summary>
public record SyncProgress(string Tabela, int BlocoAtual, int BlocosTotal, int LinhasBaixadas, int LinhasEsperadas);
