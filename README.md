# SSHell

SSHell is an experimental SSH tarpit written in C# for .NET 10. It accepts TCP connections, slowly sends an SSH identification line and a key exchange initialization packet, then closes the connection. It never authenticates users or opens a shell.

Run the listener on its own for console statistics, or connect it to the included Blazor dashboard to explore session durations, recent connections and geographic distribution.

> **Use in an isolated lab.** The dashboard and its SignalR hub have no authentication. Anyone with access can read session data or submit events. Keep both services on loopback for the walkthrough below.

## Try it locally

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Run these commands from the directory containing `SSHell.sln`.

```sh
dotnet build SSHell.sln -c Release
dotnet test SSHell.sln -c Release --no-build
dotnet run --project src/SSHell -c Release --no-build
```

In another terminal, try a short local connection with OpenSSH.

```sh
ssh -o ConnectTimeout=5 -p 2222 demo@127.0.0.1
```

A timeout is expected. Watch the listener terminal for `CONNECT`, then `DISCONNECT` and the cumulative session time. The listener may take a few more writes to notice that the client has left. Use Ctrl+C to stop it.

## Add the dashboard

Stop the standalone listener. Start the dashboard first in one terminal.

```sh
dotnet run --project src/SSHell.UI --no-launch-profile --urls http://127.0.0.1:5267
```

Open [the dashboard](http://127.0.0.1:5267). It creates and migrates `attacks.db` in its working directory on startup. In a second terminal, set the dashboard base URL and restart the listener.

**PowerShell**

```powershell
$env:SSHELL_HUBURL = "http://127.0.0.1:5267"
dotnet run --project src/SSHell
```

**Bash**

```bash
SSHELL_HUBURL=http://127.0.0.1:5267 dotnet run --project src/SSHell
```

Repeat the local connection. A row appears **after the session ends**. The dashboard calls these events attacks, but every connection counts, including your own test. Total time sums individual session durations, so overlapping sessions can exceed elapsed wall time.

### Optional geolocation

Place a sorted, headerless IPv4 [IP2Location LITE DB5](https://lite.ip2location.com/) CSV at `src/SSHell.UI/IP2LOCATION-LITE-DB5.CSV` and restart the dashboard. Obtain the data separately and check the provider's attribution and usage terms. The dashboard loads the file into memory on first use. Without it, sessions still appear with an unknown location. Existing rows are not backfilled.

The map loads amCharts scripts and world geometry from `cdn.amcharts.com`. It plots locations for sessions with a country code. Local test traffic normally produces no marker.

## Listener settings

Set environment variables before starting the process.

| Variable | Default | Meaning |
| --- | --- | --- |
| `SSHELL_BIND` | `127.0.0.1` | Local IPv4 address to listen on |
| `SSHELL_PORT` | `2222` | TCP port, 1–65535 |
| `SSHELL_MIN_DELAY` | `1000` | Minimum delay in milliseconds per banner chunk or packet byte |
| `SSHELL_MAX_DELAY` | `5000` | Inclusive upper delay bound in milliseconds |
| `SSHELL_VERBOSE` | `true` | Log extra session errors. Connection logs still include IPs when disabled. |
| `SSHELL_HUBURL` | unset | Optional dashboard base URL. SSHell appends `/attackhub`. |

Use nonnegative delays with the minimum at or below the maximum. For a fast local smoke test set both to `0`.

## Docker

The Dockerfile builds the listener from source. It binds to all interfaces inside the container. Publish the port only on the host's loopback interface.

```sh
docker build -t sshell:local .
docker run --rm -p 127.0.0.1:2222:2222 sshell:local
```

## Project layout

| Path | Responsibility |
| --- | --- |
| [src/SSHell](src/SSHell) | TCP listener, delayed handshake, console statistics and optional SignalR client |
| [src/SSHell.Shared](src/SSHell.Shared) | Session and event models shared by both processes |
| [src/SSHell.UI](src/SSHell.UI) | Blazor Server dashboard, SignalR hub, IP lookup and EF Core migrations |
| [tests/SSHell.Tests](tests/SSHell.Tests) | xUnit tests for wire format, address lookup and an empty SQLite database |

The tests use in-memory streams, generated CSV data and in-memory SQLite. They require no running listener, SSH client or downloaded location database.

## Operational limits

- Session delivery is best effort. There is no queue or replay. If the dashboard was offline when the listener started, restart the listener after the dashboard is ready.
- The listener has no concurrency limit. The dashboard loads the full session history into memory. Keep test runs bounded.
- Console logs and SQLite contain source IP addresses. Set a retention period and restrict access to logs, database files and backups. No automatic deletion is configured.
- Keep credentials, deployment profiles, databases and IP datasets out of commits. Use synthetic data for issues and test fixtures.

## License

SSHell is distributed under the [MIT License](LICENSE.txt). External map libraries and optional location data have their own terms.
