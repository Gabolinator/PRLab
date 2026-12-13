# PRLab

PRLab contains a .NET backend, the PRTool command-line application, and shared libraries.

~~~text
PRLab/
├── Backend/
│   ├── PRLab.Backend.sln
│   ├── PRLab.Domain/
│   ├── PRLab.Application/
│   ├── PRLab.Infrastructure/
│   ├── PRLab.API/
│   └── Tests/PRLab.Tests/
├── Tools/
│   ├── PRLab.Tools.sln
│   ├── PRLab.Tools/
│   └── Tests/PRLab.Tools.Tests/
├── Shared/PRLab.Common/
├── Documentation/
├── Scripts/
├── .editorconfig
├── .gitignore
└── README.md
~~~

The backend solution includes Domain, Application, Infrastructure, API, backend tests, and Common. The tools solution includes PRLab.Tools, its command tests, and the Domain, Application, Infrastructure, and Common projects it uses. Both solutions reference the same library projects directly.

Use the .NET 9 SDK for the current projects. From the repository root, run these commands.

~~~sh
dotnet build Backend/PRLab.Backend.sln
dotnet test Backend/PRLab.Backend.sln
dotnet build Tools/PRLab.Tools.sln
dotnet test Tools/PRLab.Tools.sln
~~~

See the [development guide](Documentation/Development.md) for the API, PRTool, seed and profile configuration, and EF Core commands.
