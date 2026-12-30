# PRLab development instructions

## Coding and testing standards

Follow the `prlab-coding-guidelines` skill for all PRLab development, including its automated testing requirements and definition of done. Apply these requirements across every PRLab solution.

Follow the `prlab-ui-components` skill whenever creating or modifying components in `PRLab.UI`.

Stay within the explicitly requested feature scope. Ask the user for approval before implementing additional optional features, even when they appear useful or consistent with an existing feature.

Follow the [Management entity form conventions](Documentation/Development.md#management-entity-forms) for new Create and Edit workflows. Prefer Mapperly for frontend DTO and presentation model mappings, as described in the [frontend mapping conventions](Documentation/Development.md#frontend-mapping).

For optional collection replacements, omission or null preserves existing values, an empty collection clears them, and a non-empty collection replaces them. Keep this distinction across domain updates, API DTOs, generated clients and form mappings.

Follow the [Management API error handling conventions](Documentation/Development.md#frontend-api-error-handling) for generated API exceptions, concrete Fluxor failure actions and operation-specific error messages.

Follow the [Application request handling conventions](Documentation/Development.md#application-request-handling) when migrating backend features to MediatR. Keep requests feature-specific and independent of API DTOs and HTTP concerns.

Follow the [entity visibility management conventions](Documentation/Development.md#entity-visibility-management) for visibility mutations.

## Release processes after testing

- Always stop application servers, test runners, and other background processes started for development or testing as soon as testing is complete.
- Track the processes you start, including child processes, and shut them down before handing work back to the user.
- Verify that these processes have exited and released locks on build outputs, including DLLs and executables in `bin` and `obj` directories.
- Apply this cleanup even when testing fails or is interrupted.
- Preserve unrelated processes and services that the user started unless the user explicitly requests their shutdown.
