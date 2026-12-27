# Management and consumer API

PRLab serves both surfaces from the same API project. Management controllers use `/api/management/{resource}`. Consumer controllers use `/api/{resource}`. The `/healthz` and Swagger routes keep their existing locations.

## Management route changes

The prefixes below replace the old URLs. HTTP methods, subpaths, route parameters, and request and response fields carry over.

| Previous prefix | Management prefix |
| --- | --- |
| `/admin/users` | `/api/management/users` |
| `/users/me` | `/api/management/users/me` |
| `/descriptions` | `/api/management/descriptions` |
| `/equipments` | `/api/management/equipment` |
| `/exercises` | `/api/management/exercises` |
| `/movement-categories` | `/api/management/movement-categories` |
| `/movements` | `/api/management/movements` |
| `/muscles` | `/api/management/muscles` |
| `/seed-history` | `/api/management/seed-history` |
| `/workouts` | `/api/management/workouts` |

For example, `GET /exercises/by-movement/{movementId}` becomes `GET /api/management/exercises/by-movement/{movementId}`. The movement execution-position, muscle antagonist, and workout block subpaths move under their respective management prefixes. Equipment management continues to provide list, detail, create, and update operations.

### Equipment aliases

`POST /api/management/equipment` accepts an optional `aliases` array of strings. Missing, null, and empty arrays create an equipment with no aliases. For example, `{"name":"Kettlebell","aliases":["KB","Kettle bell"]}` creates both aliases.

On `PUT /api/management/equipment/{id}`, `aliases` follows the optional collection convention. Name and description can also be omitted for an alias-only update.

| PUT aliases value | Effect |
| --- | --- |
| Omitted or `null` | Preserve existing aliases |
| `[]` | Clear the alias collection |
| `["KB","Cast iron kettlebell"]` | Replace the collection |

Aliases are trimmed, limited to 256 characters, and compared by the domain's normalized name key (case-insensitive, ignoring spacing, hyphens and underscores). Duplicate keys and empty normalized values return field-specific validation errors. Existing links with matching normalized keys retain their display value. Unchanged alias sets leave audit information intact when the other fields are also unchanged.

Equipment GET responses expose the current aliases. The existing shared alias table and owner links support additions and removals, including clearing the collection. Removing an alias detaches its Equipment relation, preserving any shared references.

### Equipment deletion

`DELETE /api/management/equipment/{id}` performs an audited soft deletion through the Equipment MediatR command. A successful deletion returns 204 and removes the equipment from subsequent active list and detail queries. The current owner or an administrator must authorize the operation. Equipment referenced by movements, exercise configurations or workout overrides returns 409. Invalid identifiers return 400, a missing current user returns 401, and inaccessible or missing equipment returns 404. Public equipment the caller cannot manage returns 403.

### Entity visibility

`PUT /api/management/visibility/{entityType}/{id}` sets the visibility of a supported entity. For example, send `{"visibilityScope":"Public"}` to `/api/management/visibility/equipment/{id}`. The required body accepts the existing `Private`, `Public` and `Shared` enum names. The supported entity types are Equipment, Movement, MovementCategory, Exercise and Workout.

The endpoint returns `204 No Content` for both a change and an idempotent request. Actual changes update the audit information. Ownership and other entity properties are preserved. Initial visibility remains part of creation requests. Subsequent visibility changes use this endpoint independently of ordinary updates.

The server resolves the authenticated or development user and applies the existing owner or administrator management rule and the aggregate's visibility policy. Built-in data must remain public. Missing or inaccessible entities return 404, publicly visible entities that the caller cannot manage return 403, and a missing current user returns 401. Invalid identifiers, scopes, unsupported entity types and disallowed transitions return 400. Shared access grants remain unimplemented.

The Management OpenAPI operation is `ManagementVisibility_SetVisibility`, exposed through the generated `IManagementVisibilityClient.SetVisibilityAsync`.

### Movement management

Movement list and detail requests, creation, updates, deletion, execution-position operations and default-position operations dispatch typed MediatR requests. A successful `DELETE /api/management/movements/{id}` returns 204 and performs an audited soft deletion. The owner or an administrator may delete an unreferenced movement. References from exercise steps or variants return 409.

Movement responses include primary, secondary and stabilizer muscles, variants, aliases and allowed work and load target types. Movement creation accepts aliases and allowed load target types. For updates, omission or null preserves optional collections, an empty array clears them and a non-empty array replaces them. Explicit null clears the technique or primary pattern. Visibility changes continue through the shared visibility endpoint.

Execution positions retain their individual create, update and delete routes. Default positions reference positions on the owning movement and must support the specified execution intent.

### Exercise management

The list, detail, by-movement, create, update and delete Exercise routes dispatch typed MediatR requests. The existing `steps` property on creation and `blocks` property on update and read responses are retained. An Exercise must have at least one step. Omitting `blocks` or providing null on update preserves existing steps. A supplied empty array returns 400. A replacement list can reorder steps, change the movement of a retained step ID or add and remove steps. Existing execution positions and workout overrides must remain valid for the resulting movement and step identities.

Creation and updates accept aliases. Omission or null on update preserves aliases. An empty array clears them. Optional step equipment and assistance collections use the same convention. Omitting `executionDetails` retains the existing instructions, while explicitly sending null clears them. Step responses and requests also carry the work target scope, rest policy and range, and load-reference and reference-rep-max values supported by the domain. Rest requests containing only `seconds` continue to represent fixed rest.

The load-target types now support these additional prescriptions.

| Type | Accepted value and unit |
| --- | --- |
| `ResistanceBand` | Positive value with `Level`, `Kilogram` or `Pound` |
| `MachineSetting` | Non-negative whole number with `Level` |
| `RateOfPerceivedExertion` | Unitless 0–10 inclusive, including fractional values |
| `RepsInReserve` | Unitless non-negative whole number |
| `PercentageOfOneRepMax` | Positive percent up to 100, `Percent` unit, optional load reference, and `referenceRepMax` fixed at 1 (defaulted when omitted) |

Existing `RepMax` RM and percentage prescriptions continue to work. Only rep-max load targets support named, exercise or movement load references.

`DELETE /api/management/exercises/{id}` returns 204 after audited soft deletion. The owner or an administrator can delete an unreferenced Exercise. References from workouts or load references in other exercises return 409. Ordinary updates retain the existing current-user and system-audit identity policy. Visibility changes continue through the dedicated visibility endpoint.

### Movement category management

The Management movement category collection supports list, detail, name lookup, create, update and delete through MediatR. The existing `language` and `baseCategory` query parameters continue to work. Creation accepts the base category and required initial visibility. Ordinary updates accept the name, base movement category and description. Subsequent visibility modifications use the shared visibility endpoint.

`DELETE /api/management/movement-categories/{id}` returns 204 after an audited soft deletion. The current owner or an administrator can delete a category. A category referenced by a movement returns 409; inaccessible or absent records return 404, public records the caller cannot manage return 403, and a missing current user returns 401.

### Muscle management

The Muscle Management routes use MediatR for list, detail, function search, create, update, antagonist operations and deletion. The existing function-search Any/All and role filters remain available. Creation persists the supplied function-role assignments. On ordinary update, omitting `functions` or supplying null preserves the assignments, an empty array clears them, and a non-empty array replaces them. Duplicate functions or invalid roles return 400. Muscle names have a maximum of 150 characters to match persistence.

Muscle creation and ordinary update also accept `antagonistIds`. On update, omission or null preserves existing antagonist relationships, an empty array clears all relationships, and a non-empty array replaces the selection in the same save as the other muscle properties. Empty identifiers, missing muscles and self-references return field-level validation errors.

`DELETE /api/management/muscles/{id}` performs audited soft deletion and returns 204. Muscles are built-in public entities, so deletion requires an administrator. References from movements or antagonist relationships return 409.

### Workout management

The Workout Management controller dispatches list, details, mine, create, update, deletion and block assignment requests through MediatR. Creating a workout requires an authenticated user. Updating, adding or removing blocks, reordering and deleting require an authenticated owner or administrator. A public workout owned by another user returns 403; inaccessible workouts return 404. The dedicated visibility endpoint continues to manage Workout visibility.

- A block assignment in POST or the add-block endpoint accepts an inline block or an existing workout block ID. An omitted assignment sequence appends the block for the add-block endpoint.
- PUT accepts the complete nested structure. Omitted or null collections preserve existing assignments, segments, steps and prescription override collections. Empty arrays clear the corresponding collections. Non-empty arrays replace them, ordered by sequence. Supply positive, unique sequence values and retain existing identifiers when editing nested elements. New elements omit their IDs.
- Reusable blocks are cloned when their content is changed through a workout and the block has other assignments. The edited workout keeps its assignment ID while the cloned block, segments and steps receive new identifiers. Unchanged shared blocks retain their original identifiers.
- Exercise, rest and instruction steps may change type or referenced exercise while retaining their step ID. Their prescription, rest and notes must satisfy the selected step kind. Step, segment and block prescriptions use the existing domain value objects.
- Omitted description or estimated duration preserves the existing value. Explicit null clears the default-language description or estimated duration. The generated client provides ClearDescription and ClearEstimatedDuration methods. Import provenance remains read-only.
- DELETE performs audited soft deletion, preserves reusable blocks and existing references, and returns 204.

## Consumer Equipment

| Method and path | Successful response |
| --- | --- |
| `GET /api/equipment` | Array of `EquipmentSummaryDTO` |
| `GET /api/equipment/{id}` | `EquipmentSummaryDTO` |

The summary exposes `id` and `name`. The consumer list and detail show public, active equipment. A missing, deleted, private, or shared item returns `404` on the detail route. An all-zero GUID returns `400`.

Detailed DTOs and write contracts live under `DTO.Management`. Shared contracts include the Equipment, Movement, MovementCategory, and Muscle summaries, as well as embedded equipment configurations and repetition execution details. The shared measurement-target JSON converter validates numeric, range, pace and qualitative representations. The equipment summary mapper serves both consumer Equipment and equipment options in management Movement responses.

Exercise steps and workout segments expose `measurementTargets`. Workout exercise prescriptions and repeat details expose `measurementOverrides`, identifying a measurement type, aggregation and optional exercise-step scope. A null target on an override explicitly suppresses inheritance. An omitted or null collection preserves existing overrides on update, and an empty collection removes them. Segment targets retain their segment scope. Portable workout import and export identify movement-step overrides by sequence.

## Authorization

Management routes retain their existing access policies. Development resolves a configured user through `DevCurrentUserService`. Authentication middleware and the admin-users authorization attribute are currently disabled. Equipment reads and updates currently lack caller or ownership checks; Equipment creation requires a resolved current user in its application handler. Updates resolve the audit user in the handler and use the domain's system identity when absent. The admin user update uses the existing system-admin identity. The current-user actions continue to derive their target from the current-user service.

Consumer Equipment filters by public visibility and relies on the repository to exclude deleted records. Private and shared equipment stay outside this catalog. The existing access model has no implemented sharing grants for these reads.

## JSON transport

- Property names use camelCase. Entity IDs use UUID strings. Nullable IDs accept JSON null, including IDs embedded in workout prescriptions and equipment configurations.
- JSON enums use their declared names, such as `"Public"` or `"Repetitions"`. Send names in request bodies.
- Dates use ISO 8601 calendar dates, such as `2026-12-17`. Timestamps are returned in UTC, such as `2026-12-17T09:00:00Z`. Offset timestamps are normalized to UTC.
- `TimeSpan` values use ISO 8601 durations, such as `PT5M` or `PT30S`. Numeric fields with units in their names, such as `durationSeconds`, retain those units.
- Response collections use arrays, including empty arrays. For optional collection replacement updates, including Equipment aliases and Exercise step equipment and assistance configurations, omitted or null collections preserve existing values, empty arrays clear them, and non-empty arrays replace them. Exercise step replacements must contain at least one step. Presence-sensitive fields retain their existing behavior. Omitting `executionDetails` or `sideExecution` preserves the existing value and explicitly sending null clears it. Exercise step side execution uses `LateralityExecution` and must be compatible with the movement and work target scope. Single-step workouts inherit the exercise value unless they prescribe an explicit side execution. A workout target scope incompatible with that inherited value requires an explicit compatible side execution. Multi-step exercises retain their component defaults.

UUID objects, numeric JSON enum values, and clock-formatted `TimeSpan` strings from older clients need to be migrated to the formats above.

## Responses and OpenAPI

JSON error responses use `application/problem+json`. Validation and rejected input return `ValidationProblemDetails` with an `errors` object. Other HTTP errors use `ProblemDetails`. Unexpected exceptions produce a generic `500` response, with diagnostic details logged on the server.

The API publishes the combined document at `/swagger/v1/swagger.json` and the two client surfaces at `/swagger/management/swagger.json` and `/swagger/consumer/swagger.json`. The combined document also includes health. Swagger tags group operations by surface and resource, such as `ManagementEquipment` and `ConsumerEquipment`. Operation IDs use `{group}_{action}`, such as `ConsumerEquipment_GetEquipment`.
