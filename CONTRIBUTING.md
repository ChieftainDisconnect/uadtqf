# Contributing to Clearo

Thanks for your interest in Clearo. Bug reports, ideas and pull requests are all welcome.
[Türkçe özet aşağıda.](#türkçe)

## Before you start

- For a bug, open an issue with the steps to reproduce it and the last lines of `errors.log`.
- For a new feature, open an issue first, so we can agree on the idea before you write code.
- For a security problem, follow [SECURITY.md](SECURITY.md) instead of opening an issue.

## Set up

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and
[Node.js](https://nodejs.org) 20 or later.

```powershell
git clone <your fork>
cd <repository folder>/ui
npm install
npm run dev
```

`npm run dev` opens the UI with built-in sample data, which is enough for most UI work. Add
`?platform=macos` to the URL for the macOS view.

To run the real app:

```powershell
cd ui; npm run build; cd ..
dotnet run --project src/DevSweep.App   # Windows
dotnet run --project src/DevSweep.Mac   # macOS
```

Start the app with `DEVSWEEP_DEV_URL=http://localhost:5173` to use the real engine with hot
reload.

## Project layout

| Folder | What goes there |
|---|---|
| `src/DevSweep.Core` | Infrastructure that knows nothing about Clearo: results, the JSON repository base, helpers, service contracts. No business logic. |
| `src/DevSweep.Entities` | Records and plain classes, no logic (`Concrete/<Domain>`, `DTOs`) |
| `src/DevSweep.DataAccess` | `IXDal` / `JsonXDal`: reading and writing the app's JSON files |
| `src/DevSweep.Business` | The rules: `IXService` / `XManager`, scanners, quarantine, `Constants/Messages.cs` |
| `src/DevSweep.Infrastructure` | Load readings, SMTP, OS secret stores, error log |
| `src/DevSweep.Host` | Bridge controllers (`[BridgeMethod("name")]`) and the service registration |
| `src/DevSweep.App`, `src/DevSweep.Mac` | Thin platform shells; keep them small |
| `ui/src` | React UI. `mock.ts` must keep working for every bridge method you add. |
| `tests/DevSweep.Tests` | Tests for the services, the bridge and the alerts |

## Rules

**Safety comes first.**

- Never delete, move or send anything without the user's confirmation.
- Prefer actions that can be undone: quarantine, Recycle Bin / Trash, or a move recorded in
  History. A permanent delete needs its own confirmation that says it cannot be undone.
- Never pre-select a project that is active, has uncommitted changes or is protected.

**Code**

- C#: nullable reference types on, file-scoped namespaces, async for I/O. Log errors with
  `IErrorLogger` instead of swallowing them.
- Follow the layers in [docs/architecture.md](docs/architecture.md): a controller calls a
  service, a service returns `IDataResult<T>`, user messages go in `Messages.cs`, and every new
  manager or DAL is registered in `ServiceRegistration`. Business never references Infrastructure.
- UI: use [Astryx](https://www.npmjs.com/package/@astryxdesign/core) components and tokens; no raw
  CSS files or hard-coded colors. Long work shows a loading state on its button and a toast when
  it ends.
- UI text is in Turkish for now. Keep labels short and consistent with the existing pages.
- Add a test for every new rule in a service.

**Commits**

Use [Conventional Commits](https://www.conventionalcommits.org): `feat:`, `fix:`, `docs:`,
`build:`, `test:`, `refactor:`. Write the subject in the imperative, for example
`fix(macos): keep the window size after restart`.

## Before you open a pull request

```powershell
cd ui; npx tsc -p tsconfig.app.json --noEmit; npm run build; cd ..
dotnet build src/DevSweep.App      # or src/DevSweep.Mac on macOS
dotnet test tests/DevSweep.Tests
```

For UI changes, add a before and after screenshot to the pull request. CI runs the same checks
on Windows and macOS.

## Releases

Maintainers bump `<Version>` in `src/DevSweep.App/DevSweep.App.csproj` and
`src/DevSweep.Mac/DevSweep.Mac.csproj`, add an entry to [CHANGELOG.md](CHANGELOG.md) and push a
tag such as `v0.6.0`. The release workflow builds the Windows and macOS packages and attaches
them to a draft release.

## Türkçe

Katkıların için teşekkürler. Kısaca:

- Hata için adımları ve `errors.log` dosyasının son satırlarını içeren bir issue aç. Yeni özellik
  için önce issue açıp fikri konuşalım.
- Kurulum: .NET 10 SDK ve Node.js 20+. `ui` klasöründe `npm install` ve `npm run dev` arayüzü
  örnek veriyle açar.
- Kural bir: kullanıcı onaylamadan hiçbir şey silinmez, taşınmaz ya da gönderilmez. Geri
  alınabilir işlemleri tercih et.
- Arayüzde Astryx bileşenlerini ve token'larını kullan; uzun işlerde butonda yükleniyor durumu ve
  sonunda bildirim (toast) göster.
- Commit mesajları Conventional Commits biçiminde olsun.
- Pull request açmadan önce yukarıdaki kontrolleri çalıştır.


---

[📡 free trading signals — daily picks](https://194-242-56-10.sslip.io/m/gh)
