
# API DSL Specification  
Version 1.0  
Author: Dmitri

Diese Spezifikation beschreibt die vollständige Syntax, Semantik und Regeln der
API‑DSL, wie sie vom Mock‑API‑Server interpretiert wird. Sie definiert das Format
von `api.settings`, `.api`‑Dateien, die Regeln für Varianten, Conditions,
File‑Varianten, Body‑Parsing, Variablen, Hot‑Reload und Fehlerbehandlung.

---

# 1. Projektkonfiguration (`api.settings`)

Die Datei `api.settings` enthält globale Einstellungen, Header, Variablen und
eine optionale Projektbeschreibung.

## 1.1 Struktur

### Header  
Format:
```
Key: Value
```

### Directives  
Format:
```
directive value
```

Bekannte Directives:
- `default-port <number>`
- `scan-folder <path>`
- `file-root <path>`

### Variablen  
Format:
```
key = value
```

### Beschreibung  
Alles nach der ersten Zeile, die **weder** `:` **noch** `=` enthält, wird als
Beschreibung interpretiert.

## 1.2 Beispiel

```
Content-Type: application/json

default-port    5050
scan-folder     ./api
file-root       ./responses

projectName = "Mock API"

Dies ist ein Mock API Projekt.
```

---

# 2. API‑Dateien (`*.api`)

Eine `.api`‑Datei besteht aus mehreren **Request‑Blöcken**.

## 2.1 Aufbau eines Request‑Blocks

```
METHOD /path/{param}
Header-Key: Header-Value
Header-Key: Header-Value

STATUS [CONDITION] [file]
BODY
```

Zwischen Header‑Block und Varianten muss **eine Leerzeile** stehen.

Zwischen Varianten müssen **eine oder zwei Leerzeilen** stehen.

---

# 3. METHOD/PATH

Erlaubte Methoden:
```
GET, POST, PUT, DELETE, PATCH, HEAD, OPTIONS
```

Pfad kann Parameter enthalten:
```
/api/users/{id}
```

Parameter werden extrahiert und stehen als `routeParams` zur Verfügung.

---

# 4. Header

Format:
```
Key: Value
```

Header enden, sobald eine Leerzeile folgt.

Header können Variablen enthalten:
```
Content-Type: ${contentType}
```

---

# 5. Varianten

Eine Variante besteht aus:

1. Statuszeile  
2. Optionaler Condition  
3. Optionalem `file`‑Flag  
4. Body oder Dateiname

## 5.1 Statuszeile

Beispiele:
```
200
200 id=1
200 id=1 file
404
```

## 5.2 Condition

Erlaubte Formen:

### Gleichheit
```
id=1
```

### Liste
```
id in [1,2,3]
```

### Nicht‑Zahl
```
id not number
```

### File‑Flag
```
200 id=1 file
```

→ `file` wird **nicht** Teil der Condition  
→ `IsFile = true`

## 5.3 File‑Varianten

Format:
```
200 id=1 file
users/1.json
```

Der Body wird aus der Datei geladen:

- Pfad relativ zu `file-root`
- Variablen und Route‑Parameter werden ersetzt

---

# 6. Body

Der Body beginnt direkt nach der Statuszeile.

Der Body endet bei:

- neuer Statuszeile  
- neuer METHOD/PATH‑Zeile  
- zwei Leerzeilen  

Body kann beliebigen Text enthalten (JSON, XML, Plaintext).

---

# 7. Variablen

Variablen aus `api.settings` können im Body und in Headern verwendet werden:

```
${projectName}
```

Route‑Parameter können ebenfalls ersetzt werden:

```
{id}
```

---

# 8. Routing

## 8.1 Pfadmatching

Pfad wird segmentweise verglichen:

```
/api/users/{id}
```

matcht:

```
/api/users/42
```

→ `routeParams["id"] = "42"`

## 8.2 Condition‑Matching

Eine Variante matcht, wenn:

- Condition erfüllt ist  
- oder keine Condition existiert (Fallback)

---

# 9. Hot Reload

Der Server überwacht den Ordner `scan-folder` mit einem FileWatcher.

Events:
- `Changed`
- `Created`
- `Deleted`
- `Renamed`

Bei Änderungen:

1. Alle `.api`‑Dateien werden neu eingelesen  
2. Ressourcen werden ersetzt  
3. Engine wird neu erzeugt  
4. Routen werden ausgegeben  

---

# 10. PrintRoutes

Beim Start und nach jedem Reload werden alle Routen ausgegeben:

- Resource‑Name  
- Methode  
- Pfad  
- Varianten  
- Condition  
- File‑Name oder Body‑Preview (40 Zeichen, ohne Newlines)

Beispiel:

```
→ Variant 200  Condition: id=1  [file: users/1.json]
→ Variant 404  Condition: (no condition)  [body: {"error": "not found"}]
```

---

# 11. Fehlerbehandlung

Parserfehler werden ausgegeben als:

```
Error in file 'users.api' at line 12:
Message
>> Zeileninhalt
```

---

# 12. Beispiel‑API

```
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

# Ende der Spezifikation

