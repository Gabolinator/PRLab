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

## Consumer Equipment

| Method and path | Successful response |
| --- | --- |
| `GET /api/equipment` | Array of `EquipmentSummaryDTO` |
| `GET /api/equipment/{id}` | `EquipmentSummaryDTO` |

The summary exposes `id` and `name`. The consumer list and detail show public, active equipment. A missing, deleted, private, or shared item returns `404` on the detail route. An all-zero GUID returns `400`.

Detailed DTOs and write contracts live under `DTO.Management`. Shared contracts include the Equipment, Movement, MovementCategory, and Muscle summaries, as well as embedded equipment configurations and repetition execution details. The shared intensity JSON converter remains registered for the API. The equipment summary mapper serves both consumer Equipment and equipment options in management Movement responses.

## Authorization

Management routes retain the checks implemented by each action. Development resolves a configured user through `DevCurrentUserService`. Authentication middleware and the admin-users authorization attribute are currently disabled. Some management actions already lack caller or ownership checks, including Equipment reads and updates, and the admin user update uses the existing system-admin identity. The current-user actions continue to derive their target from the current-user service.

Consumer Equipment filters by public visibility and relies on the repository to exclude deleted records. Private and shared equipment stay outside this catalog. The existing access model has no implemented sharing grants for these reads.

## JSON transport

- Property names use camelCase. Entity IDs use UUID strings. Nullable IDs accept JSON null, including IDs embedded in workout prescriptions and equipment configurations.
- JSON enums use their declared names, such as `"Public"` or `"Repetitions"`. Send names in request bodies.
- Dates use ISO 8601 calendar dates, such as `2026-12-17`. Timestamps are returned in UTC, such as `2026-12-17T09:00:00Z`. Offset timestamps are normalized to UTC.
- `TimeSpan` values use ISO 8601 durations, such as `PT5M` or `PT30S`. Numeric fields with units in their names, such as `durationSeconds`, retain those units.
- Response collections use arrays, including empty arrays. For optional exercise updates, omitted or null collections leave the existing values in place, while an empty collection clears them. Presence-sensitive fields retain their existing behavior. For example, omitting `executionDetails` preserves it and explicitly sending null clears it.

UUID objects, numeric JSON enum values, and clock-formatted `TimeSpan` strings from older clients need to be migrated to the formats above.

## Responses and OpenAPI

JSON error responses use `application/problem+json`. Validation and rejected input return `ValidationProblemDetails` with an `errors` object. Other HTTP errors use `ProblemDetails`. Unexpected exceptions produce a generic `500` response, with diagnostic details logged on the server.

The API publishes the combined document at `/swagger/v1/swagger.json` and the two client surfaces at `/swagger/management/swagger.json` and `/swagger/consumer/swagger.json`. The combined document also includes health. Swagger tags group operations by surface and resource, such as `ManagementEquipment` and `ConsumerEquipment`. Operation IDs use `{group}_{action}`, such as `ConsumerEquipment_GetEquipment`.

The workout PUT route still reaches the existing unimplemented update mapper after validation and lookup. OpenAPI documents the resulting `500` along with the earlier validation, missing-workout, and conflict responses.
