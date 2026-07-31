\# \*\*API Mock Server Specification (Version 1.1)\*\*



\*\*Author:\*\* Dmitri  

\*\*Purpose:\*\* Define a whitespace‑driven DSL and runtime behavior for a mock REST API server.



\\---



\# \*\*1. File Types\*\*



\## \*\*1.1 Project Settings File (`api.settings`)\*\*



A single file located in the project root.  

Defines global configuration, reusable variables, and project metadata.



\## \*\*1.2 Resource Definition Files (`\\\*.api`)\*\*



Each file defines one REST resource.  

Contains multiple HTTP operations (GET, POST, PUT, DELETE, …).  

Each operation may contain multiple response variants.



\\---



\# \*\*2. Top-Level Structure\*\*



\## \*\*2.1 Structure of `api.settings`\*\*



```

GLOBAL\\\_HEADERS

DIRECTIVES

VARIABLES



FREE\\\_TEXT

```



Sections are distinguished \*\*only by separators\*\*, not keywords.



\## \*\*2.2 Structure of `\\\*.api` resource files\*\*



```

METHOD PATH

HEADERS

STATUS \\\[CONDITION]

BODY



(blank line)



METHOD PATH

HEADERS

STATUS \\\[CONDITION]

BODY



...

```



Whitespace defines block boundaries.



\\---



\# \*\*3. Line Types and Separators\*\*



Each line type is identified by its separator.



\## \*\*3.1 Headers\*\*



```

Key: Value

```



Separator: colon  

Meaning: HTTP header.



\## \*\*3.2 Directives (only in `api.settings`)\*\*



```

key   value

```



Separator: one or more spaces.  

Meaning: project-level instruction.



Examples:



```

default-port    5050

scan-folder     ./api

file-root       ./responses

log             true

```



\## \*\*3.3 Variables\*\*



```

key = value

```



Separator: equals.  

Meaning: reusable variable.



\## \*\*3.4 Conditions (only in `\\\*.api`)\*\*



Conditions appear \*\*after the status code\*\* on the same line.



Examples:



```

200 id=1

200 id in \\\[1,2,3]

200 file

400 id not number

```



\### \*\*Special Condition: `file`\*\*



If the condition is exactly `file`, the \*\*body is interpreted as a filename\*\*, not JSON.



Example:



```

200 file

users/1.json

```



\## \*\*3.5 Bodies\*\*



Body begins immediately after the status line and continues until:



\* a blank line → end of variant

\* two blank lines → end of request block



\### \*\*Inline body\*\*



```

{

&#x20;   "id": 1,

&#x20;   "name": "alice"

}

```



\### \*\*File body (new rule)\*\*



```

200 file

users/1.json

```



The first line of the body is the filename.  

The server loads the file content and uses it as the response body.



\\---



\# \*\*4. Whitespace Rules\*\*



\## \*\*4.1 Inside a request block\*\*



One blank line separates response variants.



\## \*\*4.2 Between request blocks\*\*



Two blank lines separate different METHOD/PATH blocks.



\## \*\*4.3 Inside `api.settings`\*\*



Blank lines have no semantic meaning except separating free text.



\\---



\# \*\*5. Data Model\*\*



\## \*\*5.1 ProjectConfig\*\*



```

GlobalHeaders: Dictionary<string,string>

Directives: Dictionary<string,string>

Variables: Dictionary<string,string>

Description: string

```



\## \*\*5.2 ResourceConfig\*\*



```

ResourceName: string

Operations: List<OperationConfig>

```



\## \*\*5.3 OperationConfig\*\*



```

Method: string

Path: string

Variants: List<ResponseVariant>

```



\## \*\*5.4 ResponseVariant\*\*



```

StatusCode: int

Condition: string? (optional)

Headers: Dictionary<string,string>

Body: string? (inline JSON)

FileName: string? (if condition == "file")

```



\\---



\# \*\*6. Parsing Algorithm\*\*



\## \*\*6.1 Parsing `api.settings`\*\*



1\. Read file line-by-line.

2\. Ignore comments (`#`) and empty lines.

3\. If line contains `:` → header.

4\. Else if line contains `=` → variable.

5\. Else if line contains whitespace → directive.

6\. After last variable block → remaining text is free description.



\## \*\*6.2 Parsing `\\\*.api` resource files\*\*



1\. Detect `METHOD PATH` line.

2\. Read headers until encountering a non-header line.

3\. Read status line.

4\. Extract condition if present.

5\. Read body until blank line.

6\. If condition == `"file"` → first body line is filename.

7\. If next line is blank → new variant.

8\. If next two lines are blank → new request block.



\\---



\# \*\*7. Runtime Behavior\*\*



\## \*\*7.1 Route Matching\*\*



1\. Match HTTP method.

2\. Match path using variable extraction (`{id}`, `{version}`, etc.).

3\. Evaluate conditions:



&#x20;  \* First matching condition wins.

&#x20;  \* If no condition matches → use variant without condition.

4\. If no variant matches → 404.



\## \*\*7.2 Response Construction\*\*



1\. Apply global headers from `api.settings`.

2\. Apply operation headers.

3\. Apply variant headers.

4\. Substitute variables in:



&#x20;  \* paths

&#x20;  \* bodies

&#x20;  \* file names

5\. If condition == `"file"`:



&#x20;  \* Load file content from the filename in the body

&#x20;  \* Use file content as response body

6\. Return status + body.



\\---



\# \*\*8. Command-Line Interface Specification\*\*



\## \*\*8.1 Command Structure\*\*



```

api \\\[command] \\\[arguments]

```



\## \*\*8.2 Commands\*\*



\### \*\*8.2.1 `api`\*\*



Start server using `default-port` from `api.settings`.



\### \*\*8.2.2 `api <port>`\*\*



Start server on the specified port.



Rules:



\* `<port>` must be integer 1–65535.

\* Overrides `default-port`.



\### \*\*8.2.3 `api help`\*\*



Display help text.



Must include:



\* command list

\* usage examples

\* short explanation of `api.settings` and `.api` files



\### \*\*8.2.4 `api init`\*\*



Initialize a new project.



Creates:



\* `api.settings` with default content

\* `sample.api` with minimal resource definition



Must not overwrite existing files.



\\---



\# \*\*9. Error Handling\*\*



\* Missing METHOD/PATH → error

\* Status code not integer → error

\* File not found → skip variant, try next

\* Duplicate headers → last wins

\* Invalid separator → ignore line

\* Unmatched route → 404

\* Missing `default-port` when running `api` → error



\\---



\# \*\*10. Examples\*\*



\## \*\*10.1 Example `api.settings`\*\*



```

Content-Type: application/json

X-Project: MockAPI

X-Env: Dev



default-port    5050

scan-folder     ./api

file-root       ./responses

log             true



projectName = "User Management Mock"

author      = "Dmitri"

version     = "1.0.0"



This mock server simulates the User Management REST API.

It is used to test the frontend before backend integration.

```



\## \*\*10.2 Example `users.api`\*\*



```

GET /api/users/{id}

Content-Type: application/json



200 id=1 file

users/1.json



200 id=2 file

users/2.json



404

{

&#x20;   "error": "user not found"

}

```



\\---



\# \*\*End of Specification (v1.1)\*\*





