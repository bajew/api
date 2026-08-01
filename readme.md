# Mock API Server

Ein schneller, dateibasierter Mock‑API‑Server, der API‑Routen aus einfachen
`.api`‑Dateien lädt. Ideal für Tests, Prototyping, Frontend‑Entwicklung und
Offline‑Simulationen.

Der Server unterstützt:

- METHOD/PATH‑Definitionen (GET, POST, …)
- Header‑Blöcke
- Mehrere Response‑Varianten pro Route
- Conditions (`id=1`, `id in [1,2,3]`, `id not number`)
- File‑Varianten (`file`) zum Laden externer JSON‑Antworten
- Variablen aus `api.settings`
- Hot‑Reload bei Änderungen an `.api`‑Dateien
- Übersichtliche Route‑Ausgabe beim Start

---

## Ordnerstruktur

```
api.settings
api/
  users.api
responses/
  users/
    1.json
    2.json
```

---

## Beispiel: `.api` Datei

```txt
GET /api/users/{id}
Content-Type: application/json

200 id=1 file
users/1.json

200 id=2 file
users/2.json

404
{"error": "user not found"}
```

---

## Beispiel: `api.settings`

```txt
Content-Type: application/json

default-port    5050
scan-folder     ./api
file-root       ./responses

projectName = "Mock API"

Dies ist ein Mock API Projekt.
```

---

## Starten des Servers

```bash
dotnet run
```

oder mit Port:

```bash
dotnet run -- 8080
```

---

## Hot Reload

Der Server überwacht automatisch den Ordner aus `scan-folder`  
(z. B. `./api`) und lädt `.api`‑Dateien neu, sobald sie geändert werden.

---

## Build (Release, Single‑File, Self‑Contained)

### Windows x64

```bash
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

### Linux x64

```bash
dotnet publish -c Release -r linux-x64 --self-contained true /p:PublishSingleFile=true
```

### macOS ARM

```bash
dotnet publish -c Release -r osx-arm64 --self-contained true /p:PublishSingleFile=true
```

Das fertige Binary liegt anschließend unter:

```
bin/Release/net8.0/<RID>/publish/
```

---

## Init‑Command

Der Befehl:

```bash
dotnet run -- init
```

erzeugt:

- `api.settings`
- Ordner `api/`
- Beispiel‑API `api/sample.api`

---

## Lizenz

MIT

