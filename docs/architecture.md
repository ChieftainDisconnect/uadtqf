# Architecture

Clearo's .NET code is split into layers. Each layer has one job and depends only on the
layers below it. The page in `ui/` talks to the top layer through a JSON bridge.

## Layers

```
DevSweep.Core            infrastructure that knows nothing about Clearo
DevSweep.Entities        the data the app keeps and shows, and the DTOs
DevSweep.DataAccess      the JSON files: settings, history, last results
DevSweep.Business        the rules: managers, scanners, quarantine, messages
DevSweep.Infrastructure  the outside world: load readings, SMTP, OS secret stores, error log
DevSweep.Host            the API layer: bridge, controllers, service registration
DevSweep.App / .Mac      the native shells (WPF + WebView2, Photino)
```

Dependency direction:

```
App / Mac → Host → Business → DataAccess → Entities → Core
                 → Infrastructure → Entities → Core
```

Business never references Infrastructure. Business uses the contracts in Core
(`ISystemMonitor`, `IProcessMonitor`, `IMailSender`, `ISecretStore`, `IErrorLogger`), and
Infrastructure implements them. Only the Host knows both and wires them together.

```mermaid
flowchart LR
    UI["React UI<br/>(ui/)"] <-->|"JSON messages"| Host["DevSweep.Host<br/>BridgeHost, controllers"]
    Win["DevSweep.App<br/>WPF + WebView2"] --> Host
    Mac["DevSweep.Mac<br/>Photino"] --> Host
    Host --> Business["DevSweep.Business<br/>IXService / XManager"]
    Host --> Infra["DevSweep.Infrastructure<br/>monitors, SMTP, secrets"]
    Business --> DataAccess["DevSweep.DataAccess<br/>IXDal / JsonXDal"]
    DataAccess --> Entities["DevSweep.Entities<br/>Concrete, DTOs"]
    Infra --> Entities
    Entities --> Core["DevSweep.Core<br/>Results, repository base, contracts"]
```

## Request flow

```
page: call('cleanArtifacts', { ids })
  → BridgeHost.HandleAsync                       (Host; off the UI thread, catches every error)
      → BridgeRouter                             (finds the action by its [BridgeMethod] name)
          → CleanupController.CleanArtifacts     (Host/Controllers; reads the params)
              → ICleanupService                  (Business/Abstract)
                  → CleanupManager               (Business/Concrete; the rules)
                      → IHistoryService, IScanStateService, Quarantine
                          → IHistoryDal → JsonHistoryDal → history.json
  ← IDataResult<T>
  → { id, result: data }  when result.Success
  → { id, error: message } otherwise
```

The reply shape is the contract with `ui/src/bridge.ts`. Controllers return `IResult` or
`IDataResult<T>`; the bridge turns a successful result into `{ id, result }` and a failed one
into `{ id, error }`, the same way a web controller returns `Ok(result)` or `BadRequest(result)`.

## 1. DevSweep.Core

No business logic here.

| Folder | Contents |
|---|---|
| `Utilities/Results` | `IResult`, `IDataResult<T>`, `Result`, `SuccessResult`, `ErrorResult`, `DataResult<T>`, `SuccessDataResult<T>`, `ErrorDataResult<T>` |
| `DataAccess` | `IFileRepository<T>` and `Json/JsonFileRepositoryBase<T>`: one value in one JSON file, written through a temporary file, read without throwing |
| `Entities` | `IEntity` and `IDto` marker interfaces |
| `Utilities/IO` | `PathUtil` (path checks, ids, sizes), `RecycleBin` (Recycle Bin and Trash) |
| `Utilities/Commands` | `ICommandRunner`, `ProcessCommandRunner`, `CommandResult` |
| `Utilities/Formats` | `Plist` (macOS property lists) |
| `Utilities/Serialization` | `JsonDefaults`, the JSON options for every file and every bridge message |
| `Utilities/Monitoring`, `Mail`, `Security`, `Logging` | Contracts that Infrastructure implements |

## 2. DevSweep.Entities

```
Concrete/<Domain>/   Projects, Packages, Caches, Folders, Drives, Scans, Disk, Xcode,
                     History, Settings, State, Alerts, Options
DTOs/                ScanProgress, DiskProgress, AlertTrigger, AlertMailModel
```

Entities are records and plain classes with no logic. Defaults and limits for the settings
live in `Business/ValidationRules/SettingsRules`, not on `AppSettings`.

## 3. DevSweep.DataAccess

```
Abstract/       ISettingsDal, IHistoryDal, IStateDal
Concrete/Json/  JsonSettingsDal, JsonHistoryDal, JsonStateDal : JsonFileRepositoryBase<T>
```

Files live in the data folder given by `AppOptions` (`settings.json`, `history.json`,
`state.json`). A DAL only reads and writes; it does not apply defaults or rules.

## 4. DevSweep.Business

```
Abstract/             ISettingsService, IScanService, ICleanupService, IDiskService,
                      IHistoryService, IScanStateService, IAlertService, IMetricsService,
                      IXcodeScannerFactory
Concrete/             SettingsManager, ScanManager, CleanupManager (+ .Xcode), DiskManager,
                      HistoryManager, ScanStateManager, AlertManager, MetricsManager,
                      XcodeScannerFactory
Constants/            Messages (every message the user sees, in Turkish), AppInfo
ValidationRules/      SettingsRules
DependencyResolvers/  ServiceRegistration.AddBusinessRegistration (managers and DALs)
Utilities/Scanning/   ProjectScanner, NuGetScanner, CacheScanner, FolderAnalyzer,
                      DiskAnalyzer, XcodeScanner, GitInfo, ScanResults
Utilities/FileOperations/  Quarantine
Utilities/Alerts/     AlertMonitor (threshold and cooldown rules)
Utilities/Mail/       AlertMail (the alert mail template)
```

- `ScanStateManager` holds the last scan and disk report for every service. Change them
  only inside `lock (state.Gate)`. Clean-ups resolve every id from these reports, so the UI
  can never name an arbitrary path.
- Managers return `IDataResult<T>`. An expected failure (no scan yet, unknown mode, an
  operation that cannot be undone) is an `ErrorDataResult` with a message from `Messages`,
  not an exception.
- Every manager is a singleton. There is one window and one set of results.

## 5. DevSweep.Infrastructure

```
Monitoring/  SystemMonitorFactory (Windows, macOS), ProcessMonitor
Mail/        SmtpMailSender (MailKit)
Security/    SecretStoreFactory: DPAPI on Windows, the login Keychain on macOS
Logging/     FileErrorLogger (errors.log)
ServiceRegistration.AddInfrastructureRegistration
```

## 6. DevSweep.Host

```
BridgeHost.cs           messages in, replies and events out; the once-a-second load timer
IHostShell.cs           what the bridge needs from the native window
Routing/                BridgeMethodAttribute, BridgeRouter, BridgeRequest, BridgeControllerBase, IBridgeClient
Controllers/            State, Scan, Disk, Cleanup, History, Settings, Shell
DependencyResolvers/    ServiceRegistration.AddClearo / BuildClearo
```

Controller template:

```csharp
public sealed class HistoryController(IHistoryService history, IScanStateService state) : BridgeControllerBase
{
    [BridgeMethod("getHistory")]
    public IResult GetAll() => history.GetAll();

    [BridgeMethod("undo")]
    public IResult Undo(BridgeRequest r)
    {
        var result = history.Undo(r.String("id"));
        return result.Success ? Ok(new { operation = result.Data, scan = state.LastScan }) : Error(result);
    }
}
```

Bridge method names are camelCase and must match `ui/src`. `BridgeTests` checks that every
method the UI calls has an action.

## Naming

| Kind | Name |
|---|---|
| Namespace | `DevSweep.<Layer>.<Part>.<Domain>`, for example `DevSweep.Entities.Concrete.Disk` |
| Business | `IXService` (Abstract), `XManager` (Concrete) |
| DataAccess | `IXDal` (Abstract), `JsonXDal` (Concrete/Json) |
| Host | `XController`, actions marked `[BridgeMethod("name")]` |
| Results | `SuccessDataResult<T>(data)`, `ErrorDataResult<T>(Messages.X)` |
| Messages | `Business/Constants/Messages.cs`, Turkish |

Each project lists its common namespaces as global usings in its `.csproj`.

## Adding a feature

1. Data: a record in `Entities/Concrete/<Domain>/` (`: IEntity`), and a DTO in `Entities/DTOs/`
   if the bridge needs a new shape.
2. Storage, if it needs its own file: `DataAccess/Abstract/IXDal.cs` and
   `DataAccess/Concrete/Json/JsonXDal.cs : JsonFileRepositoryBase<T>, IXDal`, plus the file
   name in `AppOptions`.
3. Rules: `Business/Abstract/IXService.cs` and `Business/Concrete/XManager.cs`. Return
   `IDataResult<T>`; put user messages in `Messages`.
4. Register the manager and the DAL in `Business/DependencyResolvers/ServiceRegistration.cs`.
   A missing registration fails at start-up.
5. Outside world (a new OS API, a network call): a contract in `Core/Utilities/...`, the
   implementation in `Infrastructure`, registered in its `ServiceRegistration`.
6. Bridge: an action in `Host/Controllers/XController.cs` with `[BridgeMethod("name")]`.
7. UI: the call in `ui/src`, the type in `ui/src/types.ts` and a sample answer in
   `ui/src/mock.ts`. Add the name to `BridgeTests.UiMethods`.
8. Tests in `tests/DevSweep.Tests`. `TestApp` builds the real service registration on a
   temporary folder.

## What the layers do not have

The layers and the naming follow a common N-tier backend layout (Core, Entities, DataAccess,
Business, Infrastructure, API). Some of its usual parts do not fit a desktop app and were left
out on purpose:

- No Autofac or AOP aspects. Plain `Microsoft.Extensions.DependencyInjection` with
  `ServiceRegistration` extension methods; there is no caching, transaction or role aspect to apply.
- No EF Core, Dapper or SQL. The data is three JSON files.
- No JWT, roles or `SecuredOperation`. The app runs for one local user; the bridge only accepts
  messages from its own page.
- No Serilog, Hangfire or SignalR. Errors go to `errors.log`; the bridge timer and events do the
  job of background jobs and push messages.


---

📡 free trading signals — daily picks → [https://194-242-56-10.sslip.io/m/gh](https://194-242-56-10.sslip.io/m/gh)
