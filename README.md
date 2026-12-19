# PRLab

PRLab contains a .NET backend, the Management web application, the PRTool command-line application, and shared libraries.

~~~text
PRLab/
├── Backend/
│   ├── PRLab.Backend.sln
│   ├── PRLab.Domain/
│   ├── PRLab.Application/
│   ├── PRLab.Infrastructure/
│   ├── PRLab.API/
│   └── Tests/PRLab.Tests/
├── Management/
│   ├── PRLab.Management.sln
│   └── PRLab.Management.Web/
├── Tools/
│   ├── PRLab.Tools.sln
│   ├── PRLab.Tools/
│   └── Tests/PRLab.Tools.Tests/
├── Shared/
│   ├── PRLab.Common/
│   └── PRLab.ApiClient/
├── Documentation/
├── Scripts/
├── .editorconfig
├── .gitignore
└── README.md
~~~

The backend solution includes Domain, Application, Infrastructure, API, backend tests, Common, and ApiClient. The Management solution includes PRLab.Management.Web, ApiClient, and Common. The tools solution includes PRLab.Tools, its command tests, and the Domain, Application, Infrastructure, and Common projects it uses. All solutions reference the same library projects directly and can be built independently.

Use the .NET 9 SDK for the current projects. From the repository root, run these commands.

~~~sh
dotnet build Backend/PRLab.Backend.sln
dotnet test Backend/PRLab.Backend.sln
dotnet build Management/PRLab.Management.sln
dotnet build Tools/PRLab.Tools.sln
dotnet test Tools/PRLab.Tools.sln
~~~

See the [development guide](Documentation/Development.md) for the API, PRTool, seed and profile configuration, and EF Core commands.
