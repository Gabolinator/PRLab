# PRLab API client

Reference `Shared/PRLab.ApiClient/PRLab.ApiClient.csproj` from a .NET 9 or later application. The client library builds from checked-in source and uses `HttpClient` and `System.Text.Json`. The generated Management and Consumer contracts live in `PRLab.ApiClient.Management` and `PRLab.ApiClient.Consumer`.

## Build and regeneration

Normal `PRLab.API` builds run the pinned NSwag 14.7.0 tool after compilation. PowerShell 7 (`pwsh`) and the .NET 9 SDK are required on the build machine. The target exports both surface documents from the compiled assembly before API startup, then replaces generated source files whose contents differ. Generation failures fail the build. Design-time builds skip this target.

The Backend solution orders API generation before compilation of `PRLab.ApiClient`. Applications can build the client project independently from the committed sources.

~~~powershell
dotnet build Backend/PRLab.Backend.sln
dotnet build Backend/PRLab.API/PRLab.API.csproj -p:GenerateApiClient=false
dotnet build Shared/PRLab.ApiClient/PRLab.ApiClient.csproj
~~~

From the repository root, regenerate manually or check that the checked-in source matches the current API.

~~~powershell
pwsh -File Scripts/Generate-ApiClients.ps1
pwsh -File Scripts/Generate-ApiClients.ps1 -Check
~~~

The manual command builds the API with automatic generation disabled. To reuse a specific build, pass `-ApiAssembly Backend/PRLab.API/bin/Debug/net9.0/PRLab.API.dll`. Both modes use the two configurations under `Backend/PRLab.API/ClientGeneration` and run the export command against the selected assembly. Commit the generated files when a contract or generator change updates their contents.

## Register and call a client

Register either surface or both. The base address may include a hosting path. Clients use the configured HTTP connection and accept a cancellation token on every operation.

~~~csharp
using PRLab.ApiClient;
using PRLab.ApiClient.Consumer;

builder.Services.AddPRLabConsumerClients(new Uri("https://prlab.example/"));
// For management features, register AddPRLabManagementClients independently.

// In a service that receives IConsumerEquipmentClient through DI:
var equipment = await equipmentClient.ListEquipmentAsync(cancellationToken);
~~~

For manual construction, pass an existing `HttpClient` with an absolute `BaseAddress` ending in `/` to `ConsumerEquipmentClient` or a Management client such as `ManagementMovementsClient`. The generated client leaves ownership of the injected HTTP client with the caller.

Documented errors throw the surface's `ApiException<T>`. Inspect `StatusCode` and `Result` for `ProblemDetails` or `ValidationProblemDetails`, including validation messages in `Errors`. An unexpected response status throws the surface's non-generic `ApiException` with the HTTP status and response information.

Nullable update fields default to omission. Use `MovementPutDTO.ClearTechnique()`, `MovementPutDTO.ClearPrimaryPattern()` or `ExerciseStepPutDTO.ClearExecutionDetails()` to send an explicit JSON null. For optional replacement collections, including Equipment and Movement aliases, null omits the collection and preserves existing values. Assign an empty collection to clear the collection, or a non-empty collection to replace it.

The Management client's `MovementPositionType` is defined in the shared client library with the same flag values as the API, allowing combined classifications such as `Start | End`. NSwag reuses this type during generation.
