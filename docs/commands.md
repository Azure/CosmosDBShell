# Commands

Parameters with whitespace must be quoted. Escape character: `\`

In-shell example descriptions and `theme show` labels use the OS UI language when
translations are available, with English fallback for pending translations.
Executable examples, command names, and flags are not translated.

## Connection

### connect

Connect to a Cosmos DB account. Supports account key, Entra ID, managed identity, and DefaultAzureCredential.

```text
Usage: connect [-hint <ARG>] [-tenant <ARG>] [-authority-host <ARG>] [-mode <ARG>] [-managed-identity <ARG>] [-subscription <ARG>] [-resource-group <ARG>] connectionString

Arguments:
    connectionString    The account connection string or endpoint URL

Options:
    -hint               Pre-populate username for login prompt
    -tenant             Entra ID tenant ID to authenticate against
    -authority-host     Authority host URL (default: https://login.microsoftonline.com/)
    -mode               Connection mode: 'direct' (default) or 'gateway'
    -managed-identity   Client ID of a user-assigned managed identity
    -subscription       Azure subscription ID for ARM database and container operations
    -resource-group     Azure resource group name for ARM database and container operations
```

See [docs/connect.md](connect.md) for detailed credential flow documentation.

### disconnect

Disconnect the current connection.

```text
Usage: disconnect
```

## Diagnostics

### doctor

Run bounded, read-only checks without changing the connection, navigation, or settings.
`doctor` also works while disconnected. It reports observed results, not a guarantee
that every operation or partition is healthy.

```text
doctor
doctor --database MyDb --container Items
doctor --database MyDb --container Items --query --format json
doctor --arm --timeout 30
doctor who
doctor --who --database MyDb --container Items --query --format json
doctor --no-update-check
```

| Option | Behavior |
| ------ | -------- |
| `--database`, `--db` | Check this database instead of the current one. An explicit database does not inherit the current container. |
| `--container`, `--con` | Check this container in the explicit or current database. |
| `--query` | Read one query response page using `SELECT TOP 1 VALUE 1 FROM c`. Requires a container, consumes RUs, and returns no document data. |
| `--arm` | Require an ARM account read. If no context exists, opt into account discovery using the existing noninteractive Entra credential. |
| `--who` | Include known credential type, selected scope, and an explicit unassessed-write-access entry. `doctor who` is an alias. |
| `--no-update-check` | Skip the public GitHub release lookup. Other requested network checks still run. |
| `--timeout` | Overall network-check deadline, 1-120 seconds (default 20). Each check has a five-second limit. |
| `--format`, `-f` | Standard shell formats: `user`, `json`, `table`, or `csv`. Otherwise inherit the session format. |

Local checks report shell version, runtime, platform, and whether proxy environment
variables are present. Proxy values are never shown. The shell version uses the same
display version as `version`, including preview labels.

The `updates` check replaces the former `installation` entry. By default, it makes
one unauthenticated HTTPS request to `api.github.com/repos/Azure/CosmosDBShell/releases?per_page=100`,
including while disconnected from Cosmos DB. It runs after connection diagnostics,
with a five-second limit inside the overall `--timeout` budget. The response is capped
at 5 MiB; there are no retries, pagination, downloads, installation changes, or caching.
Only a fixed User-Agent is sent, not Cosmos credentials, resource names, or the installed
version. Normal HTTP networking exposes the client's network address to GitHub and
may use configured proxies. Use `--no-update-check` to disable this lookup, including
for offline or restricted environments. This does not disable Cosmos or ARM probes.

Versions are compared semantically, ignoring build metadata. Stable installations
consider only stable releases; preview installations also consider prereleases.
GitHub's prerelease flag is honored even for numeric tags such as `v1.1.209`.
A newer eligible version produces `WARN` / `update-available`, with a release-page
link and nullable `latestVersion` in JSON. It does not cause exit code 1. Otherwise,
`PASS` / `update-current` means no newer version was found among the checked releases,
not that every package-manager feed has been checked. Network or rate-limit failures,
invalid responses, unknown versions, exhausted budgets, or no eligible releases produce
`SKIP`; they never imply the installed version is current. Updates remain manual,
using the original installation method.

Connected checks resolve the account hostname and read account, database, or container
metadata through the existing SDK client. A metadata read does not prove item access
or Direct-mode replica connectivity. `--query` adds a bounded query probe, not a scan
or a write-permission test. Reported RUs include charges returned by completed probes;
they do not estimate charges for operations whose response was not observed.

ARM checks run automatically only when a context is already attached. Missing ARM
context is normally `SKIP`; failure of an automatic ARM check is `WARN`. With `--arm`,
an unavailable or failing ARM check is `FAIL`. Discovery is bounded and its result is
not attached to the shell. Key and emulator connections cannot acquire ARM context
just by specifying a subscription or resource group.

Credentials that may launch interactive authentication, including this shell's
`DefaultAzureCredential`, are not probed. Unknown credential types are also skipped
conservatively. Reconnect with Azure CLI or managed identity for these checks. An
explicit target, `--query`, or `--arm` makes this inability to probe a failure;
otherwise it is a warning. Doctor never starts a new login flow itself.

Results use `PASS`, `WARN`, `FAIL`, and `SKIP`. In the text format these verdicts use the
active theme's `success`, `warning`, `error`, and `muted` colors, so `--theme monochrome`,
redirection, and machine mode stay uncolored. DNS and data-plane probes on a connected
client are required. Failed prerequisites skip their dependent checks. Without a
connection, local checks still run; an explicitly requested remote target fails.
Credential-blocked access and requested query probes use `interactive-credential`
instead of a generic dependency failure. Text messages wrap within their column,
keeping continuation lines aligned beneath the message rather than the status.
Each check shows milliseconds and observed RUs. Wide terminals use separate numeric
columns; narrow terminals include these values in the message column. A final summary
counts all four verdicts and reports elapsed command time and total observed RUs.
Elapsed command time is measured separately, not summed from individual checks, and
excludes rendering. Local/unmeasured checks show `0 ms`; sub-millisecond probes can
also round down to zero. Unknown RU charges appear as `-`, not as a measured zero.
The command returns exit code 1 if any required check fails, otherwise 0. Invalid
arguments and caller cancellation follow the shell's existing error contract.

The `who` subcommand ignores case and surrounding whitespace, so `doctor WHO` is
equivalent to `doctor who`.
`doctor who` runs the normal checks and adds `identity`, `scope`, and `write-access`
entries. Known credential types (including `AccountKey` and `Emulator`) are reported
from connection metadata, not by invoking `whoami` or acquiring an additional token.
`PASS` on identity or scope means the configuration is known, not that a principal
or permission was verified. Unknown credential types and disconnected identity are
`SKIP`. Scope respects the current location and explicit database/container options;
resource names, principal IDs, and tenant IDs are omitted. Write access is always
`SKIP`: successful metadata/query/ARM reads never establish write permissions or
effective roles. The text format starts with `Doctor Who?`; JSON and MCP do not.

The `clock` check uses an RFC 1123 `Date` header from an already successful database,
container, query, or ARM response. It sends no additional requests. If multiple samples
exist, it uses the one with the shortest request interval. The server time is compared
with the local UTC midpoint of that interval, allowing half the interval plus one second
for uncertainty. An absolute offset exceeding five minutes plus that uncertainty is
`WARN` (`clock-skew`), otherwise `PASS` (`clock-within-tolerance`). Missing or invalid
headers yield `SKIP` (`clock-unavailable`), including disconnected runs and account-only
reads without another usable response. The account-read SDK API exposes no Date header.
This is not a trusted time source or proof of an authentication problem: proxies,
server clocks, and changes to local time during a probe can affect the estimate.

JSON has `schemaVersion: 1`, an aggregate `status`, a `summary`, and a `checks` array.
The additive `summary` fields are `pass`, `warn`, `fail`, `skip`, `durationMs`, and nullable
`requestCharge`. Each check
contains stable `id`, `status`, and `code` fields, a localized `message`, `durationMs`,
and nullable `requestCharge`, `credentialType`, `latestVersion`, `clockOffsetSeconds`, and
`clockUncertaintySeconds` fields. Only the `clock` entry populates clock values; a
positive offset means the response clock is ahead of the local clock.
`credentialType` is populated
only for a known identity entry. Parse IDs and codes, not message text. The same report
is returned for failing checks and over MCP.

#### Troubleshooting

- `dns-failed`: check DNS and private-endpoint resolution.
- `unauthorized`: check credential expiry and authentication configuration, then reconnect.
- `forbidden`: for `access`/`query`, check data-plane permissions at the selected scope and account network restrictions. For `arm`, check management-plane RBAC on the account or inherited resource-group/subscription scope; data-plane roles do not grant ARM access. A generic 403 does not identify a missing role.
- `unreachable` or `timeout`: check routing, proxy, and firewall settings. For Direct-mode failures, try gateway mode (`connect --mode gateway <endpoint>`, or startup `--connect-mode gateway`).
- `tls-failed`: check certificate trust and hostname configuration; do not disable certificate validation for non-emulator endpoints.
- `connection-refused`: check the endpoint port, service/emulator availability, and firewall or proxy routing.
- `connection-reset`: retry and check network stability and intermediaries.
- `proxy-authentication-required`: HTTP 407 requires proxy authentication, not Cosmos DB role changes.
- `credential-unavailable` / `authentication-failed`: check credential configuration or token acquisition, respectively. Neither proves a missing Cosmos DB role.
- `clock-skew`: check local time synchronization, considering that intermediary or server clocks can also affect the estimate.

Classification uses HTTP status codes, structured HTTP/socket errors, and known inner
exceptions, not exception message text. HTTP 408 is a timeout; HTTP 503 remains
`unreachable`. Exception traversal is bounded and ambiguous multi-error aggregates
are not attributed to an arbitrary inner failure. Raw exceptions remain omitted.

The report omits endpoints, account and target names, keys, tokens, connection strings,
proxy values, document data, and raw exception messages. It does not inspect role
assignments, scan port ranges, or independently validate emulator
certificates. Existing client TLS policy remains in effect. A timed-out SDK operation
that lacks cancellation support may finish in the background; doctor stops waiting
at the deadline and never disposes the shared client.

### whoami

Show the authenticated identity and credential type for the current connection.

For Microsoft Entra ID connections (interactive browser, device code, managed
identity, Visual Studio Code, static token, or `DefaultAzureCredential`) it
acquires a Cosmos DB access token and decodes the principal id, tenant id,
application id, user principal name, display name, and identity type from the
token claims. The token expiry is taken from the acquired token's metadata
(`ExpiresOn`) rather than the `exp` claim. The token signature is not validated;
the claims are used for local display only.

Account-key and emulator connections use a master key and have no Entra
identity, so only the credential type is reported.

```text
Usage: whoami [--format=<table|json|csv>]

Options:
    --format, -f    Output format: table (default), json, or csv
```

Data-plane RBAC role assignments are a control-plane concept and are not
reported. The default interactive report is rendered as a table; use
`--format json` or `--format csv` for machine-readable output. Redirected output
is written in the selected format (JSON by default, or `table`/`csv` when
`COSMOSDB_SHELL_FORMAT` or `--format` selects them). The
`COSMOSDB_SHELL_FORMAT` environment variable sets the default format. This
command is read-only.

### can-i

Probe whether the current identity can perform an action against a container
without mutating data.

```text
Usage: can-i <action> [--database=<name>] [--container=<name>] [--format=<table|json|csv>]

Arguments:
    <action>            The action to probe: read, query, write, or manage

Options:
    --database, -db     Target database name (defaults to the current database)
    --container, -con   Target container name (defaults to the current container)
    --format, -f        Output format: table (default), json, or csv
```

The probe issues a safe, non-mutating data-plane request and reports `allow`,
`deny`, or `indeterminate` based on the response:

- `read` — a point read of a random id.
- `query` — a minimal `SELECT TOP 1` query with a page size of 1.
- `write` — a delete of a random, almost-certainly-nonexistent id (non-mutating).
  A `deny` means no delete permission; an `allow` is a heuristic inference that
  write access is present.
- `manage` — cannot be probed on the data plane without a mutating or
  control-plane operation, so it is always reported as `indeterminate`.

Account-key and emulator connections use a master key and are reported as
`allow` with method `key`. Entra connections use method `probe` and include the
HTTP status code observed. The default interactive report is rendered as a
table; use `--format json` or `--format csv` for machine-readable output.
Redirected output is written in the selected format (JSON by default, or
`table`/`csv` when `COSMOSDB_SHELL_FORMAT` or `--format` selects them). The
`COSMOSDB_SHELL_FORMAT` environment variable sets the default format. This
command does not mutate data.

## Navigation

### ls

List databases, containers, or items.

```text
Usage: ls [-m <ARG>] [-f <ARG>] [filter]

Arguments:
    [filter]    Filter pattern (Optional)

Options:
    -max, -m    Maximum number of items returned when listing container items. Defaults to 100; use 0 or a negative value for no limit
    -format, -f Output format
    -database, -db
               Override database name (Optional)
    -container, -con
               Override container name (Optional)
    -key, -k    Match filter against this property when listing items in a container (Optional)
```

When `ls` is listing items from a container, it defaults to `100` items if `--max` is not specified. If the limit is hit at runtime, the shell prints a message telling you the results were limited. Use `--max <n>` to choose another limit or `--max 0` or a negative value to disable the limit.

`ls` always prints a summary line for how many results it found, and the line names the scope it listed: when listing databases it reports the database count (or `no databases found.`), when listing containers it reports the container count for the database (or `no containers found in database ...`), and when listing items it reports the item count for the container (or `no items found in container ...`). The summary makes it clear when a scope is genuinely empty versus when the listing simply returned nothing.

When listing databases or containers over an Azure Resource Manager (ARM) connection returns nothing at all, `ls` also prints a warning hint pointing at the most common non-empty causes (the connected identity may lack control-plane read access, or you may be connected to the wrong account). This avoids a silent empty result being mistaken for an empty account or database. Data-plane connections do not show this hint, since an empty result there is genuinely empty.

### cd

Change scope to database or container.

```text
Usage: cd [item]

Arguments:
    [item]      Database or container to select (Optional)

Examples:
    cd MyDb/MyContainer   # chain paths
    cd ..                 # go up
    cd                    # return to root
```

The Cosmos DB hierarchy has at most two levels (`/database/container`), so
paths that would resolve below `/database/container` are rejected. From
inside a container, plain names like `cd customers` do not navigate to a
sibling container; use `cd ../customers` or a fully qualified absolute path
such as `cd /MyDb/customers`. See [Navigation](navigation.md) for more.

### pwd

Show the current Cosmos DB location and the shell process's local working directory. This also works when disconnected.

```text
Usage: pwd
```

Examples:

```bash
pwd                    # Cosmos location: not connected
connect "AccountEndpoint=...;AccountKey=..."
pwd                    # Cosmos location: /
cd MyDb
pwd                    # Cosmos location: /MyDb
cd MyContainer
pwd                    # Cosmos location: /MyDb/MyContainer
```

Each call also prints `Local directory: <absolute path>`. Relative file paths, such as `export test.csv`, are resolved against that directory, independently of Cosmos DB navigation. `cd` changes the Cosmos DB location, not the local directory. With MCP, the directory is on the machine running the shell server, not necessarily the client machine.

Structured output retains `type`, `database`, `container`, and `currentLocation`, and adds `localDirectory`.

## Appearance

### theme

Inspect, switch, load, validate, save, edit, open, and reload shell color themes.

```text
Usage: theme [action] [name] [path] [-force] [-strict]

Arguments:
    [action]    What to do: current (default), list, show, use (alias: set),
                load, validate, save, edit, open, or reload
    [name]      Theme name (for show/use/save/edit) or a TOML path
                (for load/validate/edit)
    [path]      Optional path for save, load, or validate

Options:
    -force, -f  Overwrite an existing file when saving, or seed the
                built-in profile to a user file when editing
    -strict     Treat warnings as errors during validate
```

Examples:

```bash
theme list
theme show light
theme use light
theme load ./my-theme.toml
theme validate ./my-theme.toml
theme validate ~/.cosmosdbshell/themes
theme validate my-theme --strict
theme save my-theme --force
theme edit my-theme
theme open
theme reload
```

`theme edit` opens the named theme's TOML file in an external editor and reloads it when the editor exits. Built-in profiles have no editable file by default; pass `--force` to seed a copy under `~/.cosmosdbshell/themes` and edit that. `theme open` opens the user themes folder in your OS file browser.

`theme validate` parses a TOML file and reports warnings without registering it or switching the active theme. When the argument is a directory it validates every `*.toml` file in that directory and prints a per-file summary. With no argument it scans the user themes directory (`~/.cosmosdbshell/themes`). The validator collects every issue in a single pass so that multiple typos can be fixed at once, and suggests the closest valid token when an unknown color or modifier is used. It also warns on bracket cycles that have only one color or contain duplicates. Pass `--strict` to fail when any warnings are present. Color values must be empty or one ANSI 16 color name. Style values may combine modifiers with at most one ANSI 16 color.

In machine mode (including `--quiet`), successful validation keeps warnings on stderr and the structured result on stdout. Directory scans defer warnings until every file has been checked; failed scans emit one structured error on stderr, including each failing file's path and its errors or strict-mode warnings. Strict single-file failures likewise include the path and warning details in the structured error.

## Data Operations

### query

Execute SQL query.

```text
Usage: query [-m <ARG>] [-mx <ARG>] [-f <ARG>] [--bucket <ARG>]
             [--database <ARG>] [--container <ARG>] [--explain] query

Arguments:
    query       The query to execute

Options:
    --max, -m             Maximum number of items returned. Use 0 or a negative value
                          for no limit
    --metrics, -mx        Show query metrics (Display or File)
    --format, -f          Output format (json, table, csv)
    --bucket              The throughput bucket to use for the query
    --database, -db       The database to query against
    --container, -con     The container to query against
    --explain             Show the query execution plan (index usage and a
                          plain-language evaluation) instead of returning documents
```

`query` does not apply a default item limit. Use `--max <n>` to cap returned items when needed, or `--max 0` to disable the limit explicitly.

When called through MCP, `query` and container-item `ls` return one page at a time. `max` must be positive; omitted or non-positive values use the safe default of `100` items. The MCP result includes `continuationToken`; pass a non-null value back as the tool's `continuation` argument, with the same query and options, to retrieve the next page. A null token means there are no more pages, unless the result also sets `resultIncomplete`, which marks a truncated result that cannot be resumed. `continuation` is an MCP-only argument and is deliberately not a shell option, so interactive and scripted commands are unaffected and retain their existing multi-page behavior.

Some query shapes execute normally but cannot be resumed: vector `ORDER BY`, `ORDER BY RANK` relevance ranking, and `DISTINCT` projections whose execution plan cannot export a token never produce a continuation token. Whether a `DISTINCT` query is resumable is decided by its plan, not by the presence of an `ORDER BY` clause: `SELECT DISTINCT c.category FROM c ORDER BY c.category` is not resumable, while the scalar `SELECT DISTINCT VALUE c.category FROM c ORDER BY c.category` is. Such queries run to completion within the requested limit instead of failing. Because they cannot be paged, MCP calls keep reading the same query until the limit is reached rather than returning after one page. If the limit truncates the results, the shell reports that they cannot be resumed and the MCP result sets `resultIncomplete` to `true`; raise `--max`, use `--max 0` for no limit, or narrow the query to get the full result set.

#### Explain a query

`query "<sql>" --explain` reports how the query engine resolved the query rather than returning documents. When Cosmos DB returns index metrics, it shows whether the query performed a full scan or an index seek, lists the utilized and potential indexes, the index hit ratio, and the request charge. If index metrics are unavailable or unrecognized, the scan type is reported as unknown instead of assuming a full scan. A plain-language summary highlights confirmed full scans and recommends indexes to add.

```text
query "SELECT * FROM c WHERE c.city = 'Seattle'" --explain
```

To keep the cost low, `--explain` executes only the first page of the query (`MaxItemCount = 1`), so the reported metrics are an estimate based on that page. `--max` is ignored when `--explain` is supplied.


### print

Read one item by ID and its complete partition key using a point read, without a query fallback.

```text
Usage: print id key [--database <ARG>] [--container <ARG>]

Arguments:
    id          The ID of the item
    key         Complete partition key: a JSON scalar or an ordered JSON array

Options:
    --database, --db
                Override database name
    --container, --con
                Override container name
```

The key uses the same typed syntax as the positional `pk` in `patch` (and `--partition-key` in `rm`, `batch`, `sproc`, and `watch`). JSON scalar literals preserve their types; other text is a string. Hierarchical keys use a JSON array with every component in container path order. Objects, nested arrays, empty arrays, arrays with more than three components, and non-finite numbers are rejected. `print` also checks that the component count matches the container. Invalid input is reported separately from a valid key that addresses a missing item.

Examples inside Cosmos DB Shell:

```text
print product-680 680                           # Number 680
print product-680 '"680"'                       # String "680"
print customer-1001 '[1001,"customer-1001"]'
print order-42 '["tenant-1",680,true]'
print item-1 true                               # Boolean true
print item-1 '"true"'                           # String "true"
print item-1 null                               # Null
print item-1 '"null"'                           # String "null"
print item-1 '{}'                               # Undefined / missing partition-key property
print item-1 customer-1                         # String "customer-1"
```

The outer single quotes preserve the inner JSON double quotes. `"680"` alone does **not** preserve a JSON string literal: shell quoting is removed, so the key is parsed as a number. Unquoted numeric tokens are normalized by the shell, so quote text such as `'001'` to keep it as the string `"001"`. Invoking these commands from a host shell may require additional escaping; see [quoting and escaping](navigation.md). In MCP, the `key` argument is a string containing this value, for example `"680"`, `"\"680\""`, or `"[1001,\"customer-1001\"]"`; use the string `"null"` for a null key, not JSON null.

> **Note:** Earlier versions always treated this key as a string, so `print item-1 680` read string `"680"`. To address a string key that looks like a number, boolean, null, or JSON array, quote it as a JSON string, for example `print item-1 '"680"'`.

#### Undefined partition keys

Use the empty JSON object `{}` to address Cosmos DB's undefined partition-key value (`PartitionKey.None`). This is distinct from JSON `null` (`PartitionKey.Null`) and the strings `"none"` and `"undefined"`. In hierarchical keys, use `{}` for each missing component, for example `'["tenant-1",{}]'`.

The syntax applies to `print`, `patch`, `batch`, `sproc exec`, `rm --partition-key`, and `watch --partition-key`. Quote `{}` or a hierarchical JSON array in the interactive shell so it remains one argument. MCP callers pass the same syntax as a string.

When `mkitem`, `create item`, `import`, `replace`, or scan-based `rm` derives a partition key from item content and a configured path is absent, the command uses `PartitionKey.None`. Interactively, mutations warn before writing; bulk operations report a bounded summary count. Import displays a notice before its first affected write, then updates it with the final scheduled-write count. In machine mode (`--output json` or `csv`, `--quiet`, or `-c`), warnings for a redirected stderr are written to that file before the affected writes. Console-bound warnings for inferred-key mutations are emitted before the write as JSON Lines records on stderr; a final count uses a `warning-update` record, and any later structured error remains a separate valid JSON record. Other console-bound warnings are reported when the command finishes. Each warning goes to the stderr destination that was active when it was raised. Scan-based `rm` counts only matching delete candidates. Explicitly targeting `{}` does not warn, and reads never warn.

Undefined partition keys are supported for legacy, transitional, and exceptional data. For new data, follow Microsoft's [partition-key guidance](https://learn.microsoft.com/azure/cosmos-db/partitioning-overview#choose-a-partition-key): choose a stable, high-cardinality property and include a value on every item.

### mkitem

Create items in container (reads JSON from pipe).

```text
Usage: mkitem [-force] [data]

Arguments:
    [data]      JSON data for the item to create or upsert (Optional)

Options:
    -force, -upsert
               Create or replace items (upsert behavior)
    -database, -db
               Override database name (Optional)
    -container, -con
               Override container name (Optional)
```

When `--force` is specified, `mkitem` performs upsert behavior (create if missing, replace if existing).

### replace

Replace existing items in container (reads JSON from argument or pipe).

```text
Usage: replace [data] [-etag <ARG>] [-database <ARG>] [-container <ARG>]

Arguments:
    [data]      JSON object or array of objects to replace (Optional)

Options:
    -etag       Optional ETag for optimistic concurrency control (single item only)
    -database, -db
               Override database name (Optional)
    -container, -con
               Override container name (Optional)
```

`replace` derives the partition key from the item JSON and supports hierarchical partition key containers. A missing configured path is treated as an undefined component and produces a warning before mutation. The `--etag` option is only supported for single-object input because each item has its own ETag. `replace` fails when the target item does not already exist.

### patch

Apply a single partial update to an existing item, identified by `id` and partition key.

```text
Usage: patch op id pk path [value] [-etag <ARG>] [-database <ARG>] [-container <ARG>]

Arguments:
    op          Patch operation: set, add, replace, remove, or incr
    id          Item ID
    pk          Partition key value. Use a JSON literal for typed keys, or a JSON array for hierarchical partition keys.
    path        JSON path to the target field (must start with '/')
    [value]     Value for the operation (omit for 'remove')

Options:
    -etag       Optional ETag for optimistic concurrency control
    -database, -db
               Override database name (Optional)
    -container, -con
               Override container name (Optional)
```

#### Operations

|Op|Requires value|Behavior|
|-|-|-|
|`set`|Yes|Sets the field at `path`. Creates the field if it does not exist. Safest default for changing a value.|
|`add`|Yes|Cosmos JSON-Patch `add`. For object properties this looks like `set`. For array indices it inserts at the index, shifting existing elements. Use `/-` to append to the end of an array.|
|`replace`|Yes|Replaces the value at `path`. Fails if the field does not already exist.|
|`remove`|No|Deletes the field at `path`. Must not be given a `value`.|
|`incr`|Yes (numeric)|Adds the numeric value (positive or negative) to the existing numeric value at `path`. The target must be a number.|

The alias `increment` is also accepted for `incr`.

#### Value typing

The `value` argument is parsed as JSON when it looks like a JSON literal. Otherwise it is sent as a plain string. This makes typed values feel natural in the shell:

|You write|Sent as|
|-|-|
|`active`|`"active"` (string)|
|`42`|`42` (number)|
|`3.14`|`3.14` (number)|
|`true` / `false`|boolean|
|`null`|JSON null|
|`"hello world"`|`"hello world"` (string with spaces)|
|`'{"x":1}'`|object `{ "x": 1 }`|
|`'[1,2,3]'`|array `[1, 2, 3]`|

Quoting rules follow the shell: wrap values that contain spaces or shell metacharacters in quotes. Use single quotes around JSON object/array literals so the shell does not try to interpret them.

The `pk` argument follows the same JSON-literal typing for numbers, booleans, and null. Use `'{}'` for an undefined value. For hierarchical partition keys, pass the key components as a JSON array, for example `'["tenant-1",{}]'`.

#### Examples

```bash
patch set order-42 customer-7 /status active
patch set order-42 '["tenant-1","customer-7"]' /status active
patch set order-42 customer-7 /count 42
patch set order-42 customer-7 /name "Ada Lovelace"
patch incr order-42 customer-7 /viewCount 1
patch incr order-42 customer-7 /stock -2
patch remove order-42 customer-7 /oldField
patch add order-42 customer-7 /tags/0 urgent      # inserts "urgent" at index 0, shifting existing tags right
patch add order-42 customer-7 /tags/- archived    # appends "archived" to the end of the tags array
patch replace order-42 customer-7 /profile/email "ada@example.com"
patch set order-42 customer-7 /name "Ada Lovelace" --etag="<etag-from-read>"
```

#### Errors

- Missing item: `Item '<id>' not found.`
- ETag mismatch when `--etag` is supplied: `Item '<id>' was modified since it was last read (ETag mismatch).`
- `replace` against a missing field, or `incr` against a non-numeric field, surfaces a Cosmos `BadRequest` with the underlying reason.
- `remove` with a `value` argument is rejected up front.
- `incr` with a non-numeric value is rejected up front.

### batch

Execute multiple write operations against a single partition key as one atomic Cosmos DB transactional batch. Either run a batch in a single call, or build one up statefully across several commands. Every operation in a batch must share the same partition key, execution requires between 1 and 100 operations, and if any operation fails the entire batch is rolled back. A pending stateful batch may be empty until operations are added. For more than 100 operations, or operations across partition keys that may succeed independently, use [`bulk`](#bulk), which accepts the same operation JSON.

```text
Usage: batch subcommand [data] [--partition-key <ARG>] [-database <ARG>] [-container <ARG>]

Arguments:
    subcommand  The action to perform: run, begin, add, execute, cancel, status, or show
    [data]      Batch operations as a JSON array, or a single operation as a JSON object (Optional)

Options:
    --partition-key, --pk
               The partition key shared by every operation in the batch. Required for `run` and `begin`; the stateful `add`, `execute`, `cancel`, `status`, and `show` subcommands use the active batch's partition key.
    -database, -db
               Override database name (Optional)
    -container, -con
               Override container name (Optional)
```

#### Subcommands

|Subcommand|Description|
|-|-|
|`run <json> --partition-key <pk>`|Parse a JSON array of operations and execute them atomically in a single call. Also reads piped input.|
|`begin --partition-key <pk>`|Start a stateful batch bound to a partition key, database, and container.|
|`add <json>`|Queue one operation (JSON object) or several (JSON array) onto the active batch.|
|`execute` (`exec`, `commit`)|Commit the queued operations atomically and clear the active batch.|
|`cancel` (`abort`)|Discard the active batch without executing it.|
|`status`|Report the active batch target, partition key, and a compact list of queued operations.|
|`show`|Print the queued operations as a JSON array (the same shape accepted by `run`/`add`).|

When a stateful batch is active the prompt shows a `[batch:N]` indicator, where `N` is the number of queued operations.

In interactive user output, `status` uses a compact table while `show` always prints the full queued-operation JSON. Use `--output json`, redirection, or a pipeline to obtain the structured JSON result from `status`.

#### Operation schema

Each operation is a JSON object with an `op` field:

|Operation|Shape|
|-|-|
|`create`|`{"op":"create","item":{...}}`|
|`upsert`|`{"op":"upsert","item":{...}}`|
|`replace`|`{"op":"replace","id":"1","item":{...}}` (the `id` is optional when `item.id` is present)|
|`delete`|`{"op":"delete","id":"3"}`|
|`patch`|`{"op":"patch","id":"1","operations":[{"op":"set","path":"/name","value":"x"}]}`|

Patch sub-operations use the same `op`/`path`/`value` shape and semantics as the [`patch`](#patch) command (`set`, `add`, `replace`, `remove`, `incr`). Patch values are typed JSON values, for example `"value":"active"`, `"value":42`, or `"value":true`.

#### Result

In interactive user output, `batch run` and `batch execute` print a concise outcome with the operation count and request charge. Their full result is emitted as a JSON summary when using `--output json`, redirection, a pipeline, or MCP:

```json
{
  "success": true,
  "statusCode": 200,
  "requestCharge": 12.34,
  "operationCount": 2,
  "operations": [
    { "index": 0, "op": "create", "statusCode": 201, "id": "a", "etag": "..." },
    { "index": 1, "op": "delete", "statusCode": 204, "id": "b" }
  ]
}
```

When the batch fails, `success` is `false`, the failing operation reports its own status code, and the remaining operations report `424` (Failed Dependency) because the transaction was rolled back.

#### Examples

```bash
batch run '[{"op":"create","item":{"id":"1","pk":"a"}},{"op":"delete","id":"2"}]' --partition-key a
echo '[{"op":"upsert","item":{"id":"3","pk":"a"}}]' | batch run --partition-key a

batch begin --partition-key a
batch add '{"op":"upsert","item":{"id":"3","pk":"a"}}'
batch add '{"op":"patch","id":"3","operations":[{"op":"set","path":"/status","value":"done"}]}'
batch status
batch show       # prints the queued operations as a JSON array
batch execute
```

#### Errors

- Missing `--partition-key` for `run` or `begin` is rejected up front.
- `add`, `execute`, or `cancel` with no active batch: `No batch is in progress. Start one with 'batch begin'.`
- `begin` while a batch is already active: `A batch is already in progress. Run 'batch execute' or 'batch cancel' first.`
- More than 100 operations is rejected before any call to Cosmos DB.
- A transactional failure prints a one-line message, returns a result summary with `success` set to `false` and per-operation status codes, and rolls back every operation.

### bulk

Execute many **independent** write operations with bounded concurrency. `bulk` uses the same operation JSON and subcommands as [`batch`](#batch), with different execution semantics:

During write execution, human-readable output shows progress about every two seconds, including processed/total operations, successes, failures, elapsed seconds, average processing rate, and observed RU charge. The progress line is updated in place and removed when the command finishes. Updates continue while writes are waiting; unchanged counts do not by themselves indicate a stalled job. Validation, selection, confirmation, and journal verification happen before this execution progress starts. Progress appears only when standard output is a terminal; quiet mode, structured output, shell or operating-system output redirection, operating-system pipes, and MCP calls do not emit it. Within an in-shell `|` pipeline, an earlier stage still shows progress on the terminal; it is erased before the next stage runs and is never part of the piped data. See [ingestion sizing and limitations](ingestion.md) for planning guidance and emulator measurements.

| | `batch` | `bulk` |
|-|-|-|
| Partition keys | One per batch (`--partition-key`) | Per operation `partitionKey`, or `--partition-key` as a default |
| Size | 1-100 operations | Streamed files for `run`; stateful jobs capped at 10,000 operations and 64 MiB of canonical JSON |
| Atomicity | All operations succeed or all roll back | Each operation succeeds or fails on its own; nothing is rolled back |
| Execution | One transactional request | Up to `--concurrency` requests in flight |

```text
Usage: bulk subcommand [data] [options]

Arguments:
    subcommand  run, patch, delete, begin, add, execute, cancel, status, or show
    [data]      For run and add: operations as a JSON array or object, or a path
                to a JSON array or JSON Lines file. Also reads piped input.

Options:
    --where                       For patch and delete: Cosmos SQL predicate over alias c.
    --operations                  For patch: JSON array of 1-10 patch operations.
    --partition-key, --pk         Default partition key for delete and patch operations.
    --database, --db              Target database (defaults to the navigation context).
    --container, --con            Target container (defaults to the navigation context).
    --concurrency, --max-parallelism
                                  Maximum in-flight writes (default 16, positive integer).
    --max-items                   For patch and delete: maximum number of selected items.
    --max-ru                      Positive observed RU budget for this invocation.
    --dry-run                     Validate or select without sending writes.
    --yes, -y                     Approve writes; required in scripts and non-interactive use.
    --continue-on-error           Keep scheduling writes after an operation fails.
    --etag                        For patch and delete: use each item's _etag as ifMatch.
    --save                        For patch and delete: write the generated operations to a new file.
    --journal                     Record attempts and outcomes; resume skips succeeded writes.
    --retry-uncertain             Also retry writes whose earlier outcome is unknown.
```

Options are validated by whether they were supplied, even when a boolean value is explicitly `false`. For example, `bulk status --dry-run=false` is rejected because `status` does not support `--dry-run`.

#### Subcommands

|Subcommand|Description|
|-|-|
|`run <json-or-file>`|Validate every operation, then execute them. Also reads piped input.|
|`patch --where <predicate> --operations <json>`|Select matching items and apply the same patch to each item.|
|`delete --where <predicate>`|Select matching items and delete each item.|
|`begin [--partition-key <pk>]`|Start a stateful bulk job bound to a database and container, with an optional default partition key.|
|`add <json-or-file>`|Validate and queue one operation (JSON object) or several (JSON array or file).|
|`execute` (`exec`, `commit`)|Execute the queued operations. The job is cleared only if every operation succeeds.|
|`cancel` (`abort`)|Discard the active bulk job.|
|`status`|Report the target, default partition key, queued operation count, earlier outcomes, and up to 100 operations.|
|`show`|Print the queued operations in canonical form, which `bulk run` accepts.|

When a stateful job is active, the prompt shows `[bulk:N]`. Connecting or disconnecting discards it, like a pending batch.
`bulk status` shows succeeded, failed, and uncertain outcome counts in both the interactive table and JSON. Interrupted write intents count as uncertain.

#### Operation schema

Operations use the [batch operation schema](#operation-schema) with two optional additions:

|Field|Description|
|-|-|
|`partitionKey`|The item's complete partition key: a scalar, or a JSON array for hierarchical keys. Use `{}` for an undefined component and `null` for a JSON null value. Required for `delete` and `patch` unless `--partition-key` is supplied. For `create`, `upsert`, and `replace`, the key is read from `item`; a supplied value or default must match it.|
|`ifMatch`|An ETag for `replace`, `delete`, or `patch`. The write fails with `412` if the item changed. Rejected for `create` and `upsert`; use `replace` for conditional item updates so a missing or concurrently deleted item is not recreated.|

```json
{"op":"upsert","item":{"id":"1","tenantId":"t1","name":"Ada"}}
{"op":"delete","id":"2","partitionKey":"t2"}
{"op":"patch","id":"3","partitionKey":["t3","west"],"ifMatch":"\"etag\"","operations":[{"op":"set","path":"/schemaVersion","value":2},{"op":"remove","path":"/legacyField"}]}
```

IDs must be nonempty strings. Patch operations are limited to 1-10 per item and apply atomically to that item; paths must start with `/`. `remove` fails if the property does not exist. Operations on the same item run in list order; operations on different items can complete in any order.

`--partition-key` defaults beginning with `[`, `{`, or `"` must be valid JSON. Encode a literal string as a JSON string if it starts with one of these characters. Ambiguous scalar values such as `001` remain string keys.

#### Examples

```bash
bulk run '[{"op":"upsert","item":{"id":"1","pk":"a"}},{"op":"delete","id":"2","partitionKey":"b"}]' --yes
echo '[{"op":"delete","id":"1"},{"op":"delete","id":"2"}]' | bulk run --partition-key a --yes
bulk run operations.jsonl --concurrency 32 --journal operations.journal --yes

bulk delete --where "c.expired = true" --dry-run
bulk delete --where "c.expired = true" --max-items 500 --etag --yes

bulk begin --partition-key supplier-42
bulk add '{"op":"patch","id":"order-1","operations":[{"op":"set","path":"/status","value":"done"}]}'
bulk add '{"op":"delete","id":"order-2"}'
bulk status
bulk execute --yes
```

#### Query-driven migrations: plan, review, apply

`patch` and `delete` run `SELECT c.id, c._etag, <partition-key paths> FROM c WHERE (<predicate>)`, generate one operation per row, and validate the whole selection before writing. Missing partition-key components are preserved as undefined, separately from `null`. The predicate is inserted as written; it is a Cosmos SQL predicate, not an `UPDATE` statement.

With `--save`, the generated operations are written to a new JSON Lines file that `bulk run` accepts. This separates planning from applying:

```bash
bulk patch --where "c.tenantId = 'supplier-42' AND c.schemaVersion = 1" --operations '[{"op":"set","path":"/schemaVersion","value":2},{"op":"remove","path":"/legacyField"}]' --etag --dry-run --save migration.jsonl
bulk run migration.jsonl --journal migration.journal --yes
```

The saved file is the reviewed snapshot: rerunning it targets the same items even after earlier writes change which items match the predicate. With `--etag`, any item changed after selection fails with `412` instead of being overwritten. `--save` never overwrites an existing file, and an incomplete selection or failed final flush deletes the partial file.

#### Journals and resuming

`--journal <file>` records each write intent before the write is sent, then its outcome. The journal is bound to the account endpoint, the container's resource ID, and a hash of the canonical operation list, so it cannot be reused with different operations or a recreated container. The journal is opened exclusively for the duration of the run, preventing concurrent use on Windows and Linux. Read or copy it only after the run finishes. Rerunning the same operations with the same journal:

- skips operations that succeeded;
- retries operations that definitively failed, such as throttled (`429`), conflicting, or missing items;
- holds back operations whose outcome is unknown — sent before an interruption, a timeout, or a server error — and reports them as failed and `uncertain`. Later writes for that same item ID and partition key are also held back to preserve ordering; unrelated items can continue. Retrying them blindly could, for example, apply an `incr` twice. Inspect or reconcile them, or pass `--retry-uncertain` when the operations are idempotent or use `ifMatch`.

A torn final journal line from a crash is discarded only after the complete header and preceding records have been validated. Unrelated or mismatched files are rejected without modification. Journal format version 2 checksums every outcome and validates resumed outcomes against the operation list before any write; older journal versions are rejected rather than resumed without integrity checks. Other damage is rejected rather than guessed around. For `--where`, `--journal` requires `--save`; resume with `bulk run <saved-file> --journal <file>`, because a new selection can match different items. A stateful job keeps outcomes in memory the same way, so running `bulk execute` again after a partial failure retries only failed operations. Stateful retries must keep the same journal choice as the first execution: if a journal was supplied, reuse its original path; if none was supplied, retries remain in-memory only. Adding, changing, or omitting a journal after writes have started is rejected. After a journaled execution records any outcomes, `bulk add` is rejected to keep the journal's operation list unchanged.

If another shell resumes the same journal between stateful execution attempts, subsequent retries respect its newer recorded successes and uncertain outcomes rather than replaying them. Successful writes retained by the original shell after a journal write failure are persisted on retry before later operations run or the job is cleared. Recovery matches the original write attempt and does not overwrite a newer unresolved attempt from another shell.

After a journal write or flush fails, no further records are appended during that execution. Started writes are still settled and stateful outcomes retained, so reopening the original journal can recover its torn tail before retrying.

#### Limits, failures, and output

- All input is validated before any write. `run`, `patch`, and `delete` spool operations to a private temporary file that is deleted when the command ends. Stateful `begin`/`add` jobs retain operations in memory and are limited to 10,000 operations and 64 MiB of canonical UTF-8 JSON. An `add` that exceeds either limit is rejected in full, leaving the existing job unchanged. Use `bulk run <file>` for larger jobs.
- By default, the first failed write stops scheduling new writes; `--continue-on-error` keeps unrelated items going, but later writes to the same item ID and partition key wait for a retry after any failed or uncertain write. This preserves operation order across retries. Started writes are always awaited and reported, including after cancellation. Cancellation, journal write errors, and unexpected execution failures return an incomplete summary with settled counts while preserving the original error classification; cancellation never reports success.
- `--max-ru` counts the container metadata read, selection pages, and completed writes for the current invocation. No new request starts once it is reached; requests already in flight can exceed it. Local journal skips still proceed when the metadata read reaches the budget, so a fully completed journal can be resumed without a budget error or new writes. A budget stop returns exit code `6`. Resume writes only with the same journal supplied to the original run: creating a new journal cannot identify earlier successes and can replay non-idempotent writes. Without the original journal, reconcile completed writes before retrying. If the budget was exhausted during selection before any writes began, no execution journal was opened; increase the budget and select again.
- `--max-items` limits selected items and caps the requested query page size when below 1,000; `selectionLimited` reports that more items may match.
- `--dry-run` validates and selects without writing. Selection reads consume RUs. It cannot check service-side conditions such as missing fields or permissions.
- Writes are individual point operations with response bodies disabled, not transactional batches or SDK bulk execution. SDK retry handling for throttling still applies, and higher concurrency does not add provisioned RU/s.
- Interactive runs show progress every two seconds. The result contains `operationCount`, `attempted`, `succeeded`, `failed`, `skipped`, `uncertain`, `requestCharge`, `dryRun`, `resultIncomplete`, `budgetExceeded`, `selectionLimited`, `success`, and up to 20 `errors`. Incomplete or failed runs return a nonzero exit code; use `--journal` for every outcome.
- Saved plans and journals contain item IDs, partition keys, ETags, and operation values (including upsert documents). Store them securely and delete them when no longer needed.
- Numeric partition keys use the Cosmos SDK's double-precision representation, including when an integer is supplied. Store keys that require exact large-integer precision as strings, and supply a JSON string key. Canonical plans preserve the original JSON digits but cannot override the SDK's numeric precision limits.
### rm

Remove items from container.

```text
Usage: rm pattern [options]

Arguments:
    pattern     Pattern for items to remove

Options:
    --database, --db
                Database containing the items to remove
    --container, --con
                Container containing the items to remove
    --key, -k   Property name to match the pattern against (defaults to partition key)
    --dry-run   Preview how many items would be deleted without deleting them
    --partition-key, --pk
                Restrict removal to one complete logical partition key
    --etag      Delete only if the item's current ETag matches (exact id and partition key only)
```

Examples:

- `rm test-*` deletes every item whose partition key starts with `test-`.
- `rm *` also matches items whose configured partition-key path is missing.
- `rm test-* --dry-run` reports how many items match without deleting anything.
- `rm tmp-* --key=id --partition-key=customer-42 --dry-run` counts matching items only in the `customer-42` logical partition.

Pattern-based and piped removals show progress about every two seconds in human-readable output: items scanned, items deleted (or that would be deleted in a dry run), elapsed seconds, and observed RU charge. The progress line is updated in place and removed when the command finishes. Unscoped deletes scan the whole container before deleting, so the scanned count stops rising while the deleted count catches up. Items are deleted one at a time. Progress appears only when standard output is a terminal; quiet mode, structured output, output redirection, operating-system pipes, and MCP calls suppress it without changing the result.

#### Partition-key scoping

`--partition-key` (alias `--pk`) restricts both the dry run and the deletion to a single logical partition. It uses the same typed parsing as `patch` and `batch`: JSON scalars keep their type (`--pk=7` targets the number `7`, `--pk='"7"'` targets the string `"7"`), `{}` targets an undefined value, and hierarchical keys are passed as a JSON array (`--pk='["tenant-1",{}]'`). The value must supply every component of the container's partition key; a prefix of a hierarchical key is rejected. Piped items outside the partition are skipped.

Piped items may be projections, so `rm` does not infer an undefined key for a piped item that omits a partition-key path; such items are skipped. To delete piped items from the undefined partition, scope the command explicitly, for example `--partition-key '{}'`.

#### Deleting a single item safely

When the pattern is an exact id (no `*` or `?`), `--key=id` is set, and `--partition-key` is supplied, `rm` targets exactly one item with a point read or point delete on `(id, partitionKey)` instead of scanning the container. The dry-run result keeps the `count` and adds the item's `id`, `partitionKey`, and current `etag`:

```text
rm order-123 --key=id --partition-key=customer-42 --dry-run
```

```json
{ "type": "item", "count": 1, "dryRun": true, "partitionKey": "customer-42", "id": "order-123", "etag": "\"00000000-0000-0000-0000-000000000000\"" }
```

Pass that ETag to `--etag` to delete the item only if it has not changed since the dry run. ETags contain double quotes, so wrap the value in single quotes:

```text
rm order-123 --key=id --partition-key=customer-42 --etag '"00000000-0000-0000-0000-000000000000"'
```

The condition is enforced by Cosmos DB (`If-Match`). If the item was updated or recreated after the dry run, the command fails with `Item '<id>' was modified since it was last read (ETag mismatch). The item was not deleted.` and nothing is retried. A dry run with `--etag` reports the same mismatch without deleting anything.

`--etag` is rejected before any deletion when the pattern contains wildcards, `--key=id` is missing, input is piped, the value is empty, or `--partition-key` is omitted.

### export

Stream items from a container to a local file. A `.csv` file name (case-insensitive) writes CSV; any other file name writes a single indented JSON array, the same document shape the Azure Databases extension for VS Code imports and exports. `--format` does not change the file contents. JSON Lines output is not supported. JSON export streams incrementally. CSV spools documents to a private temporary file to compute the complete column set, keeping only the column names and current record in memory. Allow enough temporary disk space for the JSON spool as well as the destination export. The CSV separator follows the `COSMOSDB_SHELL_CSVSEP` environment variable (default `;`). Non-object query results are written to a column with an empty header by default; set `COSMOSDB_SHELL_CSV_SCALAR_COLUMN` to name it. Mixed object and non-object results include both object property columns and the scalar column. If its header conflicts with an object property, export fails instead of combining their values. Scalar CSV exports cannot be imported as items without supplying item IDs and any required partition keys.

All formats write to a temporary file in the destination directory and move it into place only after successful completion. An existing destination requires `--force` and is preserved if reading, writing, or cancellation interrupts the export. Temporary files are removed on normal completion and handled failures; an abrupt process termination can leave an unfinished destination-directory temporary file. Once `--max` items have been emitted, no further query pages are requested.

```text
Usage: export <file> [options]

Arguments:
    file                 Destination file path.

Options:
    --db, --database     Source database (defaults to the current navigation context).
    --con, --container   Source container (defaults to the current navigation context).
    --query, -q          SELECT query whose results are exported (default: SELECT * FROM c).
    --max, -m            Maximum number of items to export. 0 means no limit.
    --format, -f         Command result format: user, json, csv, or table.
                         Does not change the exported file.
    --force              Overwrite the destination file if it already exists.
```

Examples:

- `export items.json` exports every item in the current container as a JSON array.
- `export active.json --query="SELECT * FROM c WHERE c.status = 'active'"` exports a filtered subset.
- `export snapshot.json --force` replaces any existing file.
- `export items.csv` exports as CSV with one column per top-level property (nested values are written as compact JSON).
- `export items.json --format=csv` writes a JSON array file and presents the export summary as CSV.

Normal output shows a readable summary with the number of items written, the absolute destination path, and the total RU charge. Relative destination paths are resolved against the local working directory shown by `pwd`, not the current Cosmos DB location. The structured result's `file` field retains the path supplied to the command. `--format=json`, `--format=csv`, and `--format=table` change only this command result, not the exported data. When `--format` is omitted, the result inherits the shell's output settings.

### import

Successful imports display a readable summary in normal output mode. `--format=json`, `--format=csv`, and `--format=table` select the command-result presentation; they do not change how the input file is read. When `--format` is omitted, the result inherits the shell's output settings.

Human-readable output shows progress about every two seconds: completed item counts, imported/failed counts, elapsed seconds, average processing rate, and observed write RU charge. The progress line is updated in place and removed when the command finishes. Updates continue while reads or writes are waiting. Dry runs report offline validation counts instead. Because input is streamed without a counting pass, import does not report a total, percentage, or ETA. Progress appears only when standard output is a terminal; quiet mode, structured output, output redirection, operating-system pipes, and MCP calls suppress it without changing the final result. See [ingestion sizing and limitations](ingestion.md) for planning guidance and emulator measurements.

Invalid result formats are rejected before accessing the target container or writing items. Diagnostics for JSON object sequences and CSV records use physical start-line numbers; JSON arrays use 1-based item indexes. Non-object roots in an object sequence are rejected before their contents are loaded.

Bulk-load items from a JSON, JSON Lines, or CSV file into a container. A `.csv` extension selects CSV. For every other file, import detects the structure from its contents: a top-level `[` selects an array of items (the format the Azure Databases extension for VS Code imports and exports); otherwise it reads a single object or a sequence of objects. Sequences support JSON Lines, multiple objects on one line, and objects spanning several lines, without commas between objects or an enclosing array. No `--legacy` flag is needed, regardless of the filename extension. Malformed JSON, non-object items, and trailing garbage still fail import. Default mode is `insert`; pass `--mode=upsert` to replace items that already exist. For CSV, the header row defines property names and every value is imported as a string; the CSV separator follows `COSMOSDB_SHELL_CSVSEP` (default `;`). Empty headers with empty cells are ignored; a value under an empty header fails import with its line and column instead of being silently discarded. All formats are read incrementally rather than loading the complete file into memory. CSV supports quoted separators, escaped quotes, and multiline fields; malformed records abort the import with their physical start line. When an imported item omits a configured partition-key path, Cosmos DB infers an undefined value. Interactively and when stderr is redirected, import displays a notice before the first affected write, then reports one final bounded warning counted from writes scheduled. Machine mode with console stderr emits the pre-write notice and final count as JSON Lines warning and `warning-update` records. Invalid partition-key values are reported as per-item failures; `--continue-on-error` continues with subsequent rows. Earlier writes are not rolled back, so use `--dry-run` first when the entire file must be validated before any writes.

```text
Usage: import <file> [options]

Arguments:
    file                          Source file path.

Options:
    --db, --database              Target database (defaults to the current navigation context).
    --con, --container            Target container (defaults to the current navigation context).
    --mode                        Write mode: insert (default) or upsert.
    --format, -f                  Command result format: user, json, csv, or table.
                                  Does not change how the input file is read.
    --concurrency                 Maximum in-flight writes (default: 16; positive integer).
                                  Use 1 for sequential writes in file order.
    --partition-key, --pk         For CSV import, the partition key path. Nested paths
                                  (e.g. /address/city) nest the matching column.
    --continue, --continue-on-error
                                  Continue importing after individual item failures.
    --dry-run                     Validate file syntax and item IDs offline; no writes or target access.
                                  Does not check target partition keys, permissions, conflicts,
                                  or other service constraints.
```

Examples:

- `import items.json` inserts every item from a JSON file containing an array of items or a single item.
- `import items.json --concurrency=32` allows up to 32 writes in flight.
- `import items.json --concurrency=1` writes sequentially in file order.
- `import items.jsonl` automatically reads a JSON Lines file; multiple objects per line are also accepted.
- `import items.json --format=csv` reads the JSON input and presents the import summary as CSV.
- `import items.csv` imports a CSV file, mapping each header column to a string property.
- `import items.csv --partition-key=/address/city` nests the `city` column under `address` for a nested partition key. If a scalar column already occupies an intermediate path segment (for example an `address` column), the import fails with a conflict error rather than silently overwriting it.
- `import items.json --mode=upsert --continue-on-error` upserts items and keeps going on per-item failures.
- `import items.json --dry-run` validates file syntax and item IDs offline without writing anything; useful before a real run, but not a guarantee that the target will accept the items.

Imports keep up to 16 writes in flight by default without loading the entire file. `--concurrency` controls this bound; it must be a positive integer. Completion order is not guaranteed when concurrency exceeds 1. Use `--concurrency=1` when repeated IDs must be processed in file order (especially with upsert), or when exact sequential stop-on-error behavior is required. Higher concurrency can hide network latency but does not increase provisioned RU/s or avoid throttling; Cosmos SDK retry handling remains unchanged. Dry runs only validate input and do not start writes.

By default, the first observed write failure stops scheduling new writes. Already-started writes are awaited and included in the final success/failure counts and request charge; they may succeed after the failure. With `--continue-on-error` the command keeps going after per-item *write* failures (for example a Cosmos write that throws) and the final summary reports how many items succeeded and how many failed. Parse and validation errors (invalid JSON, non-object rows, CSV partition-key conflicts) always stop scheduling writes, even with `--continue-on-error`, and in-flight writes are awaited before the error is returned. Cancellation is passed to both input reads and writes, and the command waits for started writes to settle before returning. Earlier writes are never rolled back. The command exits with an error status if any items failed.

Write failures and input parse/read failures retain a structured import result, including `imported`, `failed`, and observed write `requestCharge`. `failed` counts failed writes, not unread or malformed records. Failed results also include `error` and `exitCode`, classified from the input failure that stopped the import or, otherwise, the first observed write failure. Only that representative error is retained, keeping results bounded for large imports. In machine mode the result is carried in the JSON error envelope on stderr; MCP returns it as `result` with `isError: true`. Human-readable output reports the summary and representative error.

#### Dry-run validation scope

`--dry-run` is always offline, even when connected or given `--database`/`--container`. It makes no target requests and performs no writes. It checks input syntax, object records, CSV structure/mapping, and each item's `id`: a non-empty string of at most 1023 UTF-8 bytes containing neither `/` nor `\`. Unicode IDs are allowed; the limit is measured in bytes, not characters. Local validation failures stop the dry run with a non-zero exit status, even with `--continue-on-error`.

Dry runs do **not** validate the target container's partition-key definition or values, permissions, existing-ID conflicts, or other service constraints such as item-size limits. In particular, a property named `pk` cannot be validated as a partition key without knowing the target definition. Missing partition-key properties are not necessarily invalid because Cosmos DB supports undefined keys. Passing the dry run is not a promise that a real import will succeed.

Dry-run results set `imported: 0`, `failed: 0`, `requestCharge: 0`, and `dryRun: true`. The additional `validated` field counts records that passed local validation before completion or the first error; `validationScope: "offline"` and `targetValidated: false` state the limits explicitly. These fields are also present in failed dry-run results and MCP responses. Normal imports retain their existing result shape.

### watch

Tail the change feed of a container, printing new and modified items as they arrive. Also available as `tail`.

```text
Usage: watch [-from-beginning] [-partition-key <ARG>] [-max <ARG>] [-interval <ARG>] [-format <ARG>] [-database <ARG>] [-container <ARG>]

Options:
    -from-beginning, -b
               Replay the change feed from the beginning of the container instead of from now
    -partition-key, -pk
               Scope the change feed to a single partition key (Optional)
    -max, -m   Stop after this many changes (Optional)
    -interval, -i
               Seconds between change feed polls; defaults to 1 (Optional)
    -format, -f
               Output format for the printed items (Optional)
    -database, -db
               Override database name (Optional)
    -container, -con
               Override container name (Optional)
```

By default `watch` starts from now and follows the container, printing each change as highlighted JSON until you press Ctrl+C. Use `--from-beginning` to replay existing items first, `--partition-key` to scope the feed to one partition, and `--max` to stop automatically after a number of changes. Use `--interval` to change how long the shell waits between polls once it has caught up (default 1 second; values below 0.1 are clamped to avoid hammering the container). The change feed surfaces creates and updates (not deletes). This command is interactive and streaming, so it is not exposed over MCP.

Machine mode (`--quiet`, `--output json`, `--output csv`, or default execute-and-quit output) requires a positive `--max`. Changes are collected and emitted as the final result rather than streamed to stdout. An unbounded machine-mode watch fails before opening the change feed; interactive mode still supports following until Ctrl+C.

On a local emulator, intentional waits between polls do not count toward the 10-second inactivity timeout. A stalled request still times out and disconnects; Ctrl+C remains a normal way to stop watching.

```bash
watch
watch --from-beginning
watch --partition-key=myKey --max=100
watch --interval=5
watch --database=MyDB --container=Products
```

## Scripting

### exec

Execute a command or script determined at runtime (statement).

```text
Usage: exec <expression> [argument ...]

Arguments:
    expression    Evaluates to a command name or a script path
    [argument]    Optional arguments passed to the executed command/script
```

Notes:

- If `expression` evaluates to an existing file path, it is executed as a `.csh` script.
- Arguments use direct-command shell-word and option syntax, including short options, `--name=value`, `--name:value`, and quoted or computed values. Built-in commands bind options normally; functions and scripts receive option-shaped words as positional text.

Examples:

```bash
$script = {path: "myscript.csh"}
exec $script.path arg1 arg2

exec "info" --db=mydb --con=mycontainer

for $file in (dir "*.csh") { exec $file.path }
```

### edit

Open a local file (for example a `.csh` script) in an external editor and wait for the editor to close. The file is created if it does not already exist. Pair it with `exec` to edit and then run a script.

```text
Usage: edit <path>

Arguments:
    path        The file to edit (created if it does not exist)
```

Examples:

```bash
edit deploy.csh   # open in $EDITOR (or platform default)
exec deploy.csh   # run the script you just edited
```

The editor is resolved from `$VISUAL`, then `$EDITOR`, then a platform default (`notepad` on Windows, `nano` elsewhere). GUI editors must block until the file is closed (for example by setting `$VISUAL` to `code --wait`), otherwise the command returns immediately. `edit` requires an interactive terminal and is rejected when input is piped or running under a script.

## Management

Database and container management commands prefer Azure Resource Manager when an ARM context is attached (Entra ID connections, optionally specifying `--subscription` and `--resource-group` for explicit account targeting). The account name is inferred from the endpoint. Account-key, emulator, and static-token connections do not attach ARM context, so these commands automatically fall back to the Cosmos DB data plane and use the connection's existing credentials.

`mkdb` / `create database` and `mkcon` / `create container` return `type`, `id`,
`created`, and `outcome` in structured results:

| Backend result | `created` | `outcome` | Human-readable status |
| --- | --- | --- | --- |
| Data plane: newly created (HTTP 201) | `true` | `created` | Created database/container |
| Data plane: existing resource reused (HTTP 200) | `false` | `existing` | Using existing database/container |
| ARM: successful create-or-update | `null` | `createdOrUpdated` | Created or updated database/container |

Data-plane replay preserves the existing resource rather than recreating it; incompatible
partition keys and other service errors still fail. ARM retains its create-or-update
behavior and can update an existing resource. Its API does not distinguish creation
from update, so `null` means unknown, not `false`. The shell does not infer creation
from a preflight existence check.

### mkdb

Create database.

```text
Usage: mkdb name [options]

Arguments:
    name        The database name to create

Options:
    --scale     Provision shared throughput: manual (m) or auto
    --ru        Shared RU/s (autoscale maximum in auto mode)

Examples:
    mkdb MyDatabase
    mkdb SharedDatabase --scale=auto --ru=1000
    mkdb SharedManual --scale=manual --ru=400
```

Omitting both options creates a database **without shared throughput**, on both provisioned and serverless accounts. On provisioned accounts, provision throughput on its individual containers with `mkcon` or `create container`. This does not change the account to serverless.

On provisioned accounts, specifying either `--scale` or `--ru` opts into **shared database throughput**. The mode defaults to autoscale when only `--ru` is supplied, and RU/s defaults to 1000 when only `--scale` is supplied. For example, `mkdb SharedDatabase --scale=auto --ru=1000` retains the previous shared autoscale default. Omitted options do not remove shared throughput from an existing database.

On serverless accounts, explicit `--scale` or `--ru` options produce an actionable error. ARM connections detect this before sending the creation request. Data-plane connections omit throughput on the first request when neither option is supplied; explicit options are rejected when the service reports unsupported serverless throughput. If a database already exists and either option was supplied, the data-plane path reads its throughput to detect serverless and reject the unsupported options. Existing provisioned databases retain their throughput on data-plane connections; ARM connections retain their create-or-update behavior.

### mkcon

Create container.

```text
Usage: mkcon name partition_key [unique_key] [options]

Arguments:
    name            The container to create
    partition_key   The partition key path. For hierarchical partition keys, use comma-separated paths such as /tenantId,/userId,/sessionId
    [unique_key]    Comma-separated paths for one composite unique-key constraint (optional)

Options:
    --scale         Throughput mode: manual (m) or auto (default)
    --ru            Max RU/s (default: 1000)
    --unique_key_policy  JSON string defining independent and composite unique-key constraints

Examples:
    mkcon Products /categoryId
    mkcon Orders /customerId,/orderId
```

Unlike `mkdb`, container creation on provisioned accounts still defaults to dedicated autoscale throughput with a maximum of 1000 RU/s. On serverless accounts, omit both options: data-plane connections retry without throughput when the service rejects the default throughput, and ARM connections omit it directly. Explicit `--scale` or `--ru` options are rejected on serverless accounts.

Use `--full-text-policy` with `mkcon` or `create container` to specify the container policy as a quoted JSON object:

```text
mkcon Products /tenantId --database=ExampleShop --full-text-policy='{"defaultLanguage":"en-US","fullTextPaths":[{"path":"/description","language":"en-US"}]}'
```

Provide `defaultLanguage` and a non-empty `fullTextPaths` array of `path`/`language` objects. This option is separate from `--index_policy`, which can specify `fullTextIndexes` for the same paths. Use the exact service language codes and check the [Cosmos DB full-text search requirements](https://learn.microsoft.com/azure/cosmos-db/gen-ai/full-text-search), including preview enrollment and regional availability for additional languages. The shell does not enable account features.

The option applies only to new containers on data-plane connections. An existing container is not modified; use `info` to inspect its policy. The ARM route rejects this option because its create-or-update operation does not guarantee create-only behavior.

`create database` follows the `mkdb` defaults; `create container` follows the `mkcon` defaults.

Use `--unique_key_policy` on either container creation command to define more than
one unique-key constraint. Each `uniqueKeys` entry is independent; multiple paths
in a single entry constrain the combination. For example, this makes `/sku`
unique independently of the `/supplier` and `/externalCode` combination within
each logical partition:

```text
mkcon Products /tenantId --database=ExampleShop --unique_key_policy='{"uniqueKeys":[{"paths":["/sku"]},{"paths":["/supplier","/externalCode"]}]}'
```

In MCP, pass the same JSON **as a string** in the `unique_key_policy` tool
argument. Do not combine it with the legacy `unique_key` positional argument,
whose comma-separated paths still define one composite constraint. A policy
can contain up to 10 constraints and 16 paths in total.

Unique-key policies are creation-only. If you supply a policy and the container
already exists, the command reports an error instead of updating or recreating
it. ARM checks for an existing container before sending its create-or-update
request; avoid concurrent creation attempts for the same name because this
check is not atomic.

### rmdb

Remove database.

```text
Usage: rmdb name [force] [options]

Arguments:
    name        The database to remove
    [force]     Skip the interactive shell prompt when `true`. MCP still requires explicit user confirmation. (Optional)

Options:
    --dry-run   Preview the deletion without deleting the database
```

### rmcon

Remove container.

```text
Usage: rmcon name [force] [options]

Arguments:
    name        The container to remove
    [force]     Skip the interactive shell prompt when `true`. MCP still requires explicit user confirmation. (Optional)

Options:
    --database, --db
                Database containing the container to remove
    --dry-run   Preview the deletion without deleting the container
```

### create

Create item, container, or database.

```text
Usage: create item [name] [partition_key] [-force]

Arguments:
    item            Object type: item, container, or database
    [name]          JSON data for item, or container/database name (Optional)
    [partition_key] Partition key for container (Optional)

Options:
    -force, -upsert
                    Create or replace items when creating an item (upsert behavior)
    --scale         Database/container throughput mode: manual (m) or auto
    --ru            Database/container RU/s (autoscale maximum in auto mode)
```

`create database MyDatabase` creates a database without shared throughput. Specify `--scale` or `--ru` to provision shared database throughput, for example `create database SharedDatabase --scale=auto --ru=1000`. Container creation retains its default dedicated autoscale throughput (1000 RU/s maximum) on provisioned accounts. See [mkdb](#mkdb) and [mkcon](#mkcon) for defaults and serverless behavior.

### delete

Delete item, container, or database.

```text
Usage: delete item pattern [options]

Arguments:
    item        Object type: item, container, or database
    pattern     Items/container/database to delete

Options:
    --database, --db
                Database to target for item/container deletes (forwarded to rm/rmcon)
    --container, --con
                Container to target for item deletes (forwarded to rm)
    --dry-run   Preview the deletion without applying it
```

The `--dry-run` flag is forwarded to the underlying `rm`, `rmcon`, or `rmdb` operation, so `delete item test-* --dry-run` previews the affected items without deleting them.

### index

Manage the indexing policy of a container through subcommands. Aliased as `indexpolicy`.

```text
Usage: index subcommand [paths ...] [-mode <ARG>] [-automatic <ARG>] [-database <ARG>] [-container <ARG>]

Arguments:
    subcommand  show, add, remove, or set
    [paths]     One or more index paths (for add/remove), or a full indexing policy JSON document (for set)

Options:
    -mode, -m   Indexing mode for 'set' (consistent or none)
    -automatic, -a
                Automatic indexing flag for 'set' (true or false)
    -database, -db
                Override database name (Optional)
    -container, -con
                Override container name (Optional)
```

#### Subcommands

|Subcommand|Behavior|
|-|-|
|`show`|Reads and returns the current indexing policy as JSON.|
|`add <path...>`|Adds one or more paths to the included paths. Existing paths are left untouched, and any matching excluded path is removed.|
|`remove <path...>`|Removes one or more paths from both the included and excluded paths.|
|`set`|Updates the indexing policy. Pass `--mode` (`consistent` or `none`, case-insensitive) and/or `--automatic` to patch the current policy, or provide a full indexing policy JSON document to replace it.|

Paths use the Cosmos DB indexing path syntax, for example `/address/*` or `/name/?`.
These paths can be passed unquoted; the trailing `?` is preserved. Successful policy
readback confirms the configured metadata, not whether an emulator implements the
corresponding index-performance behavior.

#### Examples

```bash
index show
index add /address/*
index add /address/* /name/?
index remove /address/*
index set --mode=consistent --automatic=true
index set '{"indexingMode":"consistent","automatic":true,"includedPaths":[{"path":"/*"}],"excludedPaths":[]}'
```

### schema

Infer the schema of a container from a small, bounded sample. The command returns the
partition key path(s), an indexing policy summary, an estimated document count, and the
field types inferred from the sample. It is read-only and uses a bounded sampling query
along with a container metadata read, making it a cheap way for agents and users to
discover a container's structure without re-sampling or guessing field names.

```text
Usage: schema [-sample <ARG>] [-fields-only] [-database <ARG>] [-container <ARG>]

Options:
    -sample, -s Maximum number of documents to sample (1-100, default 20)
    -fields-only, -short
                Return only sampledDocuments and inferred fields without reading container metadata
    -database, -db
                Override database name (Optional)
    -container, -con
                Override container name (Optional)
```

By default the command targets the current container. Use `--database` and `--container`
to target a specific resource. The `--sample` value is clamped to the range 1-100 so the
discovery query stays bounded both server-side and in the client.

Inferred fields use dot notation for nested objects (for example `address.city`). Each
field lists the distinct JSON types observed (`string`, `number`, `boolean`, `object`,
`array`, or `null`) and the number of sampled documents in which the field was present.
The `indexingPolicy` summary contains `indexingMode`, `automatic`, `includedPaths`,
`excludedPaths`, `compositeIndexes`, `spatialIndexes`, and `vectorIndexes`.

#### Examples

```bash
schema
schema --sample=50
schema --fields-only
schema --short
schema --database=MyDB --container=Products
```

`--fields-only` (alias `--short`) skips the container metadata read and returns only
`sampledDocuments` and `fields`. This is useful when only field names and observed JSON
types are needed and a smaller CLI or MCP result is preferred.

Short output:

```json
{
    "sampledDocuments": 20,
    "fields": [
        { "path": "id", "types": ["string"], "presence": 20 },
        { "path": "price", "types": ["null", "number"], "presence": 18 }
    ]
}
```

Abbreviated sample output (the `indexingPolicy` summary is omitted for brevity):

```json
{
  "database": "MyDB",
  "container": "Products",
  "partitionKeyPaths": ["/category"],
  "documentCountEstimate": 1280,
  "sampleSize": 20,
  "sampledDocuments": 20,
  "fields": [
    { "path": "id", "types": ["string"], "presence": 20 },
    { "path": "category", "types": ["string"], "presence": 20 },
    { "path": "price", "types": ["number"], "presence": 18 }
  ]
}
```

### throughput

View or change the provisioned throughput (RU/s) of a database or container through subcommands.

```text
Usage: throughput subcommand [ru] [-database <ARG>] [-container <ARG>]

Arguments:
    subcommand  show, set, manual, or autoscale
    [ru]        Throughput in RU/s (manual RU/s for set/manual, maximum RU/s for autoscale)

Options:
    -database, -db
                Override database name (Optional)
    -container, -con
                Override container name (Optional)
    -yes, -y, -force
                Skip the confirmation prompt before applying a change (Optional)
    -dry-run    Preview the change without applying it (Optional)
```

By default the command targets the current scope: the container when in a container, otherwise the database. Use `--database` and `--container` to target a specific resource.

#### Subcommands

|Subcommand|Behavior|
|-|-|
|`show`|Reads and returns the current throughput as JSON, including the mode (`manual`, `autoscale`, or `none`), provisioned RU/s, autoscale maximum, and minimum.|
|`set <RUs>`|Sets manual throughput to the given RU/s. Alias of `manual`.|
|`manual <RUs>`|Switches to manual provisioning at the given RU/s.|
|`autoscale <maxRUs>`|Switches to autoscale with the given maximum RU/s.|

Structured results for `show` and throughput changes include `isReplacePending`: `true` means the service reports a replacement is pending, `false` means it explicitly reports no pending replacement, and `null` means the service omitted the status or returned an unrecognized value. The field is supported on both data-plane and Azure Resource Manager connections. A successful write or a matching RU/s value alone does not establish that a replacement is complete; use `throughput show` to check the latest reported state.

Throughput changes apply to the resource's own provisioned throughput. Containers inside a shared-throughput database, and serverless accounts, have no dedicated throughput to change.

Throughput values are validated before the request is sent: manual RU/s must be at least 400 and a multiple of 100, and autoscale maximum RU/s must be at least 1000 and a multiple of 1000.

Switching between `manual` and `autoscale` is a mode migration. Over an Azure AD (token) connection this is performed automatically. Over a key-based (data-plane) connection the SDK cannot migrate modes, so a mode switch is rejected with guidance to use a token connection, the Azure portal, Azure CLI, or PowerShell; changing the RU/s value within the current mode still works.

Write operations (`set`, `manual`, `autoscale`) ask for confirmation before applying, because throughput changes can affect your bill. Pass `--yes` (`-y`/`--force`) to skip the prompt. The prompt is also skipped automatically in non-interactive contexts (MCP, script execution, or piped input).

Pass `--dry-run` with a write subcommand to preview the change without applying it. The command reads the current throughput and reports the current vs. planned mode and RU/s as JSON (and a table interactively); no write is performed and no confirmation is required. Only the `current` object includes `isReplacePending`, because the plan has not been submitted.

#### Examples

```bash
throughput show
throughput set 4000
throughput manual 4000
throughput autoscale 10000
throughput set 4000 --yes
throughput autoscale 10000 --dry-run
throughput show --database MyDatabase --container MyContainer
```

### ttl

View or change the time-to-live (TTL) of a container through subcommands.

```text
Usage: ttl subcommand [seconds] [-analytical] [-database <ARG>] [-container <ARG>]

Arguments:
    subcommand  show, set, on, or off
    [seconds]   Time-to-live in seconds for the set subcommand (must be positive)

Options:
    -analytical, -a
                Target the analytical store TTL instead of the default item TTL (Optional)
    -database, -db
                Override database name (Optional)
    -container, -con
                Override container name (Optional)
```

The command operates on a container. By default it targets the current container. Use `--database` and `--container` to target a specific container.

#### Subcommands

|Subcommand|Behavior|
|-|-|
|`show`|Reads and returns the current TTL configuration as JSON. `status` is `disabled` (items never expire), `no-default` (TTL is on but items expire only when they carry their own `ttl` property), or `enabled` (items expire after `defaultTimeToLiveSeconds`).|
|`set <seconds>`|Enables TTL with a positive default expiration in seconds.|
|`on`|Enables TTL with no container default (equivalent to a default TTL of `-1`); only items with their own `ttl` property expire.|
|`off`|Disables TTL so items never expire.|

The seconds value is validated before the request is sent: `set` requires a positive number, and `show`, `on`, and `off` reject a seconds argument.

#### Analytical store TTL

Pass `--analytical` (or `-a`) to operate on the container's analytical store TTL instead of the default item TTL. The analytical store must be supported by the account.

|Subcommand|Behavior with `--analytical`|
|-|-|
|`show`|Returns the analytical status (`disabled` or `enabled`) and `analyticalTimeToLiveSeconds`.|
|`set <seconds>`|Retains analytical data for a positive number of seconds.|
|`on`|Enables the analytical store with indefinite retention (a TTL of `-1`).|
|`off`|Disables the analytical store.|

#### Examples

```bash
ttl show
ttl set 86400
ttl on
ttl off
ttl show --database MyDatabase --container MyContainer
ttl show --analytical
ttl set 2592000 --analytical
ttl on --analytical
ttl off --analytical
```

### conflict

View or change the conflict resolution policy of a container through subcommands.

```text
Usage: conflict subcommand [-mode <ARG>] [-path <ARG>] [-procedure <ARG>] [-database <ARG>] [-container <ARG>]

Arguments:
    subcommand  show or set

Options:
    -mode, -m   Conflict resolution mode: lastWriterWins or custom (Optional)
    -path, -p   Resolution path for lastWriterWins mode, for example /_ts (Optional)
    -procedure, -proc, -sproc
                Stored procedure id that resolves conflicts for custom mode (Optional)
    -database, -db
                Override database name (Optional)
    -container, -con
                Override container name (Optional)
```

The command operates on a container. By default it targets the current container. Use `--database` and `--container` to target a specific container.

#### Subcommands

|Subcommand|Behavior|
|-|-|
|`show`|Reads and returns the current policy as JSON, including the mode (`LastWriterWins` or `Custom`), the resolution path (last-writer-wins), and the resolution stored procedure (custom).|
|`set`|Updates the policy. Pass `--mode` to choose `lastWriterWins` or `custom`. For last-writer-wins pass `--path` to name the property that decides the winner (defaults to `/_ts`). For custom pass `--procedure` to name the stored procedure that resolves conflicts. Options that are not supplied keep their current value.|

`--path` applies only to last-writer-wins mode and `--procedure` applies only to custom mode; combining them with the wrong mode is rejected before the request is sent.

Conflict resolution policies only take effect on accounts configured for multi-region writes.

When an existing custom policy has no resolution stored procedure, `conflict show` reports that conflicts require manual resolution.

#### Examples

```bash
conflict show
conflict set --mode lastWriterWins --path /_ts
conflict set --mode custom --procedure resolveConflicts
conflict show --database MyDatabase --container MyContainer
```

### sproc

Manage JavaScript stored procedures on a container through subcommands.

```text
Usage: sproc subcommand [name] [value] [-partition-key <ARG>] [-force] [-database <ARG>] [-container <ARG>]

Arguments:
    subcommand  list, show, exists, create, exec, edit, or delete
    [name]      The stored procedure id
    [value]     A JavaScript file (for create) or a JSON array of arguments (for exec)

Options:
    -partition-key, -pk
                Partition key used to target a partition when executing (required for exec)
    -force, -f  Replace the stored procedure if it already exists (create)
    -database, -db
                Override database name (Optional)
    -container, -con
                Override container name (Optional)
```

#### Subcommands

|Subcommand|Behavior|
|-|-|
|`list`|Lists the stored procedures in the current container. The interactive table shows id, last modified, and body size; the structured JSON result contains `id`, `lastModified`, `etag`, and `bodyLength` for each.|
|`show <name>`|Returns the body of a stored procedure.|
|`exists <name>`|Returns a boolean indicating whether a stored procedure exists. The boolean result can be used directly in `if` and `while` conditions.|
|`create <name> <file>`|Creates a stored procedure from a JavaScript file. The body can also be piped in. Pass `--force` to replace an existing one.|
|`create <name>`|With no file or piped body, seeds a sample stored procedure, opens it in an external editor, and prompts to create or discard on exit. Interactive sessions only; scripts must pass a file. The `sproc` command is not available over MCP.|
|`exec <name> [params]`|Executes a stored procedure. `params` is a JSON array of arguments, and `--partition-key` selects the target partition.|
|`edit <name>`|Opens an existing stored procedure body in an external editor and saves it on exit. Fails if the stored procedure does not exist; use `create` to add a new one. Interactive sessions only; not available over MCP or from scripts.|
|`delete <name>`|Deletes a stored procedure.|

#### Examples

```bash
sproc list
sproc show myProc
sproc exists myProc
sproc create myProc ./myProc.js
sproc create myProc ./myProc.js --force
sproc create myProc
sproc edit myProc
sproc exec myProc '["param1", "param2"]' --partition-key pk1
sproc delete myProc
```

Stored procedures are a Cosmos DB for NoSQL feature. The `sproc` command operates on the current container, the same scope as `index`.

### udf

Manage JavaScript user-defined functions (UDFs) on a container through subcommands.

```text
Usage: udf subcommand [name] [value] [-force] [-database <ARG>] [-container <ARG>]

Arguments:
    subcommand  list, show, exists, create, edit, or delete
    [name]      The user-defined function id
    [value]     A JavaScript file (for create)

Options:
    -force, -f  Replace the user-defined function if it already exists (create)
    -database, -db
                Override database name (Optional)
    -container, -con
                Override container name (Optional)
```

#### Subcommands

|Subcommand|Behavior|
|-|-|
|`list`|Lists the user-defined functions in the current container. The interactive table shows id and body size; the structured JSON result contains `id`, `etag`, and `bodyLength` for each.|
|`show <name>`|Returns the body of a user-defined function.|
|`exists <name>`|Returns a boolean indicating whether a user-defined function exists. The boolean result can be used directly in `if` and `while` conditions.|
|`create <name> <file>`|Creates a user-defined function from a JavaScript file. The body can also be piped in. Pass `--force` to replace an existing one.|
|`create <name>`|With no file or piped body, seeds a sample user-defined function, opens it in an external editor, and prompts to create or discard on exit. Interactive sessions only; scripts must pass a file. The `udf` command is not available over MCP.|
|`edit <name>`|Opens an existing user-defined function body in an external editor and saves it on exit. Fails if the user-defined function does not exist; use `create` to add a new one. Interactive sessions only; not available over MCP or from scripts.|
|`delete <name>`|Deletes a user-defined function.|

#### Examples

```bash
udf list
udf show myFunc
udf exists myFunc
udf create myFunc ./myFunc.js
udf create myFunc ./myFunc.js --force
udf create myFunc
udf edit myFunc
udf delete myFunc
```

User-defined functions are a Cosmos DB for NoSQL feature invoked from within queries. The `udf` command operates on the current container, the same scope as `index`. Like `sproc` and `trigger`, it is restricted from MCP and must be run manually in the shell.

### trigger

Manage JavaScript triggers on a container through subcommands.

```text
Usage: trigger subcommand [name] [value] [-type <ARG>] [-operation <ARG>] [-force] [-database <ARG>] [-container <ARG>]

Arguments:
    subcommand  list, show, exists, create, edit, or delete
    [name]      The trigger id
    [value]     A JavaScript file (for create)

Options:
    -type, -t   Trigger type for create: pre or post (required for create)
    -operation, -op
                Operation the trigger fires on: all, create, replace, delete, or update (default: all)
    -force, -f  Replace the trigger if it already exists (create)
    -database, -db
                Override database name (Optional)
    -container, -con
                Override container name (Optional)
```

#### Subcommands

|Subcommand|Behavior|
|-|-|
|`list`|Lists the triggers in the current container. The interactive table shows id, type, operation, and body size; the structured JSON result contains `id`, `triggerType`, `triggerOperation`, `etag`, and `bodyLength` for each.|
|`show <name>`|Returns the body of a trigger.|
|`exists <name>`|Returns a boolean indicating whether a trigger exists. The boolean result can be used directly in `if` and `while` conditions.|
|`create <name> <file>`|Creates a trigger from a JavaScript file. The body can also be piped in. `--type` selects `pre` or `post`, `--operation` selects the operation (defaults to `all`), and `--force` replaces an existing one.|
|`create <name> --type <pre\|post>`|With no file or piped body, seeds a sample trigger, opens it in an external editor, and prompts to create or discard on exit. `--type` is still required. Interactive sessions only; scripts must pass a file. The `trigger` command is not available over MCP.|
|`edit <name>`|Opens an existing trigger body in an external editor and saves it on exit, preserving the trigger type and operation. Fails if the trigger does not exist; use `create` to add a new one. Interactive sessions only; not available over MCP or from scripts.|
|`delete <name>`|Deletes a trigger.|

#### Examples

```bash
trigger list
trigger show myTrigger
trigger exists myTrigger
trigger create myTrigger ./myTrigger.js --type pre --operation create
trigger create myTrigger ./myTrigger.js --type post --operation all --force
trigger create myTrigger --type pre
trigger edit myTrigger
trigger delete myTrigger
```

Triggers are a Cosmos DB for NoSQL feature. Pre-triggers and post-triggers are invoked when item operations opt in to them. The `trigger` command operates on the current container, the same scope as `index`. Like `sproc` and `udf`, it is restricted from MCP and must be run manually in the shell.

## Utilities

### az

Execute Azure CLI command.

```text
Usage: az [args]

Arguments:
    [args]      Arguments to pass to az (Optional)
```

### echo

Print message; useful to pipe text/JSON.

```text
Usage: echo message

Arguments:
    message     The message to print
```

### cat

Display file contents.

```text
Usage: cat [path]

Arguments:
    [path]      File path to view (Optional)
```

### dir

List files and directories in the local file system.

```text
Usage: dir [-d <ARG>] [-r] [-l] [filter]

Arguments:
    [filter]        File name pattern filter (Optional, default: *)

Options:
    -directory, -d  The directory to list files from (Optional, default: current directory)
    -recursive, -r  List files recursively in subdirectories
    -list, -l       Show file names only (simple list format)
```

Notes:

- If you pass a directory path as the positional argument and omit `--directory`, it is treated as the directory to list (filter becomes `*`).
- The JSON result is an array of entries with: `name`, `path`, `isDirectory`, `size`, `lastModified`.

### jq

Command-line JSON processor.

```text
Usage: jq [args]

Arguments:
    [args]      Arguments to pass to jq (Optional)
```

### filter

Native JSON filter and transformation command. Uses the built-in filter
expression language, a small jq-inspired subset designed for shell-safe JSON
shaping. The full grammar and semantics are documented in
[filter-v1-spec.md](./filter-v1-spec.md).

```text
Usage: filter expression

Arguments:
    expression  Filter expression to evaluate against piped JSON input
```

Notes:

- `filter` requires piped JSON input.
- Results stay structured JSON in the shell pipeline, so `filter` composes
  cleanly with later commands (for example `filter ... | ftab`).
- `filter` is not a full jq implementation. If you need jq features that v1
  does not implement (regex, `reduce`, `def`, `|=`, multi-result `,`, etc.),
  use the external `jq` command when it is installed.

#### Quick reference

| Construct | Meaning |
|---|---|
| `.` | The current input |
| `.name` / `."Volcano Name"` / `.["Volcano Name"]` | Property access |
| `.name?` | Optional property access — returns `null` instead of erroring on a wrong type |
| `.[0]` | Array index access |
| `.[]` | Array iteration (materialized to a JSON array at the top level) |
| `.foo[0]?`, `.[]?` | Optional index / iteration |
| `a | b` | Pipe — evaluate `b` against the result of `a` |
| `==` `!=` `<` `<=` `>` `>=` | Comparison operators producing booleans |
| `+` `-` `*` `/` `%` `**` | Arithmetic on numbers (`**` is power, right-associative); unary `-`/`+` also work |
| `&&` `\|\|` `^` `!` | Logical and / or / xor / not (`&&` and `\|\|` short-circuit) |
| `[expr, ...]` | Array constructor; each expression sees the current input |
| `{id, status}` | Object shorthand — equivalent to `{id: .id, status: .status}` |
| `{id: .id, "item-id": .id}` | Explicit object construction with identifier or string keys |
| `length` | Length of array, object, string, or `null` (number and boolean raise a runtime error) |
| `keys` | Sorted array of an object's property names |
| `type` | One of `"null"`, `"boolean"`, `"number"`, `"string"`, `"array"`, `"object"` |
| `contains(expr)` | Substring / element / object-subset / equality test |
| `map(expr)` | Apply `expr` to each element of an input array |
| `select(expr)` | Keep array elements where `expr` evaluates to `true` |
| `sort_by(expr)` | Sort an input array by the key produced by `expr` (cross-type keys order by `null` < `false` < `true` < number < string < array < object) |

#### Examples

Project a single field from a query result:

```text
query "SELECT * FROM c" | filter '.values[0]'
```

Count items returned by a command:

```text
ls | filter '.values | length'
```

Shape each item into a smaller object:

```text
query "SELECT * FROM c" | filter '.values | map({id, status})'
```

Project items with quoted property names:

```text
ls | filter '.values | map({"Volcano Name": .["Volcano Name"], Country})'
```

Filter items by a predicate:

```text
query "SELECT * FROM c" | filter '.values | select(.status == "active")'
```

Sort and project:

```text
query "SELECT * FROM c" | filter '.values | sort_by(.id) | map(.id)'
```

Collect iterated values into a flat array:

```text
query "SELECT * FROM c" | filter '[.values[] | .id]'
```

Combine with `ftab` to render the projected JSON as a table:

```text
query "SELECT * FROM c" | filter '.values | map({id, status})' | ftab
```

#### Quoting

The expression is parsed by `filter`, not by the shell, but the shell still
tokenizes the argument first. Wrap the expression in single quotes so the
shell does not interpret characters such as `|`, `$`, or `"` inside it:

```text
filter '.values | select(.status == "active")'
```

If you need a literal single quote inside the expression, prefer double quotes
on the outside or escape per your platform's shell rules.

### ftab

JSON to table processor.

```text
Usage: ftab [-f <ARG>] [-take <ARG>] [-sort <ARG>] [-colorize <ARG>] [-format <ARG>]

Options:
    -fields, -f Comma-separated field names to include in the table (Optional)
    -take       Limit the number of rendered rows (Optional)
    -sort       Sort rows by a field before rendering. Use field or field:asc|desc (Optional)
    -colorize   Colorize terminal cells using field:value:style rules separated by ';' (Optional)
    -format     Output format: default, markdown, or html (Optional)
```

### bucket

Manage throughput buckets: client-side bucket selection plus container bucket limits.

```text
Usage: bucket [action] [id] [percent] [-database <db>] [-container <con>] [-yes]

Arguments:
    [action]    A bucket id (0-5) to select client-side, or show, set, or clear for
                container limits (Optional)
    [id]        The throughput bucket id (1-5) to set or clear a limit for (Optional)
    [percent]   The maximum percentage (1-100) of container throughput the bucket
                may use (Optional)

Options:
    -database, -db    The database to target, or that contains the target container (Optional)
    -container, -con  The container whose throughput bucket limits to read or change (Optional)
    -yes, -y, -force  Skip the confirmation prompt before changing a bucket limit (Optional)
```

The `bucket` command has two surfaces:

- **Client-side selection** (works on any connected database or container scope):
  - `bucket` shows this client's current throughput bucket selection.
  - `bucket <1-5>` tags this client's requests with the given throughput bucket.
  - `bucket 0` clears the client-side selection.
- **Container limits** (read with `show`, change with `set`/`clear`):
  - `bucket show` lists the throughput bucket limits configured on the current container.
  - `bucket set <1-5> <1-100>` limits a bucket to a maximum percentage of the container's throughput.
  - `bucket clear <1-5>` removes a bucket's configured limit.

The container-limit subcommands operate on the current container (or the one named by
`-container`) and require provisioned throughput. They are control-plane operations that
are only available on an Azure AD (Entra) connection; on key-based or emulator connections
they return an error directing you to the portal, Azure CLI, or PowerShell. The client-side
`bucket <0-5>` selection still works on any connection.

### info

Show configuration and usage statistics for the current container, database, or
account, depending on what is in scope.

When a container is in scope it reports the partition key, throughput (min/max
RU/s), analytical TTL, geospatial and full-text policies, a compact indexing
policy summary (indexing mode, automatic flag, and included/excluded path counts
plus any composite, spatial, or vector index counts), plus the document count and
data/total storage size. Use `index show` for the full indexing policy JSON. When
only a database is in scope it reports the container count, aggregate document
count, total storage, and shared throughput. When neither is in scope (the
account root) it reports account metadata: read/write regions and the database
count. Every scope also includes the cumulative request charge observed from
Cosmos DB data-plane requests during the current connection, including the
requests made by the current `info` command. The total resets to zero
after each successful `connect`; changing database or container scope does not
reset it. It is session telemetry, not a budget or billing total.

On serverless accounts, throughput/offer settings are not available, so the
scale section reports that throughput settings are not available for serverless
accounts instead of failing.

```text
Usage: info [--partitions] [--detailed] [--format=<user|json|table|csv>] [--database=<name>] [--container=<name>]

Options:
    --partitions, -p    Add the per-physical-partition document distribution (consumes request units)
    --detailed, -d      Add storage breakdown and top partition keys (performs a full scan and consumes request units)
    --format, -f        Output format: user, json, table, or csv
    --database, -db     Target database name
    --container, -con   Target container name
```

The default interactive report is rendered as tables. Use `--format json` for a
machine-readable JSON object; redirecting `info` output to a file also writes JSON
so CI and scripts can parse the result directly. Container JSON includes the
observed `uniqueKeyPolicy` on data-plane and Azure Resource Manager connections.
Each entry in `uniqueKeys` contains the `paths` of one constraint. An empty
`uniqueKeys` array means the service reported no constraints; `uniqueKeyPolicy: null`
means no policy could be observed from the response. When `--format table` is combined
with redirection, the report is written to the file as a plain-text grid instead of
the rich console layout. The `--partitions` and
`--detailed` options issue queries against the data and therefore consume
request units; at the account root, `--detailed` aggregates every container's
storage and document count across all databases. In JSON output the connection
total is available as `session.requestCharge`, and `session.chargedOperationCount`
counts command operations that reported a positive charge. Paginated and
multi-request commands contribute their aggregate observed charge. Azure Resource
Manager control-plane operations do not consume Cosmos DB request units. When
`$sessionRequestChargeWarningThreshold` is positive, `session.requestChargeWarningThreshold` reports the
configured warning threshold. This command is read-only.

Container JSON and MCP results include a `fullTextPolicy` object, containing the
observed `defaultLanguage` and `fullTextPaths` entries (`path` and `language`).
This is available on both data-plane and Azure Resource Manager connections.
An observed absent policy is represented by `fullTextPolicy: null`; a
failed or unsupported container-metadata read returns an error, not an absent
policy. A configured policy with no paths still returns an object with an empty
`fullTextPaths` array.

`fullTextPolicy` replaces the previous path-array shape. Consumers that iterated
over `fullTextPolicy` directly should now use `fullTextPolicy.fullTextPaths`.

### help

Show help for commands.

```text
Usage: help [-details] [-plain] [command]

Arguments:
    [command]       Command, statement, or help topic to show help for (Optional)

Options:
    -details, -d    Show detailed help for all commands
    -plain          Disable colors/styling
```

Help topics:

- `help shortcuts` — keyboard shortcuts for the interactive prompt, such as `Ctrl+R` history search. See [Keyboard Shortcuts](./navigation.md#keyboard-shortcuts).

### version

Display version.

```text
Usage: version
```

### welcome

Display the welcome screen.

Headings and descriptions use the OS UI language when translations are available,
with English text for untranslated entries. Command examples and URLs remain unchanged.

```text
Usage: welcome
```

The welcome screen is shown automatically on the first interactive startup. Later
startups show a compact line containing the shell version and MCP server status.
The welcome screen centers the version below the `SHELL` logo in light gray, with
a blank line separating it from the artwork: `VERSION 1.2.3` for stable releases or
`VERSION 1.3.0-preview` for prereleases. Neither the welcome screen nor the compact
startup status prints an explanatory prerelease warning.

### cls

Clear the console screen.

```text
Usage: cls
```

Alias: `clear`

**Keyboard shortcut**: `Ctrl+L`

### exit

Exit Cosmos DB shell.

```text
Usage: exit
```
