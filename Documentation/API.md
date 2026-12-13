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
