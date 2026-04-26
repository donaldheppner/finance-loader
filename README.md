# FinanceLoader

Categorizes financial data using regex-based rules to enable budgeting and analysis. Stack:

- **FinanceLoader.Common** — parsers (CSV/PDF), rules engine, Azure storage layer (`Azure.Data.Tables` / `Azure.Storage.Blobs` / `Azure.Storage.Queues`)
- **FinanceLoader.Functions** — Azure Functions v4 isolated worker (HTTP API + queue triggers)
- **FinanceLoader.Web** — ASP.NET Core 8 host serving an Angular 7 SPA from `wwwroot/`
- **FinanceLoader.Common.Test** — MSTest 3 + FluentAssertions
- **FinanceLoader.Common.Parser.Pdf**, **FinanceLoader.Console.TestLoader**, **FinanceLoader.Console.ChasePdf** — supporting libraries / CLI tools

All projects target `net8.0`. The Angular 7 SPA build uses dart-sass instead of the dead `node-sass`.

---

## Prerequisites

- **.NET 8 SDK** (or newer)
- **Node.js 18+** and **npm** (Node 22 is known to work for the SPA build with the workarounds below)
- **Azure Functions Core Tools v4** — `func` on PATH
- **Azurite** — included via the [Azurite VS Code extension](https://marketplace.visualstudio.com/items?itemName=Azurite.azurite); the status bar buttons start each service

VS Code extensions assumed: **C# Dev Kit**, **Azurite**.

---

## Run locally

The local stack is three processes:

1. **Azurite** — Azure Storage emulator on `127.0.0.1:10000-10002`
2. **Functions host** — HTTP API on `http://localhost:7071`
3. **Web** — SPA host on `http://localhost:51388`

The SPA calls the Functions API directly via CORS; Functions persists to Azurite.

### One-time setup: build the SPA

```sh
# install Angular 7 deps (use --legacy-peer-deps because of old peer ranges)
cd FinanceLoader.Web/ClientApp
npm install --legacy-peer-deps

# build into ../wwwroot
NODE_OPTIONS=--openssl-legacy-provider npm run build       # bash
$env:NODE_OPTIONS="--openssl-legacy-provider"; npm run build  # PowerShell
```

Or use the VS Code tasks: **`spa-install`** then **`spa-build`** (see "Running tasks" below).

You only need to rerun `spa-build` when SPA source changes.

### Start everything

**The fast path:**

1. Click the **`[Azurite Blob Service]`**, **`[Azurite Queue Service]`**, **`[Azurite Table Service]`** buttons in the VS Code status bar.
2. Open the Run and Debug panel (`Ctrl+Shift+D`), select **`Web + Functions`**, hit **F5**.
   - This builds the solution, starts the Functions host as a background task, then launches the Web project under the debugger and opens a browser to <http://localhost:51388>.
3. To stop, press the stop button or `Shift+F5`. The Functions task stays running in its own terminal — kill it from the Terminal panel when you're done.

**Manually from the command line** (three terminals):

```sh
# Terminal 1
npx azurite --silent --location ./.azurite

# Terminal 2 (must run from bin output, not the project root)
cd FinanceLoader.Functions
dotnet build
cd bin/Debug/net8.0
func start

# Terminal 3
cd FinanceLoader.Web
dotnet run
```

---

## Running tasks in VS Code

Tasks are defined in [.vscode/tasks.json](.vscode/tasks.json). Three ways to run them:

- **Default build task:** `Ctrl+Shift+B` → runs `build` (the whole solution).
- **Default test task:** `Ctrl+Shift+P` → "Tasks: Run Test Task" → runs `test`.
- **Any other task:** `Ctrl+Shift+P` → "Tasks: Run Task" → pick from the list. Or use the Terminal menu → Run Task.

| Task | What it does |
|---|---|
| `build` | `dotnet build FinanceLoader.sln` |
| `restore` | `dotnet restore FinanceLoader.sln` |
| `test` | `dotnet test FinanceLoader.sln` (runs Common.Test) |
| `clean` | `dotnet clean FinanceLoader.sln` |
| `build-functions` | Builds only the Functions project |
| `func-host-start` | Builds Functions, then runs `func start` from `bin/Debug/net8.0/`. Background task — stays running until you stop it. |
| `azurite-start` | Runs `npx azurite` in `.azurite/`. Use the VS Code extension status bar instead in most cases. |
| `spa-install` | `npm install --legacy-peer-deps` in `ClientApp/` |
| `spa-build` | `npm run build` in `ClientApp/` with `NODE_OPTIONS=--openssl-legacy-provider`. Output lands in `wwwroot/`. |

Background tasks (`func-host-start`, `azurite-start`) keep running in their own terminal panels. Click the trash icon on the panel to stop them, or press `Ctrl+C` if focused.

---

## Debugging

Configurations in [.vscode/launch.json](.vscode/launch.json):

| Config | Use it for |
|---|---|
| **`Web + Functions`** | Full local stack with Web under the debugger. Functions runs in the background (no debugger attached — set breakpoints in Web only). |
| **`Web (debug)`** | Just the Web project. Assumes you started Functions and Azurite separately. |
| **`Debug Tests (Common.Test)`** | Attaches to the test runner DLL. Most of the time you'll use the Test Explorer (C# Dev Kit) instead. |

To debug the **Functions** project: stop the `func-host-start` task, then run the Functions project directly under the debugger — VS Code's C# Dev Kit can launch it with `dotnet run` in `FinanceLoader.Functions/`. Note that running the Functions exe directly (not via `func start`) will NOT start the Functions host; you'd need to attach `func start --no-build` separately or use the Functions VS Code extension's launch profile.

---

## Smoke test

With the stack running:

```sh
# Functions reachable
curl http://localhost:7071/api/GetAuth
# -> "Nice to meet you: developer@developer.com (also known as: developmentClaimName)"

# CORS works for the Web origin
curl -i -H "Origin: http://localhost:51388" http://localhost:7071/api/transaction
# -> 200, body: [], with Access-Control-Allow-Origin: http://localhost:51388

# Web serves the SPA
curl http://localhost:51388/
```

---

## Build & test

```sh
dotnet build FinanceLoader.sln
dotnet test FinanceLoader.sln
```

Common.Test passes 14/14 against the modernized Azure storage layer.

---

## Known caveats

- **Production auth in Functions is not wired up.** The `AuthenticationUtil` mock principal works in dev (`Production=false`), but Functions v4 isolated worker doesn't populate `Thread.CurrentPrincipal` from EasyAuth headers automatically. Production needs a worker middleware that reads `X-MS-CLIENT-PRINCIPAL`.
- **Angular 7 + Node 22 is held together with workarounds** (dart-sass instead of node-sass, `--openssl-legacy-provider`). Each future Node major may break the build. Upgrading Angular is the durable fix.
- **`func start` must run from `bin/Debug/net8.0/`**, not the project root with `--no-build`. The `func-host-start` task already handles this.
- **`FinanceLoader.Web/wwwroot/*` is gitignored** except `favicon.ico` and `index.html` (a placeholder when the SPA hasn't been built). Running `spa-build` overwrites the placeholder.
