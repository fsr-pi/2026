# Events-MVC

Example for the lectures on MVC (PI07), testing (PI08) and CI/CD (PI09).

- `Events.MVC`: an ASP.NET Core MVC application. `POSTGRES` is defined in `Events.MVC.csproj`, so the application uses PostgreSQL (`ConnectionStrings:EventsPostgres`). Without the symbol it uses SQL Server (`EventsMssql`).
- `Events.EF`: the EF Core model and contexts.
- `Tests`: unit, integration and UI tests (see `Tests/README.md`). The unit and integration test projects define `POSTGRES` too, so they use the same `EventsContext`.

## Continuous integration and deployment (PI09)

`.github/workflows/cicd.yml` runs only when started manually (`workflow_dispatch`: on GitHub, Actions → Run workflow; locally, `act workflow_dispatch`). A push to the repository does not start it. For real continuous integration, uncomment the `push` and `pull_request` triggers. The workflow:

1. restore, build (Release);
2. unit tests and integration tests. Both use an in-memory database. Excluded are `ProviderSpecificQueryShould` (ILike needs PostgreSQL) and `PopulateModelStateValidationErrorsForMissingName`, which fails on purpose as a lecture example.

If the variables and secrets below are set (and the run is not for a pull request), it also deploys:

3. `dotnet publish` of `Events.MVC`;
4. edits `appsettings.json`: the connection string `EventsPostgres`, the Kestrel port (`50000 + 100 · GROUP`) and `PathBase` (`/pi/05`);
5. packs the result, copies it to the deployment server over SSH and unpacks it into `/var/www/pi/05`;
6. appends the date to `restart_required.txt`. incron notices the change and supervisor restarts the application. nginx serves it at `https://<server>/pi/05/`.

| Name | Kind | Meaning |
|---|---|---|
| `GROUP` | variable | group number (1–99): user `pi05`, folder `/var/www/pi/05`, port `50500`, URL `/pi/05/` |
| `SERVER`, `SSH_PORT` | variables | deployment server and SSH port (default `22`); without `SERVER` deployment is skipped with a warning |
| `DB_SERVER`, `DB_PORT`, `DB_NAME` | variables (optional) | database seen from the deployment server (defaults `localhost`, `5432`, `events`) |
| `COURSE_ACRONYM` | variable (optional) | default `pi` |
| `USERNAME`, `PASSWORD` | secrets | SSH account of the group |
| `DB_USERNAME`, `DB_PASSWORD` | secrets | database account used by the deployed application |

On GitHub, define these in the repository settings (Secrets and variables → Actions). GitHub runs workflows only from `.github/workflows` in the repository root, so on GitHub this folder must be the root of the repository. Locally, act reads the values from `.vars` and `.secrets`, which are ignored by Git. The examples already match the local deployment server and database:

Windows (PowerShell):

```powershell
Copy-Item .vars.example .vars
Copy-Item .secrets.example .secrets
```

macOS and Linux (bash, zsh):

```bash
cp .vars.example .vars
cp .secrets.example .secrets
```

## When this approach fits

This setup models a **shared server that hosts several applications**: one per group, each on its own port and path behind the same nginx. The groups have no administrator rights, only write access to their own folder, so they cannot be given access to Docker (access to the Docker daemon is practically root access). The workflow therefore copies the published files and asks for a restart.

The alternative is to ship **the application itself as a Docker image**: the workflow builds the image, pushes it to a registry, and the platform runs a container from it. That fits the cloud better (for example Azure Container Apps, AWS ECS or Kubernetes), where each application gets its own isolated environment and the platform handles starting, scaling and HTTPS.

## Emulating the deployment locally

This is a simulation of a real deployment: act runs the workflow instead of GitHub Actions, and a container plays the part of the real server. In practice the same workflow runs on GitHub and deploys to a real server; only the variables and secrets change (in the repository settings instead of `.vars` and `.secrets`, with `SERVER` set to the real server).

Prerequisites:
- Docker: Docker Desktop (Windows, macOS) or Docker Engine with the Compose plugin (Linux)
- nektos/act (see below)

All commands are run from the `Events-MVC` folder. Apart from copying `.vars` and `.secrets` (above), they are the same in PowerShell and in a macOS or Linux terminal. On Linux without Docker Desktop, `docker` may need `sudo` unless the user is in the `docker` group.

### 0. Installing act

[act](https://github.com/nektos/act) runs GitHub Actions workflows locally, in Docker containers. Docker must be installed and running before act is used.

Windows (PowerShell), with one of the package managers:

```powershell
winget install nektos.act
choco install act-cli
scoop install act
```

macOS (Homebrew):

```bash
brew install act
```

Linux, with Homebrew (`brew install act`), a distribution package where one exists (for example `pacman -S act` on Arch Linux), or the official install script. The script puts the `act` binary into `./bin`; move it to a folder on `PATH`:

```bash
curl --proto '=https' --tlsv1.2 -sSf https://raw.githubusercontent.com/nektos/act/master/install.sh | bash
sudo mv ./bin/act /usr/local/bin/
```

Check the installation (open a new terminal first, so the updated `PATH` is used):

```shell
act --version
```

On the first run act asks which default image to use for `ubuntu-latest`. Choose **Medium**: Micro lacks the tools the workflow needs, and Large is a download of tens of gigabytes. act saves the choice in its configuration file (`actrc`), so it asks only once. The Medium image has no ICU library, which .NET needs ("Couldn't find a valid ICU package"), so when the workflow runs under act (`ACT=true`) its step "Install ICU (act only)" installs `libicu-dev` first. On GitHub the step is skipped. The release binaries for every platform are also available at https://github.com/nektos/act/releases.

### 1. Deployment server and database

`deployment-server/docker-compose.yml` starts two containers:
- `pi-demo-server`, the deployment server, with the same structure as a real server:
  - one user and folder per line of `deployment-server/passwords.txt`; these are test passwords for the local simulation only;
  - nginx with a self-signed certificate generated during the image build;
  - supervisor and incron;
- `pi-demo-db`, a PostgreSQL database like `sample-database/postgres-eventsdb`, created by the same init scripts (mounted from `../sample-database/postgres-eventsdb/init`). The deployed application reaches it at `eventsdb:5432` (`DB_SERVER=eventsdb` in `.vars`). From the host it is on port **5434**, so it does not clash with the sample database (5432) or the test database (5433). The application account is `sport` / `pass-sport` (`DB_USERNAME` / `DB_PASSWORD` in `.secrets`); the administrator is `admin` / `pass-admin`. These are test passwords for the local simulation only; they can be changed with the variables `DEPLOY_DB_USER`, `DEPLOY_DB_PASSWORD`, `DEPLOY_DB_ADMIN`, `DEPLOY_DB_ADMIN_PASSWORD` and `DEPLOY_DB_PORT`.

```shell
docker compose -f deployment-server/docker-compose.yml up -d --build
```

The init scripts run only when the database volume is empty. To start again with a fresh database:

```shell
docker compose -f deployment-server/docker-compose.yml down -v
```

### 2. Run the workflow

```shell
act workflow_dispatch
```

### 3. Check

- Open https://localhost/pi/05/ and accept the certificate warning (from the terminal: `start https://localhost/pi/05/` on Windows, `open …` on macOS, `xdg-open …` on Linux).
- Change something in `Events.MVC`, run `act workflow_dispatch` again and refresh the page.
- Inspect the server:

```shell
docker exec -it pi-demo-server bash
ssh pi05@localhost -p 2222
```

```
tail -f /var/log/supervisor/kestrel-pi-05.log -n 50
```

## Simplifications

- SSH with a password (a real server should use SSH keys).
- Passwords in `passwords.txt`, used only while the image is built.
- Self-signed certificate.
- Test passwords for the database in `docker-compose.yml`.

The deployment setup is adapted from the FER-RPPP homework template. The approach is described in B. Milašinović, J. Dončević, K. Fertalj: _Emulating a Continuous Deployment Environment Using Locally Run GitHub Actions and a Containerized Deployment Server_ (FedCSIS 2026), https://annals-csis.org/Volume_47/drp/pdf/3957.pdf.
