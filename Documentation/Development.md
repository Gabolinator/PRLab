# PRLab development

Run the following commands from the repository root. The Backend, Management, and Tools solutions can be opened and built independently. For local PostgreSQL access, set the connection string with the existing configuration or override it with the `ConnectionStrings__PRLabDb` environment variable.

## Backend API

~~~sh
dotnet run --project Backend/PRLab.API --launch-profile https
~~~

The existing Development profile exposes Swagger at [https://localhost:7024/swagger/index.html](https://localhost:7024/swagger/index.html). API startup applies migrations and initializes development data, so use a development database you intend to modify.

See the [API route guide](API.md) for the management URLs and consumer Equipment contract.

API builds also regenerate the shared clients. The [API client guide](ApiClient.md) covers the opt-out property, manual regeneration, and dependency injection.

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
