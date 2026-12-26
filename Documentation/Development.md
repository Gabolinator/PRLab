# PRLab development

Run the following commands from the repository root. The Backend, Management, and Tools solutions can be opened and built independently. For local PostgreSQL access, set the connection string with the existing configuration or override it with the `ConnectionStrings__PRLabDb` environment variable.

## Backend API

~~~sh
dotnet run --project Backend/PRLab.API --launch-profile https
~~~

The existing Development profile exposes Swagger at [https://localhost:7024/swagger/index.html](https://localhost:7024/swagger/index.html). API startup applies migrations and initializes development data, so use a development database you intend to modify.

See the [API route guide](API.md) for the management URLs and consumer Equipment contract.

API builds also regenerate the shared clients. The [API client guide](ApiClient.md) covers the opt-out property, manual regeneration, and dependency injection.

### General entity import and export

Management supports version 1 `prlab-import` documents for Equipment, MovementCategory, Muscle, Movement, Exercise and Workout. Each document declares a single entity type and contains typed entity data. Legacy array-only JSON files are unsupported. Management exports use `.import.json`. Repository initialization files retain `.seed.json` and use the same versioned document format.

```json
{
  "format": "prlab-import",
  "version": 1,
  "entityType": "Equipment",
  "defaults": {
    "operation": "Create",
    "creation": { "origin": "Imported", "visibilityScope": "Private" }
  },
  "items": [
    { "data": { "name": "Example equipment" } }
  ]
}
```

Each entry may specify `source` metadata (original ID, origin, owner ID and visibility), an `operation`, `creation` preferences, `updateTargetId` and `updateVisibility`. Batch defaults apply when entry preferences are omitted. Source IDs and owners describe the exported entity. Management creates destination identities and resolves destination owners against existing users. General owned entities default to Imported origin, current administrator ownership and private visibility. Existing owners and origins are preserved during updates. Explicit visibility changes use the corresponding domain operation. Muscles remain BuiltIn without configurable ownership or visibility.

Operations are Create, Update, CreateIfMissing, CreateOrUpdate and Ignore. Update requires an explicit destination target. General Workout imports never match an existing workout by name, and identical workout names are valid. Other entity types retain their unique normalized-name matching for CreateIfMissing and CreateOrUpdate. Source IDs are not implicit update targets. Management can override document operations with CreateOrUpdate or FullReseed. FullReseed ignores applicable supplied structural and reference IDs; it retains explicit destination targeting.

Preview prepares independent aggregates and displays resolved content, effective policies, warnings and errors. Selected entry identifiers bind confirmation to server-calculated content, dependency references, targets and validation results. Execution repeats preparation inside a serializable transaction and rejects changed confirmations before saving. Typed import documents can also be submitted directly to interactive importers.

Top-level references support existing destination IDs and portable names. Conflicting ID/name combinations and ambiguous matches are rejected. Exercise-step overrides are scoped by their parent exercise and step sequence. Movement execution position references can include a portable position name key scoped to the resolved movement. Portable ID-based load references carry the referenced entity name key and resolve within the appropriate destination catalog.

#### Movement and Exercise dependencies

MovementCategory, Equipment and Muscle dependencies must already exist. Movement variant parents may also be valid new movements selected in the same batch. Preview and execution validate the proposed graph and cycles. An omitted variant parent clears the parent on updates. Empty allowed load targets and omitted technique retain their existing update semantics.

Exercise dependencies must already exist. Updates preserve matching persisted steps and enforce the existing workout-override guards. Omitted or null equipment and assistance collections preserve their values; empty collections clear them. Omitted execution details, load and rest prescriptions retain their existing clearing semantics.

#### Workout hierarchy and provenance

Workout dependencies must already exist. General creation regenerates source structural identifiers. Explicit updates preserve matching assignments, blocks, segments and steps by valid persisted identifiers or existing sequence rules. Foreign nested identities are conflicts. FullReseed reconstructs nested identities using the existing sequence rules.

Changed shared blocks are cloned with their original ownership and visibility; unchanged shared blocks remain shared. New inline blocks inherit their workout's ownership and visibility. Omitted or null equipment, execution and assistance override collections preserve matching overrides; empty collections clear them. Structural comparisons retain ordering and treat decimal scale differences as equivalent.

Imported workouts without source provenance receive server-generated JSON import provenance. Existing source provenance is carried through export and reimport, while audit information records the actual importing administrator. JSON load reference names and execution position names enable portable resolution when destination IDs differ.

### Application request handling

Equipment Management is the reference feature for the mediator pattern. `PRLab.Application` pins [MediatR 12.5.0](https://www.nuget.org/packages/MediatR/12.5.0), which supports .NET 9 and uses the [Apache 2.0 license](https://github.com/LuckyPennySoftware/MediatR/blob/v12.5.0/LICENSE). Version 13 introduced a [different licensing model and license key](https://github.com/LuckyPennySoftware/MediatR/releases/tag/v13.0.0). Review licensing and compatibility before upgrading.

- Register request handlers through `AddPRLabApplication` in the composition root. Use `ISender` in dispatch-only API controllers.
- Place explicit command and query records in `PRLab.Application/Features/{Entity}`. Group related typed handlers in a feature-specific class when their dependencies and responsibilities are cohesive. Split complex use cases when needed.
- Use domain identifiers and domain input models where appropriate. Apply Mapperly at the API boundary to map request DTOs to commands and responses to DTOs.
- Resolve the current user, check use-case preconditions, coordinate repositories and invoke domain behavior inside application handlers. Keep transport validation, HTTP status codes, API DTOs and response mapping in `PRLab.API`.
- Use the existing `Result<T>` with an `ApplicationError` for expected typed failures, including field validation. Let unexpected exceptions reach centralized exception handling. Translate errors through the API-layer `APIResultValidation` helper and the existing ProblemDetails conventions.
- Preserve existing access policies during migrations. Equipment creation requires a resolved current user; updates currently permit a missing user and use the domain's system audit identity. The handler resolves the audit user itself.
- Add unit tests for handler orchestration and authorization, and integration tests for route and response compatibility. Keep pipeline behaviors focused on immediate needs.

Movement Management follows the same mediator conventions for aggregate CRUD, execution positions and default execution positions. The Movement request handlers resolve and validate entity relationships, enforce mutation permissions and persist domain changes. The controller maps transport DTOs to the corresponding requests and application results to HTTP responses.

Exercise Management uses typed requests for list, detail, by-movement lookup, creation, update and deletion. Its handlers validate referenced movements and load references, coordinate persistence and preserve the ordinary update audit policy. Exercise step replacements require at least one step and can change a retained step's movement. Repository validation protects workout overrides and deletion dependencies.

Workout Management follows the same MediatR pattern for CRUD, current-user listing and block assignments. All mutations of an existing workout require the owner or an administrator. Nested updates preserve identifiers, validate exercise and load references, and clone shared blocks before changing their content. The repository persists the ordered aggregate transactionally to protect the unique sequence indexes.

Further features can migrate incrementally while their existing controllers coexist with the Equipment mediator implementation.

### Entity visibility management

- Dispatch `ChangeEntityVisibilityCommand` through `ISender` from the dedicated Management visibility controller. Its handler delegates cross-entity dispatch and authorization to `IEntityVisibilityService`.
- Initial visibility belongs to entity Create DTOs. Subsequent changes use the dedicated visibility endpoint independently of regular Update DTOs.
- Resolve the current user and enforce owner or administrator authorization before mutation. Validate the visibility scope through existing domain policies. Domain aggregate methods enforce invariants and update audit data only on meaningful changes. Sharing grants remain an open domain concern.
- Explicitly support Equipment, Movement, MovementCategory, Exercise and Workout through their typed repositories and existing `IVisibilityScoped` and `IOwnedData` contracts. To add a future entity, confirm its authorization and domain invariants, add explicit typed repository dispatch to the shared service, and cover persistence and access-control behaviour through tests.

## Management entity forms

Equipment Create and Edit are the reference implementation for Management entity forms.

Movement Category uses the same generic form lifecycle for validation, confirmation, submission correlation, cancellation and reset. Its entity-specific form handles the base category, name, description and initial visibility. The list and details pages use the generated Management client through Fluxor effects, with separate deletion and visibility operation state.

Muscle uses that lifecycle for name, Latin name, body section, description, function-role assignments and optional antagonists. Antagonist selection uses the existing muscle list from Fluxor with name, Latin name and alias search. Selected antagonists are copied into the editable form and restored on reset. Function and antagonist edits are submitted with the ordinary update as collection replacements, including empty arrays to clear the selections. Aliases and antagonists are displayed on the details page, and the existing separate antagonist API operations remain available. Muscle deletion requires administrator authorization and checks movement and antagonist dependencies.

- Confirm valid entity updates and entity deletions through the reusable confirmation dialog before dispatching a mutation. Keep cancellation and dismissal free of side effects, preserve edits on cancellation, and use destructive confirmation styling for deletion. Creation requires no confirmation.
- Equipment deletion uses a dedicated MediatR command and audited soft deletion. The owner or administrator can delete equipment when dependent references permit it.

- Use `PRLabEntityForm` in `Components/Common` for shared EditForm validation, submission, cancellation, reset, progress and error presentation.
- Put entity-specific Razor fields in `Components/Forms/{Entity}` and mutable presentation models in `Models/Forms/{Entity}`. Share the entity form between Create and Edit pages.
- Preserve an independent original model snapshot and create a separate working copy with its own EditContext. Never bind form inputs to Fluxor-owned DTOs. Reset recreates the working copy and EditContext.
- Keep API calls, DTO mapping, navigation and persistence outside reusable form components. Dispatch actions from the pages and perform API requests in Fluxor effects using the generated client.
- Use separate `LoadingState` instances with request identifiers for list retrieval, detail retrieval and submission. Handle only the originating form's completion; synchronize cached list data after successful mutations.
- Reuse centralized Management routes, page metadata and labels. Preserve entered values on failed submissions and display field-specific API validation messages through EditContext.
- Follow the actual API mutation contracts when choosing editable fields. Equipment aliases are editable in both forms. Edit visibility remains display-only. Description requests use the API default language, and equipment with no existing description can be updated without adding one.
- Use `PRLabVisibilitySelector` for initial visibility and dedicated visibility interactions. Keep the selector independent of API execution and Fluxor. The Equipment grid uses a per-entity `LoadingState` with request correlation, preserves the confirmed value during updates and failures, and synchronizes cached list and details on success.
- Add regression tests for model mapping, form interactions, state transitions and navigation. Use deterministic API test doubles.

### Frontend mapping

- Prefer Mapperly for mappings between generated API DTOs, form models, presentation models and mutation requests. Place dedicated mapping classes in `Mappers`.
- Generate straightforward property assignments and use explicit custom methods for normalization, nested transformations, and special transport semantics.
- Keep mapping out of Razor components and Fluxor effects where practical. Preserve independent copies of mutable collections when creating editable models, explicitly account for unsupported fields, and add regression tests for meaningful mapping behaviour. `EquipmentFormMapper` is the reference implementation.
- For optional collection replacement, preserve omitted or null values, send an empty array to explicitly clear values, and send a non-empty array to replace them. Form mappings should send independent collection snapshots and keep empty arrays intact.

### Frontend API error handling

- Interpret generated Management API client exceptions through `ApiErrorHandler`. Use `ApiErrorContext` for operation-specific wording and `ManagementLabels.Messages` for shared defaults.
- Carry the immutable `ApiErrorResult` in each concrete API-related Fluxor failure action together with its request identifier. Keep list, details and submission actions distinct, and define concrete success actions for their specific state transitions.
- For HTTP 400 and 422, preserve the original structured validation keys and messages from validation payloads. Use a non-blank typed validation detail when supplied, followed by the operation-specific validation message and the centralized default. Ignore payloads declaring a non-validation status.
- For other statuses, use the configured operation-specific status message or centralized HTTP status default. Unknown statuses, server failures and unexpected exceptions use the operation failure message or general fallback. Keep exception messages, raw bodies and server diagnostics in technical logs. A duplicate-name conflict message is appropriate only when the API operation defines that conflict.
- Effects execute API requests, manage cancellation, log technical exceptions and dispatch concrete actions. They delegate HTTP interpretation and validation extraction to the handler. Expected cancellation produces no user-facing failure action.
- Reducers correlate request identifiers and update the corresponding `LoadingState` and relevant immutable validation collections. Pages continue presenting general errors through `LoadingState` and field errors through `EditContext` and `ValidationMessageStore`.
- Add regression tests for new status handling, operation contexts, failure actions, state transitions and caller-visible validation behaviour. Equipment is the reference implementation.

### Equipment roadmap

- [x] Equipment alias creation and replacement through the API and Management forms.
- [x] Shared entity visibility modification endpoint.
- [x] Equipment visibility editing.
- [x] Equipment deletion.
- [x] Equipment seed JSON file export.

## Movement Category seed JSON import limitations

Seed JSON export for Movement Category currently leaves `Origin` at its default `BuiltIn` value and `OwnerUserId` at `null`. The JSON therefore cannot faithfully round-trip ownership or origin for user-created, imported, or coach-created categories. Depending on visibility and fixed-ID settings, importing such an export into another catalog may fail validation or create a built-in category. Updates to matching existing categories retain their existing origin, ownership, and visibility.

The existing factory accepts supplied fixed IDs only for built-in categories when IDs are respected. Full reseed ignores supplied top-level IDs and uses the existing ownership and visibility validation. Built-in category exports remain compatible with the seed pipeline. Exported entries use `Ignore` by default. Select Force create or update to apply an exported record. These limitations remain pending the dedicated seed identity and ownership review.

## PRTool

Run PRTool without arguments to display usage. Import without the persist option to preview an import. Preview still reads the database for catalogs. Imports with `--persist` also check for duplicates before saving. Relative workout input paths and explicit export output paths are relative to the shell's working directory.

~~~sh
dotnet run --project Tools/PRLab.Tools --
dotnet run --project Tools/PRLab.Tools -- import-workout "./workout.xlsx" --profile crossfit-coach
dotnet run --project Tools/PRLab.Tools -- show-workout 00000000-0000-0000-0000-000000000001
dotnet run --project Tools/PRLab.Tools -- export-seed equipment "./equipment-export.json"
~~~

Replace the example GUID with an existing workout ID. To save a previewed import, rerun the import with `--persist`. To seed equipment in a development database, use `dotnet run --project Tools/PRLab.Tools -- seed equipment`.

The versioned seed JSON files live in `Backend/PRLab.Infrastructure/DB/Seeding/Data`. The Development settings use that directory for seeding and default seed exports. The application first checks a relative directory from the working directory, then searches upward from the executable directory for it. Set `Seeding__SeedFileDirectory` to an absolute directory when running from a deployment outside the checkout.

The JSON import profiles live in `Backend/PRLab.Infrastructure/WorkoutImport/Profiles`. PRTool copies them to `WorkoutImport/Profiles` alongside its executable, where the profile provider resolves them independently of the shell working directory. `--profile crossfit-coach` selects `crossfit-coach.json`.

## EF Core migrations

Use the `dotnet-ef` tool with `PRLab.Infrastructure` as the migrations project and `PRLab.API` as the startup project. The first three commands inspect the context, discover migrations without connecting to PostgreSQL, and compare the model to the checked-in snapshot, respectively.

~~~sh
dotnet ef dbcontext info --project Backend/PRLab.Infrastructure --startup-project Backend/PRLab.API --context PRLabPgDBContext -- --environment Development
dotnet ef migrations list --no-connect --project Backend/PRLab.Infrastructure --startup-project Backend/PRLab.API --context PRLabPgDBContext -- --environment Development
dotnet ef migrations has-pending-model-changes --project Backend/PRLab.Infrastructure --startup-project Backend/PRLab.API --context PRLabPgDBContext -- --environment Development
~~~

When intentionally preparing a schema change, replace `MigrationName` and run the first command below. The output directory is relative to `PRLab.Infrastructure`. Run the second command only when you intend to apply migrations to the configured database.

~~~sh
dotnet ef migrations add MigrationName --output-dir DB/Migrations --project Backend/PRLab.Infrastructure --startup-project Backend/PRLab.API --context PRLabPgDBContext -- --environment Development
dotnet ef database update --project Backend/PRLab.Infrastructure --startup-project Backend/PRLab.API --context PRLabPgDBContext -- --environment Development
~~~
