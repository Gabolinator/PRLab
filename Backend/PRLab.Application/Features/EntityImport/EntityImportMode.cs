namespace PRLab.Application.Features.EntityImport;

public enum EntityImportMode { RespectDocumentOperations, CreateOrUpdate, FullReseed }

public enum ImportItemStatus
{
    Create, Update, Unchanged, Ignored, Invalid, Conflict, NotSelected, NotExecuted, OutcomeUnknown
}

