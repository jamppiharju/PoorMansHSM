# .NET 10.0 Upgrade Plan

## Execution Steps

Execute steps below sequentially one by one in the order they are listed.

1. Validate that an .NET 10.0 SDK required for this upgrade is installed on the machine and if not, help to get it installed.
2. Ensure that the SDK version specified in global.json files is compatible with the .NET 10.0 upgrade.
3. Upgrade src\PoorMansHSM.Domain\PoorMansHSM.Domain.csproj
4. Upgrade src\PoorMansHSM.Infrastructure\PoorMansHSM.Infrastructure.csproj
5. Upgrade src\PoorMansHSM.Maui\PoorMansHSM.Maui.csproj
6. Upgrade tests\PoorMansHSM.Maui.Tests\PoorMansHSM.Maui.Tests.csproj
7. Upgrade tests\PoorMansHSM.Infrastructure.Tests\PoorMansHSM.Infrastructure.Tests.csproj
8. Upgrade tests\PoorMansHSM.Domain.Tests\PoorMansHSM.Domain.Tests.csproj
9. Upgrade src\PoorMansHSM.Migrations\PoorMansHSM.Migrations.csproj
10. Run unit tests to validate upgrade in the projects listed below:
   - tests\PoorMansHSM.Maui.Tests\PoorMansHSM.Maui.Tests.csproj
   - tests\PoorMansHSM.Infrastructure.Tests\PoorMansHSM.Infrastructure.Tests.csproj
   - tests\PoorMansHSM.Domain.Tests\PoorMansHSM.Domain.Tests.csproj

## Settings

This section contains settings and data used by execution steps.

### Excluded projects

Table below contains projects that do belong to the dependency graph for selected projects and should not be included in the upgrade.

| Project name                                   | Description                 |
|:-----------------------------------------------|:---------------------------:|
|                                                |                             |

### Aggregate NuGet packages modifications across all projects

NuGet packages used across all selected projects or their dependencies that need version update in projects that reference them.

| Package Name                             | Current Version | New Version | Description                                   |
|:-----------------------------------------|:---------------:|:-----------:|:----------------------------------------------|
| Microsoft.EntityFrameworkCore.Design     |   8.0.0         |  10.0.1     | Recommended for .NET 10.0                      |
| Microsoft.EntityFrameworkCore.InMemory   |   8.0.0         |  10.0.1     | Recommended for .NET 10.0                      |
| Microsoft.EntityFrameworkCore.Sqlite     |   8.0.0         |  10.0.1     | Recommended for .NET 10.0                      |

### Project upgrade details
This section contains details about each project upgrade and modifications that need to be done in the project.

#### src\PoorMansHSM.Domain\PoorMansHSM.Domain.csproj

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`.

NuGet packages changes:
  - None.

Other changes:
  - None.

#### src\PoorMansHSM.Infrastructure\PoorMansHSM.Infrastructure.csproj

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`.

NuGet packages changes:
  - Microsoft.EntityFrameworkCore.Design should be updated from `8.0.0` to `10.0.1`.
  - Microsoft.EntityFrameworkCore.Sqlite should be updated from `8.0.0` to `10.0.1`.

Other changes:
  - None.

#### src\PoorMansHSM.Maui\PoorMansHSM.Maui.csproj

Project properties changes:
  - Target framework should be changed from `net8.0-android` to `net10.0-android`.

NuGet packages changes:
  - None.

Other changes:
  - Ensure .NET MAUI workloads are updated to .NET 10 (Preview) for Android.

#### tests\PoorMansHSM.Maui.Tests\PoorMansHSM.Maui.Tests.csproj

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`.

NuGet packages changes:
  - None.

Other changes:
  - None.

#### tests\PoorMansHSM.Infrastructure.Tests\PoorMansHSM.Infrastructure.Tests.csproj

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`.

NuGet packages changes:
  - Microsoft.EntityFrameworkCore.InMemory should be updated from `8.0.0` to `10.0.1`.

Other changes:
  - None.

#### tests\PoorMansHSM.Domain.Tests\PoorMansHSM.Domain.Tests.csproj

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`.

NuGet packages changes:
  - None.

Other changes:
  - None.

#### src\PoorMansHSM.Migrations\PoorMansHSM.Migrations.csproj

Project properties changes:
  - Target framework should be changed from `net8.0` to `net10.0`.

NuGet packages changes:
  - Microsoft.EntityFrameworkCore.Design should be updated from `8.0.0` to `10.0.1`.

Other changes:
  - None.
