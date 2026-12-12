command-doctor-description = Run bounded, read-only environment and connectivity checks without changing the current connection or navigation.
command-doctor-clock-unavailable = No usable Date header from an existing successful response. Clock offset could not be estimated; no additional request was sent.
command-doctor-clock-skew = Response time suggests a clock offset beyond five minutes plus request-time uncertainty. Check local time synchronization; proxies and server clocks can affect this estimate.
command-doctor-clock-within-tolerance = Response time suggests no clock offset beyond five minutes plus request-time uncertainty. This is an estimate, not a trusted time source.
command-doctor-description-subcommand = Optional 'who' alias for --who.
command-doctor-description-who = Include known credential type, selected scope, and unassessed write access without acquiring an additional token or starting a login.
command-doctor-invalid-subcommand = Unknown subcommand. Use doctor who or doctor --who.
command-doctor-who-heading = Doctor Who?
command-doctor-summary = Summary
command-doctor-identity-configured = Configured credential type (not a verified principal):
command-doctor-identity-unknown = Credential identity is not available from the connection metadata; no identity token was requested.
command-doctor-scope-account = Account scope selected. Access is assessed by subsequent probes.
command-doctor-scope-database = Database scope selected. Access is assessed by subsequent probes.
command-doctor-scope-container = Container scope selected. Access is assessed by subsequent probes.
command-doctor-write-not-assessed = Write permissions and effective role assignments are not assessed. Successful reads do not establish write access.
command-doctor-description-database = Database to check (defaults to the current database).
command-doctor-description-container = Container to check (defaults to the current container unless a database is explicitly supplied).
command-doctor-description-format = Output format: user, json, table, or csv. JSON includes schemaVersion and stable check IDs and codes.
command-doctor-description-query = Read at most one query response page projecting a constant; consumes RUs but does not return document data.
command-doctor-description-arm = Require an ARM account read; opt into bounded account discovery using the existing Entra credential if no ARM context exists.
command-doctor-description-timeout = Overall network-check deadline in seconds (1-120, default 20). Each check is limited to 5 seconds.
command-doctor-invalid-timeout = Timeout must be between 1 and 120 seconds.
command-doctor-description-no-update-check = Skip the public GitHub release lookup; other requested network checks still run.
command-doctor-update-check-disabled = Update check disabled with --no-update-check.
command-doctor-update-check-timeout = Update check exceeded its time budget. Installed version is shown in the shell check; update availability is unknown.
command-doctor-update-check-unavailable = Could not check public GitHub releases (network, rate limit, or invalid response). Update availability is unknown.
command-doctor-update-version-unknown = The running version could not be compared with published releases.
command-doctor-update-no-release = No comparable release for this version channel was found in the bounded GitHub response.
command-doctor-update-available = A newer shell release is available. Review https://github.com/Azure/CosmosDBShell/releases and update using your installation method. Available version:
command-doctor-update-current = No newer shell release was found in the checked GitHub releases for this version channel. Newest checked version:
command-doctor-proxy-configured = A proxy environment variable is set. Its value is omitted; this does not prove that the active transport uses the proxy.
command-doctor-proxy-not-configured = No HTTP_PROXY, HTTPS_PROXY, or ALL_PROXY environment variable is set. Operating-system proxy settings are not assessed.
command-doctor-authentication-configured = The existing client credential will be used. Successful acquisition and authorization are assessed only by subsequent service operations.
command-doctor-interactive-credential = Credential-backed probes were not run because this credential can request interactive login. Reconnect using Azure CLI, managed identity, or another noninteractive credential.
command-doctor-container-without-database = Specify a database with --database when checking a container without a current database.
command-doctor-query-without-container = Select a container or pass --database and --container before using --query.
command-doctor-not-connected = No connection. Run connect first to enable network checks.
command-doctor-direct-configured = Direct mode is configured; this does not establish replica connectivity. Use --query for a bounded SDK query probe.
command-doctor-gateway-configured = Gateway mode is configured; network access is checked separately.
command-doctor-dns-resolved = The configured account host resolved. Addresses and endpoint names are omitted.
command-doctor-account-readable = Account metadata was read using the current client. This does not establish container permissions or Direct replica connectivity.
command-doctor-database-readable = Metadata for the selected database was read using the current client. Item permissions are not assessed.
command-doctor-container-readable = Metadata for the selected container was read using the current client. Item permissions are not assessed.
command-doctor-query-readable = One constant-projection query response page was read. This does not establish access to every partition or permission to write.
command-doctor-dependency-failed = Not run because a prerequisite check failed.
command-doctor-query-not-requested = Query probe not requested. Use --query with a selected container; this consumes RUs.
command-doctor-arm-readable = ARM account metadata was read. Management write permissions and role assignments are not assessed.
command-doctor-arm-credential-required = No usable ARM context or Entra credential. Reconnect with Entra ID; subscription and resource-group arguments alone do not enable ARM with key authentication.
command-doctor-arm-unavailable = No ARM context; management capabilities are not assessed. Use --arm to opt into discovery with an existing Entra credential.
command-doctor-unauthorized = Authentication was rejected. Check credential expiry, authentication configuration, and local clock settings, then reconnect.
command-doctor-forbidden = Access was forbidden. Check data-plane permissions at the selected scope and account network restrictions; a 403 alone does not identify a missing role.
command-doctor-arm-forbidden = ARM access was forbidden. Check Azure management-plane RBAC at the account or an inherited resource-group or subscription scope. Cosmos DB data-plane roles do not grant ARM access; a 403 alone does not identify a missing role.
command-doctor-not-found = The requested resource was not found. Check the selected target and connection.
command-doctor-throttled = The service throttled the probe. Retry later or review the request budget.
command-doctor-unreachable = The service could not be reached. Check DNS, proxy, firewall, and private-endpoint routing. For Direct-mode failures, try reconnecting with --connect-mode gateway.
command-doctor-timeout = The operation timed out or exceeded its check budget. Check network connectivity. --timeout changes only the overall deadline; individual checks remain limited to 5 seconds and service or transport timeouts may occur sooner.
command-doctor-dns-failed = Hostname resolution failed during the check. Check account and proxy DNS configuration and private-endpoint routing.
command-doctor-tls-failed = TLS validation failed. Check certificate trust and hostname configuration; do not disable validation for non-emulator endpoints.
command-doctor-probe-failed = The probe could not complete. Check connection and credential configuration. Raw exception details are omitted to protect sensitive data.
command-doctor-proxy-authentication-required = The proxy requires authentication (HTTP 407). Check proxy credentials and transport configuration; this is not a Cosmos DB role assignment failure.
command-doctor-connection-refused = A connection was refused. Check the endpoint port, whether the service or emulator is running, and firewall or proxy routing.
command-doctor-connection-reset = A connection was reset or aborted. Retry and check firewall, proxy, and network stability.
command-doctor-credential-unavailable = The configured credential could not supply a token. Check its environment or existing login session, then reconnect using the intended credential.
command-doctor-authentication-failed = Token acquisition failed. Check the configured identity, tenant, and credential validity. No specific missing role can be inferred from this failure.

shell-ready = Cosmos DB shell ready.
command-theme-role-command = command
command-theme-role-unknown-command = unknown command
command-theme-role-argument-name = argument name
command-theme-role-connected-prompt = connected prompt
command-theme-role-database-name = database name
command-theme-role-container-name = container name
command-theme-role-redirection = redirection
command-theme-role-redirection-target = redirection target
command-theme-role-json-property = json property
command-theme-role-json-punctuation = json punctuation
command-theme-role-string-literal = string literal
command-theme-role-string-escape = string escape
command-theme-role-number-literal = number literal
command-theme-role-boolean-literal = boolean literal
command-theme-role-null-literal = null literal
command-theme-role-keyword = keyword
command-theme-role-operator = operator
command-theme-role-error = error
command-theme-role-warning = warning
command-theme-role-success = success
command-theme-role-muted = muted
command-theme-role-table-value = table value
command-theme-role-directory = directory
command-theme-role-help-header = help header
command-theme-role-help-name = help name
command-theme-role-help-description = help description
command-theme-role-brackets = brackets
command-theme-sample-error = not found
command-theme-sample-warning = retry?
command-theme-sample-success = connected
command-theme-sample-region = West US
command-theme-sample-header = Connection
command-theme-sample-description = Switches the active color theme.
shell-not_connected_hint = Not connected. Run 'connect <endpoint>' to authenticate, or 'help connect' for more options.
shell-startup-status = Cosmos DB Shell { $version } | MCP { $mcp_status }
shell-startup-preview-warning = PREVIEW VERSION Commands, output, and behavior may change before general availability.
shell-startup-mcp-off = off
shell-startup-mcp-port = port { $port }
shell-welcome-start = START HERE
shell-welcome-connect = CONNECT
shell-welcome-learn = LEARN
shell-welcome-navigate = NAVIGATE
shell-welcome-query = QUERY
shell-welcome-connect-description = Entra ID, account key, or emulator
shell-welcome-learn-description = Explore commands, syntax, and topics
shell-welcome-navigate-description = Account  >  DB  >  Container  >  Items
shell-welcome-query-description = Run Cosmos DB SQL interactively
shell-welcome-resources = RESOURCES
shell-welcome-project = Project
shell-welcome-docs = Docs
shell-welcome-examples = Examples
shell-welcome-preview = PREVIEW VERSION
shell-welcome-version = VERSION
shell-welcome-preview-warning = Commands, output, and behavior may change before general availability.
shell-hisory_file_deleted = History deleted.
shell-history-clear-error = Failed to clear history: { $message }
shell-connect-browser-auth = Authenticating via browser. Please complete the login in the browser window that opens.
shell-connect-devicecode-auth = Browser authentication failed. Falling back to device code authentication.
shell-connect-key-auth = Connecting with account key...
shell-connect-key-env = Using the account key from the COSMOSDB_SHELL_ACCOUNT_KEY environment variable.
shell-connect-azure-cli-auth = Connecting with Azure CLI credential (az login)...
shell-connect-azure-cli-authority-host-ignored = Ignoring --authority-host: the Azure CLI credential uses the cloud configured with 'az cloud set'.
shell-connect-managed-identity-auth = Connecting with managed identity (client ID: { $clientId })...
shell-connect-default-auth = Connecting with DefaultAzureCredential...
shell-connect-static-token-auth = Connecting with externally provided access token (COSMOSDB_SHELL_TOKEN)...
shell-connect-static-token-expiry = Expires in { $timespan } (expiration: { $expiration }).
shell-connect-vscode-credential-auth = Connecting with Visual Studio Code credential...
shell-connect-vscode-credential-fallback = Visual Studio Code credential unavailable, falling back...
shell-connect-vscode-credential-msal-runtime-missing = WARNING: Visual Studio Code credential is unavailable because this build excludes the native MSAL runtime. Falling back to other credentials; use --azure-cli to select the Azure CLI identity explicitly.
shell-connect-devicecode-fallback = Browser authentication failed, falling back to device code authentication...
shell-connect-arm-discovery-failed = Using Cosmos DB data plane.
shell-connect-arm-discovery-ambiguous = Multiple ARM Cosmos DB accounts match the connected endpoint. Reconnect with --subscription and --resource-group, or use --connect-subscription and --connect-resource-group at startup, to specify which account to use. Using Cosmos DB data plane for now.
shell-connect-verbose-hint = Run with --verbose for full exception details.
shell-connect-error-cosmos-detail = Cosmos DB request failed: HTTP { $status } { $reason }, sub-status { $substatus }, activity id { $activityId }.
history-search-reverse = reverse-i-search
history-search-forward = forward-i-search
history-search-failed-reverse = failed reverse-i-search
history-search-failed-forward = failed forward-i-search

yes_char = Y
no_char = N

error = Error:
error-lsp-not-included = LSP support is not included in this build.
error-mcp-not-included = MCP support is not included in this build.
error-connection_failed = Failed to connect to the Cosmos DB account.
error-emulator_connection_failed =
    Could not reach the Cosmos DB emulator at { $endpoint }.
    Make sure the emulator container is running ('docker ps') and reachable.
    Tip: the Linux emulator exposes a health probe at http://localhost:8080/alive that can be used to verify it is up.
    The Cosmos DB SDKs (including this shell) require HTTPS, but the Linux emulator defaults to HTTP.
    Restart the container with --protocol [https|http], for example:
        docker run -d -p 8081:8081 -p 1234:1234 -p 8080:8080 mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:vnext-preview --protocol https
    Or, if you intentionally started the emulator with the other protocol, try connecting to { $alternate } instead.
    See: https://learn.microsoft.com/en-us/azure/cosmos-db/emulator-linux
error-command-not-found = '{ $command }' is not recognized as an internal or external command, operable program or batch file.
error-command-not-found-suggestion = Did you mean '{ $suggestion }'?
error-command-not-found-connection-string = This looks like part of a connection string. The shell treats ';' as a command separator, so wrap the whole value in quotes, e.g. connect "AccountEndpoint=https://localhost:8081/;AccountKey=...;".
error-unknown-option = Unknown option '{ $option }'.
error-unknown-option-suggestion = Did you mean '{ $suggestion }'?
error-shell-not-initialized = Shell is not initialized
error-start_process = Failed to start the process.
error-file_not_found = file '{ $file }' not found.
error-not_connected_db = Not connected to a database.
error-not_connected_account = Not connected to an account.
error-not_connected_account_or_db =
    Not connected to an account or database.
    Use 'connect <connection-string>' to connect to an account first.
error-not_allowed_in_container = Not allowed inside a container.
error-not_allowed_in_db = Not allowed inside a database.
error-not_inside_container = Not inside a container.
error-not_inside_database = Not inside a database.
error-database_not_found = Database '{ $database }' not found.
    Use 'ls' to see available databases.
error-container_not_found = Container '{ $container }' not found in database '{ $database }'.
    Use 'ls --database { $database }' to see available containers.
error-no_input_data = No input data.
error-bulk-item = Item { $index }: { $message }
error-bulk-diagnostic_truncated = [diagnostic truncated]
error-bulk-diagnostics_omitted = { $count } additional item diagnostics omitted.
error-argument_parse_redirect = Invalid redirection
error-param_parse = Invalid value for '{ $name }' valid values: { $values }
error-too_many_arguments = Too many arguments ({$expected} expected)
error-unknown_option = Unknown option '{ $option }'
error-missing_value = Option value expected for '{ $option }'
error-missing_required_argument = Missing required argument '{ $arg }'
error-invalid_output_format = Output format '{ $format }' is invalid.
error-request_timeout = The request timed out while communicating with Azure Cosmos DB. Check your network connection and try again. Run with --verbose to show full diagnostics.
error-invalid_bucket_value = Throughput bucket value '{ $bucket }' is invalid. Valid range is 0-5.
error-variable_not_set = Variable '{ $name }' is not set.
error-mutually-exclusive-options = Options '-c' and '-k' cannot be used together.
error-startup-container-requires-database = Option '--container' requires '--database'.
error-startup-navigation-requires-connect = Startup navigation options require '--connect'.
error-shell-not-initialized = Shell is not initialized
error-unable_to_read_container = Unable to read container.
error-arm-context-required = Database and container resource operations require Azure Resource Manager context. Reconnect with Entra ID and provide --subscription and --resource-group, or use --connect-subscription and --connect-resource-group at startup. Alternatively, use an identity that can discover the Cosmos DB account through ARM.
error-serverless_throughput_not_supported = Serverless accounts do not support provisioned throughput. Omit --scale and --ru to create the resource without throughput settings.
error-arm-context-incomplete = Provide subscription and resource group together to use an explicit Azure Resource Manager account context. The account name is inferred from the endpoint.
error-arm-context-ambiguous = Multiple Cosmos DB Azure Resource Manager accounts match the connected endpoint. Reconnect and provide subscription and resource group explicitly.
error-arm-context-endpoint-mismatch = The Azure Resource Manager account endpoint '{ $armEndpoint }' does not match the connected Cosmos DB endpoint '{ $dataPlaneEndpoint }'. Reconnect with the subscription and resource group that own the connected account.

help-usage = Usage: { $command }
help-usage-heading = Usage
help-arg = <ARG>
help-arguments = Arguments:
help-arguments-heading = Arguments
help-optional = (Optional)
help-options = Options:
help-options-heading = Options
help-description-not-found = description not found.
help-commands = Commands:
help-examples = Examples:
help-examples-heading = Examples
help-aliases = Aliases:
help-mcp-interactive-only = This command is restricted to interactive use and cannot be invoked through MCP. Run it manually in the shell.
help-mcp-confirmable = This command can run through MCP but requires explicit user confirmation, even when a force or no-prompt argument is supplied. If the client cannot confirm, the command is refused.
help-mcp-file-transfer = Through MCP, this command transfers data between local files and Cosmos DB and requires explicit user confirmation before it runs, including import dry runs and forced exports. Imports can upload sensitive file contents and exports can overwrite local files. If the client cannot confirm, the command is refused.
help-OutputFormat = The output format to use (user, json, table, csv).
help-Quiet = Suppress informational messages, progress, banners, and command echoes. Preserve results, warnings, errors, and required authentication instructions.
help-topics = Help Topics
help-topics-hint = Type help <topic> to show a topic.
help-topic-shortcuts-description = Keyboard shortcuts for the interactive prompt
help-keyboard-shortcuts = Keyboard Shortcuts
help-keyboard-context = Available at the interactive prompt. Ctrl+C also interrupts running commands.
help-keyboard-group-history = History
help-keyboard-group-cursor = Cursor Movement
help-keyboard-group-editing = Editing and Completion
help-keyboard-group-shell = Shell
help-keyboard-search-note = In history search: type to filter, Enter accepts, Esc, Ctrl+G, or Ctrl+C cancels.
help-keyboard-history = Previous / next history entry
help-keyboard-move-cursor = Move cursor left / right
help-keyboard-completion = Next / previous completion
help-keyboard-clear-line = Clear current line
help-keyboard-clear-screen = Clear screen
help-keyboard-start-of-line = Move cursor to start of line
help-keyboard-end-of-line = Move cursor to end of line
help-keyboard-delete-before = Delete text before cursor
help-keyboard-delete-after = Delete text after cursor
help-keyboard-delete-word = Delete previous word
help-keyboard-exit = Exit shell when prompt is empty; otherwise delete character under cursor
help-keyboard-search-backward = Search history backward; press again for older matches
help-keyboard-search-forward = Search history forward; press again for newer matches
help-keyboard-interrupt = Interrupt running work or discard pending multi-line input

command-help-description = Shows help information for commands
command-welcome-description = Displays the welcome screen
command-welcome-result = Welcome screen displayed.
command-help-description-command = The specific command to get help for
command-help-description-details = Show detailed help information for each command
command-help-description-plain = Disable styling and colors for script or limited terminals

command-rmdb-description = Removes database
command-rmdb-description-name = The database to remove.
command-rmdb-description-force = Skip the interactive shell prompt. MCP still requires explicit user confirmation.
command-rmdb-description-dry-run = Preview the deletion without deleting the database.
command-rmdb-error-not_allowed_in_container = { error-not_allowed_in_container }
command-rmdb-error-database_not_found = Database { $db } not found.
command-rmdb-deleted_db = Deleted database { $db }.
command-rmdb-dry-run-plan = Dry run: Would delete database { $db }. No changes were made.
command-rmdb-confirm_db_deletion = Are you sure you want to delete this database

command-rmcon-description = Removes container
command-rmcon-description-name = The database or container to remove.
command-rmcon-description-force = Skip the interactive shell prompt. MCP still requires explicit user confirmation.
command-rmcon-description-database = The database containing the container to remove
command-rmcon-description-dry-run = Preview the deletion without deleting the container.
command-rmcon-deleted_container = Deleted container { $container }
command-rmcon-dry-run-plan = Dry run: Would delete container { $container }. No changes were made.
command-rmcon-error-container_not_found = Container { $container } not found.
command-rmcon-confirm_container_deletion = Are you sure you want to delete this container

command-rm-description = Removes item from container
command-rm-description-pattern = The pattern for the items to remove.
command-rm-description-force = Skip the interactive shell prompt. MCP still requires explicit user confirmation.
command-rm-description-database = The database containing the items to remove
command-rm-description-container = The container containing the items to remove
command-rm-description-key = The property name to match the pattern against (defaults to partition key)
command-rm-description-dry-run = Preview how many items would be deleted without deleting them.
command-rm-description-partition-key = Restrict removal to one complete logical partition key. Use { "{" }{ "}" } for an undefined value or a JSON array for hierarchical partition keys.
command-rm-description-etag = Delete only if the item's current ETag matches. Requires an exact id with --key=id and --partition-key.
command-rm-deleted_items = Deleted { $count } { $count ->
    [one] item
    *[other] items
}.
command-rm-dry-run-plan = Dry run: Would delete { $count } { $count ->
    [one] item
    *[other] items
}. No changes were made.
command-rm-progress = Remove: { $processed } items scanned, { $succeeded } deleted; elapsed { $elapsed } s (observed RU charge: { $charge })
command-rm-progress-compact = Remove: { $succeeded } deleted, { $processed } scanned, { $elapsed } s, { $charge } RU
command-rm-dry-run-progress = Dry run: { $processed } items scanned, { $succeeded } would be deleted; elapsed { $elapsed } s (observed RU charge: { $charge })
command-rm-dry-run-progress-compact = Dry run: { $succeeded } to delete, { $processed } scanned, { $elapsed } s, { $charge } RU
command-rm-error-no_filter = Filter is missing.
command-rm-error-invalid_pk_json = Invalid partition key JSON. Use { "{" }{ "}" }, a JSON scalar, or an array of one to three string, finite number, boolean, null, or { "{" }{ "}" } components. Non-empty objects and nested arrays are not supported.
command-rm-error-partition_key_components = The partition key must specify all { $expected } components of the container's partition key, but { $actual } { $actual ->
    [one] was
    *[other] were
} supplied.
command-rm-error-etag_empty = The --etag option requires a non-empty value.
command-rm-error-partition_key_missing_value = The --partition-key option requires a value.
command-rm-error-etag_requires_exact_id = The --etag option can only be used to delete a single item by exact id (--key=id without wildcards or piped input).
command-rm-error-etag_requires_partition_key = The --etag option requires --partition-key.
command-rm-error-etag_mismatch = Item '{ $id }' was modified since it was last read (ETag mismatch). The item was not deleted.
command-rm-dry-run-item = Item '{ $id }' in partition { $partitionKey } has ETag { $etag }.
command-rm-warning-missing-partition-key = Warning: Cannot delete item with id '{ $id }' - missing partition key '{ $partitionKey }'
warning-undefined-partition-key-mutation = Warning: { $count } item(s) use an implicitly inferred undefined partition-key value. Use a present, stable, high-cardinality partition key for new data.
warning-undefined-partition-key-pending = Warning: This import includes items with an implicitly inferred undefined partition-key value; a final count will follow.
command-rm-no-matches = No items matched the pattern '{ $pattern }' for key '{ $key }'

command-query-description = Executes a query and returns matching results
command-query-description-query = The query to execute
command-query-description-max = Maximum number of items returned when querying items. Use 0 or a negative value to disable the limit.
command-query-description-metrics = Show query metrics (possible values: Display (default), File (output to data json/csv))
command-query-description-bucket = The throughput bucket to use for the query
command-query-description-format = Output format (json, table, csv)
command-query-description-database = The database to query against
command-query-description-container = The container to query against
command-query-description-explain = Show the query execution plan (index usage and a plain-language evaluation) instead of returning documents
command-query-fetched = Fetched { $count } documents.
command-query-no_continuation = This query cannot be resumed: its execution plan does not return a continuation token, so the remaining results were not retrieved. Raise the limit with --max, use --max 0 for no limit, or narrow the query.
command-query-request_charge = Request Charge: { $charge } RUs
command-query-document_header = Document
command-query-count_header = Count
command-query-size_header = Size
command-query-retrieved = Retrieved
command-query-output = Output
command-query-time_label = Timings
command-query-document_load = Document load
command-query-query_preparation = Query preparation
command-query-vm_execution = VM execution
command-query-document_write = Document write
command-query-runtime_execution = Runtime execution
command-query-total = Total
command-query-index_lookup_time = Index Lookup Time
command-query-index_hit_ratio = Index Hit Ratio
command-query-index_metrics = Index Utilization Metric
command-query-index_spec = Index Spec
command-query-index_score = Index Impact Score
command-query-index_metric-utilized_single = Utilized Single Indexes
command-query-index_metric-potential_single = Potential Single Indexes
command-query-index_metric-utilized_composite = Utilized Composite Indexes
command-query-index_metric-potential_composite = Potential Composite Indexes
command-query-explain-header = Query execution plan
command-query-explain-unavailable = Index plan unavailable: Cosmos DB did not return a recognized index metrics payload, so scan type could not be determined.
command-query-explain-full_scan = Full scan: the query did not use any index. Every document was examined, which is expensive on large containers.
command-query-explain-index_seek = Index seek: the query used index(es): { $indexes }.
command-query-explain-recommend_index = Consider adding index(es) on: { $indexes }.
command-query-explain-hit_ratio = Index hit ratio: { $ratio } (1 = every retrieved document matched the filter).
command-query-explain-utilized = Utilized indexes
command-query-explain-potential = Potential indexes
command-query-explain-charge = Request Charge
command-query-explain-estimate_note = Note: metrics are an estimate based on the first page of results.
command-query-error-empty_query = Query text cannot be empty. Example: query "SELECT * FROM c".
command-query-error-request_failed = Query request failed with status code { $statusCode } ({ $status }).
command-query-error-no_content_stream = Query response did not contain a content stream.
command-query-error-empty_content = Query response content is empty.

command-print-description = Read an item by ID and its complete partition key.
command-print-description-id = The ID of the item to print
command-print-description-key = Complete partition key: { "{" }{ "}" } for undefined, a JSON scalar, or an ordered JSON array of all hierarchical components. For example, 680 is a number, '"680"' is a string, and '[1001,{ "{" }{ "}" }]' is hierarchical. Other plain text is a string.
command-print-description-format = Output format (json, table)
command-print-description-database = The database containing the item to print
command-print-description-container = The container containing the item to print
command-print-error-item_not_found = Item with id '{ $id }' not found using partition key '{ $partitionKey }'. Verify the partition key value is correct.
command-print-error-request_failed = Request failed for item '{ $id }'. (HTTP { $status })
command-print-error-reading_item = Error reading item: { $message }
command-print-error-missing_id = Specify the ID of the item to print.
command-print-error-missing_key = Specify the item's partition key. Use null for a null partition key (MCP: pass the string "null", not JSON null).
command-print-error-reading_container = Error reading container metadata: { $message }
command-print-error-invalid_pk_json = Invalid partition key JSON. Use { "{" }{ "}" }, a JSON scalar, or an array of one to three string, finite number, boolean, null, or { "{" }{ "}" } components. Non-empty objects and nested arrays are not supported.
command-print-error-partition_key_components = The partition key must contain all { $expected } components in container path order; received { $actual }. Supply the complete key as a JSON array.

command-mkitem-description = Creates items in container
command-mkitem-description-data = JSON data for the item to create
command-mkitem-description-database = The database where items should be created
command-mkitem-description-container = The container where items should be created
command-mkitem-description-force = Create or replace items (upsert behavior)
command-mkitem-created-success = Successfully created item (RU charge: { $charge })
command-mkitem-created-multiple = Successfully created { $count } { $count ->
    [one] item
    *[other] items
} (RU charge: { $charge })
command-mkitem-created-partial = Created { $success } { $success ->
    [one] item
    *[other] items
}, { $failed } failed (RU charge: { $charge })
command-mkitem-upserted-created = Successfully created item (RU charge: { $charge })
command-mkitem-upserted-replaced = Successfully replaced item (RU charge: { $charge })
command-mkitem-upserted-multiple = Upserted items: { $created } created, { $replaced } replaced (RU charge: { $charge })
command-mkitem-upserted-partial = Upserted items: { $created } created, { $replaced } replaced, { $failed } failed (RU charge: { $charge })
command-mkitem-upserted-all-failed = Failed to upsert all { $count } items
command-mkitem-created-all-failed = Failed to create all { $count } items
command-mkitem-error-creation-failed = Failed to create item: { $status } - { $message }
command-mkitem-error-status-returned = Item creation returned: { $status }
command-mkitem-error-array_failed = Failed to write { $failed } of { $total } items.

command-replace-description = Replaces existing items in a container
command-replace-description-data = JSON data for the item to replace
command-replace-description-database = The database containing the items to replace
command-replace-description-container = The container containing the items to replace
command-replace-description-etag = Optional ETag for optimistic concurrency control
command-replace-success-single = Successfully replaced item (RU charge: { $charge })
command-replace-success-multiple = Successfully replaced { $count } { $count ->
    [one] item
    *[other] items
} (RU charge: { $charge })
command-replace-success-partial = Replaced { $success } { $success ->
    [one] item
    *[other] items
}, { $failed } failed (RU charge: { $charge })
command-replace-all-failed = Failed to replace all { $count } items
command-replace-error-invalid_item = Each item must be a JSON object.
command-replace-error-missing_id = Each item must include a non-empty 'id' property.
command-replace-error-missing_partition_key = Each item must include partition key property '{ $path }'.
command-replace-error-status-returned = Item replacement returned: { $status }
command-replace-error-replace-failed = Failed to replace item: { $status } - { $message }
command-replace-error-not_found = Item '{ $id }' not found.
command-replace-error-etag_mismatch = Item '{ $id }' was modified since it was last read (ETag mismatch).
command-replace-error-etag_array_not_supported = The --etag option can only be used when replacing a single item.
command-replace-error-array_failed = Failed to replace { $failed } of { $total } items.

command-patch-description = Applies a single patch operation to an item
command-patch-description-id = The ID of the item to patch
command-patch-description-op = Patch operation: set, add, replace, remove, or incr
command-patch-description-pk = The partition key of the item to patch. Use { "{" }{ "}" } for an undefined value.
command-patch-description-path = JSON path to the field to patch (must start with '/')
command-patch-description-value = Value for the operation (omit for 'remove')
command-patch-description-database = The database containing the item to patch
command-patch-description-container = The container containing the item to patch
command-patch-description-etag = Optional ETag for optimistic concurrency control
command-patch-success = Successfully patched item (RU charge: { $charge })
command-patch-error-missing_id = Item ID is required.
command-patch-error-missing_pk = Partition key is required.
command-patch-error-invalid_pk_json = Invalid partition key JSON. Use { "{" }{ "}" }, a JSON scalar, or an array of one to three string, finite number, boolean, null, or { "{" }{ "}" } components. Non-empty objects and nested arrays are not supported.
command-patch-error-missing_op = Patch operation is required. Supported: set, add, replace, remove, incr.
command-patch-error-missing_path = Patch path is required.
command-patch-error-invalid_path = Patch path must start with '/'.
command-patch-error-missing_value_for_op = Patch operation '{ $op }' requires a value.
command-patch-error-unexpected_value_for_remove = Patch operation 'remove' does not take a value.
command-patch-error-increment_number = Increment patch operation requires a numeric value.
command-patch-error-unsupported_op = Unsupported patch operation '{ $op }'. Usage: patch <op> <id> <pk> <path> [value]. Supported operations: set, add, replace, remove, incr.
command-patch-error-status-returned = Patch operation returned: { $status }
command-patch-error-failed = Failed to patch item: { $status } - { $message }
command-patch-error-not_found = Item '{ $id }' not found.
command-patch-error-etag_mismatch = Item '{ $id }' was modified since it was last read (ETag mismatch).

command-batch-description = Executes multiple write operations against a single partition key as one atomic transactional batch, either in a single call (run) or as a stateful batch (begin, add, execute, cancel, status, show).
command-batch-description-subcommand = The action to perform: run, begin, add, execute, cancel, status, or show.
command-batch-description-data = The batch operations as a JSON array, or a single operation as a JSON object.
command-batch-description-partition-key = The partition key shared by every operation in the batch. Use { "{" }{ "}" } for an undefined value.
command-batch-description-database = The database containing the target container.
command-batch-description-container = The target container for the batch.
command-batch-success = Batch of { $count } { $count ->
    [one] operation
    *[other] operations
} committed (RU charge: { $charge })
command-batch-begun = Started a batch on { $database }/{ $container }. Add operations with 'batch add' and commit with 'batch execute'.
command-batch-added = Added { $count } { $count ->
    [one] operation
    *[other] operations
} ({ $total } pending).
command-batch-cancelled = Discarded the pending batch ({ $count } { $count ->
    [one] operation
    *[other] operations
}).
command-batch-status-inactive = No batch is currently active.
command-batch-status-target = Target
command-batch-status-partition-key = Partition key
command-batch-status-operation-count = Operations
command-batch-status-column-index = #
command-batch-status-column-operation = Operation
command-batch-status-column-id = Item ID
command-batch-error-missing_subcommand = Missing subcommand. Use one of: run, begin, add, execute, cancel, status, show.
command-batch-error-invalid_subcommand = Unknown subcommand '{ $subcommand }'. Use one of: run, begin, add, execute, cancel, status, show.
command-batch-error-missing_pk = A partition key is required. Specify it with --partition-key.
command-batch-error-invalid_pk_json = Invalid partition key JSON. Use { "{" }{ "}" }, a JSON scalar, or an array of one to three string, finite number, boolean, null, or { "{" }{ "}" } components. Non-empty objects and nested arrays are not supported.
command-batch-error-missing_data = Batch operations are required. Provide a JSON array of operations, or a single operation object.
command-batch-error-invalid_json = The batch operations are not valid JSON: { $message }
command-batch-error-not_object = Each batch operation must be a JSON object, and the batch itself must be a JSON object or an array of objects.
command-batch-error-missing_op = Each batch operation requires an 'op' string field. Supported: create, upsert, replace, delete, patch.
command-batch-error-unsupported_op = Unsupported batch operation '{ $op }'. Supported: create, upsert, replace, delete, patch.
command-batch-error-missing_item = Operation '{ $op }' requires an 'item' object.
command-batch-error-invalid_item = The 'item' for operation '{ $op }' must be a JSON object.
command-batch-error-missing_id = Operation '{ $op }' requires an 'id'.
command-batch-error-missing_patch_ops = A patch operation requires a non-empty 'operations' array.
command-batch-error-invalid_patch_op = Each entry in 'operations' requires 'op' and 'path' string fields.
command-batch-error-unsupported_patch_op = Unsupported patch operation '{ $op }' in a batch patch entry. Supported operations: set, add, replace, remove, incr.
command-batch-error-empty = The batch has no operations. Add at least one operation before executing.
command-batch-error-too_many = A transactional batch supports at most 100 operations, but { $count } were provided.
command-batch-error-already_active = A batch is already in progress. Run 'batch execute' or 'batch cancel' first.
command-batch-error-not_active = No batch is in progress. Start one with 'batch begin'.
command-batch-error-failed = Batch failed with status { $status } and was rolled back (RU charge: { $charge })
command-batch-error-execution_failed = Failed to execute batch: { $status } - { $message }
command-bulk-description = Executes many independent write operations across partition keys with bounded concurrency, either in a single call (run, patch, delete) or as a stateful bulk job (begin, add, execute, cancel, status, show). Bulk jobs are not transactional: successful writes are not rolled back when others fail.
command-bulk-mcp-help = Available through MCP for the stateless run, patch, and delete subcommands. Writes and dry runs that save a plan require explicit user confirmation, even with yes=true. Only dry runs without --save skip confirmation and send no database writes. Bulk operations are not transactions.
command-bulk-description-subcommand = The action to perform: run, patch, delete, begin, add, execute, cancel, status, or show.
command-bulk-description-data = For run and add: operations as a JSON array or object (the batch schema plus optional partitionKey and ifMatch), or a path to a JSON array or JSON Lines file. Stateful jobs are limited to 10,000 operations and 64 MiB of canonical JSON; use bulk run for larger files.
command-bulk-description-where = For patch and delete: Cosmos SQL predicate over alias c that selects the target items.
command-bulk-description-operations = For patch: JSON array of 1-10 patch operations applied atomically to each selected item.
command-bulk-description-partition-key = Default partition key for delete and patch operations without partitionKey. Item operations must match it.
command-bulk-description-database = The database containing the target container.
command-bulk-description-container = The target container.
command-bulk-description-concurrency = Maximum in-flight writes (default 16, positive integer). Operations on the same item run in list order.
command-bulk-description-max-items = For patch and delete: positive maximum number of selected items.
command-bulk-description-max-ru = Positive observed RU budget for this invocation, including selection reads. No new requests start once it is reached; in-flight requests can exceed it.
command-bulk-description-dry-run = Validate operations, or select the items matching --where, without sending writes. Selection reads consume RUs.
command-bulk-description-yes = Approve writes without a terminal prompt. Required in scripts; does not bypass MCP confirmation.
command-bulk-description-continue-on-error = Keep scheduling writes after an operation fails. Otherwise stop scheduling new writes and wait for in-flight writes.
command-bulk-description-etag = For patch and delete: send each selected item's _etag as ifMatch, so items changed since selection fail with 412 instead of being overwritten.
command-bulk-description-save = For patch and delete: write the generated operations to a new JSON Lines file that bulk run accepts. Existing files are never overwritten.
command-bulk-description-journal = JSON Lines file recording each write attempt and outcome. Rerunning the same operations with the same journal skips succeeded writes and retries failed ones.
command-bulk-description-retry-uncertain = Also retry writes whose earlier outcome is unknown. Safe only for idempotent operations or operations with ifMatch.
command-bulk-confirm-summary = About to run { $count } non-transactional { $count ->
    [one] operation
    *[other] operations
} against { $target }. Successful writes are not rolled back if others fail.
command-bulk-confirm = Proceed
command-bulk-begun = Started a bulk job on { $database }/{ $container }. Add operations with 'bulk add' and run them with 'bulk execute'.
command-bulk-added = Added { $count } { $count ->
    [one] operation
    *[other] operations
} to the bulk job ({ $total } total)
command-bulk-cancelled = Discarded the pending bulk job ({ $count } { $count ->
    [one] operation
    *[other] operations
})
command-bulk-status-inactive = No bulk job is currently active.
command-bulk-status-succeeded = Succeeded
command-bulk-status-failed = Failed
command-bulk-status-uncertain = Uncertain
command-bulk-status-more = ...and { $count } more
command-bulk-progress = Bulk: { $processed } of { $total } operations processed, { $succeeded } succeeded, { $failed } failed; elapsed { $elapsed } s, { $rate } operations/s (observed RU charge: { $charge })
command-bulk-progress-compact = Bulk: { $processed }/{ $total }, { $failed } failed, { $elapsed } s, { $rate }/s, { $charge } RU
command-bulk-success = Bulk completed { $count } { $count ->
    [one] operation
    *[other] operations
}: { $succeeded } succeeded, { $skipped } skipped as already succeeded (RU charge: { $charge })
command-bulk-dry-run = Dry run: { $count } valid { $count ->
    [one] operation
    *[other] operations
}; no writes were sent (RU charge: { $charge })
command-bulk-error-missing_subcommand = Missing subcommand. Use one of: run, patch, delete, begin, add, execute, cancel, status, show.
command-bulk-error-invalid_subcommand = Unknown subcommand '{ $subcommand }'. Use one of: run, patch, delete, begin, add, execute, cancel, status, show.
command-bulk-error-option_not_supported = Option --{ $option } is not supported by 'bulk { $subcommand }'.
command-bulk-error-data_not_supported = 'bulk { $subcommand }' does not accept positional data. Use --where to select items for patch and delete.
command-bulk-error-invalid_number = --concurrency and --max-items must be positive integers; --max-ru must be a positive, finite number.
command-bulk-error-missing_where = 'bulk { $subcommand }' requires --where with a predicate over alias c.
command-bulk-error-missing_operations = 'bulk patch' requires --operations with a JSON array of patch operations.
command-bulk-error-dry_run_option = --{ $option } cannot be combined with --dry-run.
command-bulk-error-journal_requires_save = With --where, --journal requires --save. Resume with 'bulk run <saved-file> --journal <file>', because a new selection can match different items.
command-bulk-error-retry_requires_journal = --retry-uncertain requires --journal.
command-bulk-error-missing_data = Bulk operations are required. Provide a JSON array or object, pipe it in, or pass a JSON array or JSON Lines file path.
command-bulk-error-file_not_found = File '{ $file }' was not found.
command-bulk-error-save_exists = File '{ $file }' already exists. --save never overwrites files.
command-bulk-error-empty = No bulk operations were provided.
command-bulk-error-operation = Operation { $index }: { $message }
command-bulk-error-id = Every operation needs a nonempty string id. Item operations take it from item.id; an explicit id must match item.id.
command-bulk-error-partition_key = Missing or invalid partition key. Delete and patch operations need partitionKey or --partition-key. Use one value per partition-key path, as a JSON array for hierarchical keys, with an empty JSON object for an undefined component.
command-bulk-error-partition_key_mismatch = The partitionKey does not match the partition key in the item.
command-bulk-error-if_match = ifMatch must be a nonempty string and is supported only for replace, delete, and patch. Use replace for conditional item updates; create and upsert do not support ifMatch.
command-bulk-error-patch_count = Each patch supports at most 10 operations.
command-bulk-error-patch_path = Patch paths must start with '/'.
command-bulk-error-selected_id = Every selected item must have a string id.
command-bulk-error-selected_etag = Every selected item must have an _etag when --etag is used.
command-bulk-error-container = Could not read container { $target } (status { $status }).
command-bulk-error-container_changed = The container was recreated after 'bulk begin'. Run 'bulk cancel' and start a new bulk job.
command-bulk-error-already_active = A bulk job is already in progress. Run 'bulk execute' or 'bulk cancel' first.
command-bulk-error-not_active = No bulk job is in progress. Start one with 'bulk begin'.
command-bulk-error-stateful_limit = Stateful bulk jobs are limited to 10,000 operations and 64 MiB of canonical JSON. Nothing from this add was queued. Use bulk run with a file for larger jobs.
command-bulk-error-stateful_journal = A stateful retry must keep the same journal choice as its first execution. Do not add, change, or omit the original journal after writes have started.
command-bulk-error-stateful_add = Cannot add operations after a journaled execution has recorded outcomes. Retry the original job before beginning a new one, or cancel it after reconciling completed writes.
command-bulk-error-confirm_required = Bulk writes in scripts or non-interactive sessions require --yes. Use --dry-run to validate first.
command-bulk-error-declined = Bulk operation was not approved. No writes were sent.
command-bulk-error-journal_open = Could not open journal '{ $file }': { $message }
command-bulk-error-journal_mismatch = The journal has a different format version, account, container, or operation list. Resume only with the matching original operations and journal; creating a new journal cannot identify earlier successes.
command-bulk-error-journal_invalid = The journal is damaged. Refusing to guess which writes can safely be repeated.
command-bulk-error-failed = Bulk run incomplete: { $succeeded } succeeded, { $failed } failed ({ $uncertain } with unknown outcome) (RU charge: { $charge }). Successful writes were not rolled back.
command-bulk-error-budget = Bulk run stopped at the RU budget after { $succeeded } of { $count } operations succeeded (RU charge: { $charge }). Resume writes only with the same journal used for the original run; without one, reconcile completed writes before retrying. If selection exhausted the budget before writes began, increase the budget and select again.
command-bulk-error-item = #{ $index } { $op } '{ $id }': { $status } { $message }

command-export-description = Exports items from a container to a JSON array file, or to a CSV file when the file name ends in .csv.
command-export-description-file = Destination file path, relative to the shell process's local working directory. The success message shows the full path.
command-export-description-database = The database to read from.
command-export-description-container = The container to read from.
command-export-description-query = SELECT query whose results are exported (default: SELECT * FROM c).
command-export-description-max = Maximum number of items to export. 0 means no limit.
command-export-description-format = Command result format: user, json, csv, or table. Does not change the exported file, which is CSV for .csv file names and a JSON array otherwise.
command-export-description-force = Overwrite the destination file if it already exists.
command-export-success = Exported { $count } { $count ->
    [one] item
    *[other] items
} to { $file } (RU charge: { $charge })
command-export-error-missing_file = A destination file path is required.
command-export-error-file_exists = File '{ $file }' already exists. Use --force to overwrite.
command-export-error-destination_directory = Destination '{ $file }' is a directory. Specify a file path instead.
command-export-error-query_failed = Export query failed: { $status } - { $message }
command-export-error-scalar_column_conflict = CSV scalar column '{ $column }' conflicts with an object property. Set COSMOSDB_SHELL_CSV_SCALAR_COLUMN to a different name.

command-import-description = Imports items into a container from a JSON, JSON Lines, or CSV file.
command-import-description-file = Source file path. A .csv extension selects CSV; otherwise JSON arrays, single objects, and sequences of objects (including JSON Lines) are detected automatically.
command-import-description-database = The database to write to.
command-import-description-container = The container to write to.
command-import-description-mode = Write mode: insert (default) or upsert.
command-import-description-format = Command result presentation only: user, json, csv, or table. Omit to use the current output setting. Input file format is detected automatically; array and jsonl are not valid values for this option.
command-import-description-concurrency = Maximum in-flight writes (default: 16). Must be positive. Use 1 for sequential writes and file-order processing.
command-import-description-partition-key = For CSV import, the partition key path. Nested paths (e.g. /address/city) place the matching column under that path.
command-import-description-continue-on-error = Continue importing after individual item write failures. Otherwise stop scheduling writes on the first observed failure and wait for in-flight writes. Parse or validation errors still abort the import.
command-import-description-dry-run = Validate file syntax and item IDs offline without writing items or accessing the target. Does not check target partition keys, permissions, conflicts, or other service constraints.
command-import-progress = Import: { $processed } items processed, { $succeeded } imported, { $failed } failed; elapsed { $elapsed } s, { $rate } items/s (observed RU charge: { $charge })
command-import-progress-compact = Import: { $succeeded } ok, { $failed } failed, { $elapsed } s, { $rate }/s, { $charge } RU
command-import-validation-progress = Dry run: { $processed } items validated offline; elapsed { $elapsed } s, { $rate } items/s; no writes sent
command-import-validation-progress-compact = Dry run: { $processed } validated, { $elapsed } s, { $rate }/s
command-import-success = Imported { $count } { $count ->
    [one] item
    *[other] items
} (RU charge: { $charge })
command-import-success-partial = Imported { $success } { $success ->
    [one] item
    *[other] items
}, { $failed } failed (RU charge: { $charge })
command-import-all-failed = Failed to import all { $count } items
command-import-stopped = Import stopped after { $success } items (RU charge: { $charge }).
command-import-dry-run-success = Dry run: { $count } { $count ->
    [one] item
    *[other] items
} passed offline validation; no items were written. Target partition keys, permissions, conflicts, and other service constraints were not checked.
command-import-dry-run-stopped = Dry run stopped after { $count } items passed offline validation; no items were written. The target container was not checked.
command-import-error-invalid_id = Line { $line }: 'id' must be a non-empty string of at most 1023 UTF-8 bytes and must not contain slash or backslash characters.
command-import-error-missing_file = A source file path is required.
command-import-error-invalid_concurrency = Concurrency must be a positive integer.
command-import-error-invalid_csv = Invalid CSV record at line { $line }.
command-import-error-unnamed_csv_value = Line { $line }, column { $column } has a value but no CSV header. Add a column name before importing.
script-error-argument-count = Function '{ $name }' expects { $expected } { $expected ->
    [one] argument
   *[other] arguments
    }, got { $actual }.
script-error-loop-control = break and continue require an enclosing loop in the same function or script.
script-error-return-context = return requires an enclosing function or script file.
script-error-duplicate-parameter = Duplicate function parameter '{ $name }'.
script-error-command-failed = Command expression '{ $name }' failed.
script-error-expression-failed = Command expression failed.
script-error-call-depth = Maximum function/script call depth of { $limit } exceeded.
script-error-parse-depth = Maximum parser nesting budget of { $limit } exceeded. Simplify the expression or split the script.
script-error-expression-depth = Maximum expression tree depth of { $limit } exceeded. Simplify the expression or split the script.
command-import-error-file_not_found = File '{ $file }' was not found.
command-import-error-blank_line = Line { $line } is blank.
command-import-error-not_object = Line { $line } is not a JSON object.
command-import-error-invalid_document = The file is not a valid JSON document or sequence of JSON objects: { $message }
command-import-error-invalid_line_json = Line { $line } is not valid JSON: { $message }
command-import-error-item_status = Line { $line }: item returned status { $status }.
command-import-error-item_failed = Line { $line }: { $status } - { $message }
command-import-error-some_failed = Failed to import { $failed } of { $total } items.
command-import-error-csv_pk_conflict = CSV column '{ $column }' conflicts with the partition key path '{ $path }': the column holds a scalar value but the path requires it to be a nested object. Rename the column or choose a different partition key path.


command-mkdb-description = Creates a database without shared throughput by default
command-mkdb-description-name = The database name to create
command-mkdb-description-scale = Provision shared database throughput: manual (m) or auto. Omitted by default. Not supported on serverless accounts.
command-mkdb-description-ru = Shared database RU/s (autoscale maximum in auto mode). Specifying --scale or --ru provisions shared throughput (default: auto, 1000 RU/s). Not supported on serverless accounts.
command-mkdb-database_created = Created database { $db }
command-mkdb-database_existing = Using existing database { $db }
command-mkdb-database_created_or_updated = Created or updated database { $db }
command-mkdb-error-only_auto_or_manual_allowed = Only manual or autoscale are allowed. Not both.

command-mkcon-description = Creates a new container in the current database.
command-mkcon-description-name = The container to create.
command-mkcon-description-partition_key = The partition key path(s) for the container. Use a single path (e.g. /categoryId) or comma-separated paths for hierarchical partition keys (e.g. /tenantId,/userId or /tenantId,/userId,/sessionId).
command-mkcon-description-unique_key = Comma-separated paths for one composite unique-key constraint. Do not combine with --unique_key_policy.
command-mkcon-description-unique_key_policy = JSON policy with a uniqueKeys array. Each entry has a paths array and defines a separate constraint on a new container. Do not combine with unique_key.
command-mkcon-error_unique_key_policy_conflict = Specify either unique_key or --unique_key_policy, not both.
command-mkcon-error_invalid_unique_key_policy = Invalid unique-key policy. Supply a JSON object with 1 to 10 uniqueKeys entries, each with a nonempty paths array, and at most 16 paths in total. Paths within a constraint must be distinct and start with /.
command-mkcon-error_existing_unique_key_policy = Container '{ $container }' already exists. Unique-key policies can only be set when creating a new container.
command-mkcon-description-scale = Container throughput mode (manual or auto). Not supported on serverless accounts.
command-mkcon-description-ru = Container max RU/s (default: 1000; omitted on serverless accounts)
command-mkcon-description-database = The database where the container should be created
command-mkcon-CreatedContainer = Created container { $container }
command-mkcon-container_existing = Using existing container { $container }
command-mkcon-container_created_or_updated = Created or updated container { $container }
command-mkcon-error_partition_key_empty = Partition key path cannot be empty. Provide a path that starts with '/', for example: mkcon name /pk.
command-mkcon-error_partition_key_slash = Partition key path must start with a forward slash (/), for example: mkcon name /pk.
command-mkcon-error_invalid_index_policy = Invalid indexing policy JSON. Please provide a valid Cosmos DB indexing policy.
command-mkcon-error-invalid-full-text-policy = Invalid full-text policy: { $detail }
command-mkcon-error-full-text-policy-arm = The --full-text-policy option requires a data-plane connection that can create containers without updating existing ones. It is not supported on the Azure Resource Manager route.
command-create-error-full-text-policy-container-only = The --full-text-policy option is only supported by create container.
command-mkcon-description-index_policy = The indexing policy as a JSON string. Follows the Cosmos DB indexing policy schema.
command-mkcon-description-full-text-policy = The container full-text policy. Pass a JSON object as a quoted value in the shell. Supported for new containers on data-plane connections only.
command-create-description-full-text-policy = { command-mkcon-description-full-text-policy }

command-schema-description = Infers the schema of a container from a bounded sample and returns its partition key, indexing policy summary, an estimated document count, and inferred field types.
command-schema-description-database = The database containing the container
command-schema-description-container = The container to infer the schema for
command-schema-description-sample = Maximum number of documents to sample when inferring field types (1-100, default 20).
command-schema-description-fields-only = Return only sampledDocuments and inferred fields without reading container metadata.

command-index-description = Manages the indexing policy of a container via show, add, remove, and set subcommands.
command-index-description-subcommand = The action to perform: show, add, remove, or set.
command-index-description-paths = The indexing paths to add or remove, or a full indexing policy JSON document for set.
command-index-description-mode = The indexing mode to set (consistent or none).
command-index-description-automatic = Whether automatic indexing is enabled (true or false).
command-index-description-database = The database containing the container
command-index-description-container = The container to read/update the indexing policy for
command-index-updated = Indexing policy updated successfully.
command-index-error-missing_subcommand = Missing subcommand. Use one of: show, add, remove, set.
command-index-error-invalid_subcommand = Unknown subcommand '{ $subcommand }'. Use one of: show, add, remove, set.
command-index-error-missing_paths = No paths provided. Specify at least one path, for example: index add /address/*.
command-index-error-missing_set_args = Nothing to set. Provide --mode, --automatic, or a full indexing policy JSON document.
command-index-error-invalid_automatic = Invalid value for --automatic. Use true or false.
command-index-error-invalid_mode = Invalid value for --mode. Use consistent or none.
command-index-error-show_no_args = 'index show' does not take any arguments. Use 'index show' to display the current policy.
command-index-error-invalid_policy = Invalid indexing policy JSON. Please provide a valid Cosmos DB indexing policy.
command-index-error-no_policy = The container has no indexing policy configured.

command-ttl-description = Views or changes the time-to-live (TTL) of a container via show, set, on, and off subcommands. Use --analytical to target the analytical store TTL.
command-ttl-description-subcommand = The action to perform: show, set, on, or off.
command-ttl-description-seconds = The time-to-live in seconds for the set subcommand (must be positive).
command-ttl-description-analytical = Target the container's analytical store TTL instead of the default item TTL.
command-ttl-description-database = The database containing the container.
command-ttl-description-container = The container to read/update the TTL for.
command-ttl-updated = Time-to-live updated successfully.
command-ttl-analytical-updated = Analytical store time-to-live updated successfully.
command-ttl-status-disabled = Time-to-live for { $container }: disabled.
command-ttl-status-no-default = Time-to-live for { $container }: enabled, with expiration set per item.
command-ttl-status-enabled = Time-to-live for { $container }: items expire after { $seconds } seconds.
command-ttl-analytical-status-disabled = Analytical store time-to-live for { $container }: disabled.
command-ttl-analytical-status-indefinite = Analytical store time-to-live for { $container }: indefinite retention.
command-ttl-analytical-status-enabled = Analytical store time-to-live for { $container }: data retained for { $seconds } seconds.
command-ttl-error-missing_subcommand = Missing subcommand. Use one of: show, set, on, off.
command-ttl-error-invalid_subcommand = Unknown subcommand '{ $subcommand }'. Use one of: show, set, on, off.
command-ttl-error-missing_seconds = No seconds value provided. Specify a positive number of seconds, for example: ttl set 86400.
command-ttl-error-invalid_seconds = Invalid seconds value '{ $seconds }'. Provide a positive number of seconds, or use 'ttl on' to enable and 'ttl off' to disable.
command-ttl-error-show_no_args = 'ttl show' does not take any arguments. Use 'ttl show' to display the current configuration.
command-ttl-error-toggle_no_args = This subcommand does not take a seconds value. Use 'ttl set <seconds>' to specify a TTL in seconds.

command-conflict-description = Views or changes the conflict resolution policy of a container via show and set subcommands.
command-conflict-description-subcommand = The action to perform: show or set.
command-conflict-description-mode = The conflict resolution mode to set (lastWriterWins or custom).
command-conflict-description-path = The conflict resolution path for last-writer-wins mode, for example /_ts.
command-conflict-description-procedure = The stored procedure id that resolves conflicts for custom mode.
command-conflict-description-database = The database containing the container.
command-conflict-description-container = The container to read/update the conflict resolution policy for.
command-conflict-updated = Conflict resolution policy updated successfully.
command-conflict-status-lww = Conflict resolution for { $container }: last writer wins, using path { $value }.
command-conflict-status-custom = Conflict resolution for { $container }: custom, using procedure { $value }.
command-conflict-status-custom-manual = Conflict resolution for { $container }: custom, conflicts require manual resolution.
command-conflict-error-missing_subcommand = Missing subcommand. Use one of: show, set.
command-conflict-error-invalid_subcommand = Unknown subcommand '{ $subcommand }'. Use one of: show, set.
command-conflict-error-missing_set_args = Nothing to set. Provide --mode, --path, or --procedure.
command-conflict-error-invalid_mode = Invalid value for --mode. Use lastWriterWins or custom.
command-conflict-error-missing_procedure = Custom conflict resolution requires a stored procedure. Provide --procedure <name>.
command-conflict-error-path_with_custom = --path cannot be used with custom mode. Use --procedure to name the resolving stored procedure.
command-conflict-error-procedure_with_lww = --procedure cannot be used with lastWriterWins mode. Use --path to name the resolution path.
command-conflict-error-path_and_procedure = --path and --procedure cannot be combined. Use --path for lastWriterWins or --procedure for custom.

command-throughput-description = Views or changes the provisioned throughput (RU/s) of a database or container via show, set, manual, and autoscale subcommands.
command-throughput-description-subcommand = The action to perform: show, set, manual, or autoscale.
command-throughput-description-ru = The throughput in RU/s to provision (manual RU/s for set/manual, maximum RU/s for autoscale).
command-throughput-description-database = The database to target, or that contains the target container.
command-throughput-description-container = The container to read/update the throughput for.
command-throughput-description-yes = Skip the confirmation prompt before applying a throughput change.
command-throughput-description-dry-run = Preview the change (current vs. planned throughput) without applying it.
command-throughput-updated = Throughput updated successfully.
command-throughput-confirm_summary = About to set { $mode } throughput to { $ru } RU/s on '{ $resource }'. This may affect your bill.
command-throughput-confirm = Apply this throughput change
command-throughput-cancelled = Throughput change cancelled.
command-throughput-label-scope = Scope
command-throughput-label-resource = Resource
command-throughput-label-mode = Mode
command-throughput-label-throughput = Throughput (RU/s)
command-throughput-label-max = Max throughput (RU/s)
command-throughput-label-min = Min throughput (RU/s)
command-throughput-scope-database = Database
command-throughput-scope-container = Container
command-throughput-mode-autoscale = Autoscale
command-throughput-mode-manual = Manual
command-throughput-mode-none = Not configured
command-throughput-dry-run-label-current = Current
command-throughput-dry-run-label-planned = Planned
command-throughput-dry-run-mode_value = { $mode }, { $ru } RU/s
command-throughput-dry-run-note = Dry run: no change was applied.
command-throughput-error-missing_subcommand = Missing subcommand. Use one of: show, set, manual, autoscale.
command-throughput-error-invalid_subcommand = Unknown subcommand '{ $subcommand }'. Use one of: show, set, manual, autoscale.
command-throughput-error-missing_ru = No throughput value provided. Specify the RU/s, for example: throughput set 4000.
command-throughput-error-invalid_ru = Invalid throughput value '{ $ru }'. Provide a positive number of RU/s.
command-throughput-error-manual_min = Manual throughput must be at least { $min } RU/s. '{ $ru }' is too low.
command-throughput-error-manual_increment = Manual throughput must be a multiple of { $increment } RU/s. '{ $ru }' is not.
command-throughput-error-autoscale_min = Autoscale maximum throughput must be at least { $min } RU/s. '{ $ru }' is too low.
command-throughput-error-autoscale_increment = Autoscale maximum throughput must be a multiple of { $increment } RU/s. '{ $ru }' is not.
command-throughput-error-show_no_args = 'throughput show' does not take any arguments. Use 'throughput show' to display the current throughput.
command-throughput-error-not_configured = Resource '{ $resource }' has no provisioned throughput to change. It may be serverless or use shared database throughput.
command-throughput-error-rbac =
  You do not have permission to change throughput on the selected account.

  Required action: '{ $permission }'
  Principal id: '{ $id }'

  Learn more: https://aka.ms/cosmos-native-rbac

command-throughput-error-mode_switch_unsupported =
  Switching '{ $resource }' to { $mode } throughput is not supported on this connection.

  The Cosmos data-plane SDK can only change the value within the current mode. To switch between manual and autoscale, connect with an Azure AD (token) credential, or use the Azure portal, Azure CLI, or PowerShell.
command-sproc-description = Manages stored procedures on a container via list, show, exists, create, exec, edit, and delete subcommands.
command-sproc-description-subcommand = The action to perform: list, show, exists, create, exec, edit, or delete.
command-sproc-description-name = The stored procedure id.
command-sproc-description-value = The JavaScript file to read for create, or the JSON array of arguments for exec.
command-sproc-description-partition-key = The partition key used to target a partition when executing a stored procedure. Use { "{" }{ "}" } for an undefined value.
command-sproc-description-force = Replace the stored procedure if it already exists.
command-sproc-description-database = The database containing the container.
command-sproc-description-container = The container that owns the stored procedures.
command-sproc-created = Created stored procedure '{ $name }' (RU charge: { $charge }).
command-sproc-replaced = Replaced stored procedure '{ $name }' (RU charge: { $charge }).
command-sproc-deleted = Deleted stored procedure '{ $name }' (RU charge: { $charge }).
command-sproc-executed = Executed stored procedure '{ $name }' (RU charge: { $charge }).
command-sproc-edit-launching = Editing stored procedure '{ $name }' with { $editor }.
command-sproc-edit-unchanged = Stored procedure '{ $name }' was not changed.
command-sproc-edit-exit-nonzero = Editor '{ $editor }' exited with status { $code }.
command-sproc-edit-wait = The editor returned immediately. Finish editing, save the file, then press Enter to continue...
command-sproc-create-preview = Stored procedure '{ $name }':
command-sproc-create-confirm = Create this stored procedure
command-sproc-create-discarded = Discarded stored procedure '{ $name }'.
command-sproc-list-empty = No stored procedures found.
command-sproc-list-title = Stored procedures
command-sproc-list-column-id = Id
command-sproc-list-column-modified = Last Modified
command-sproc-list-column-size = Size (chars)
command-sproc-exists-yes = Stored procedure '{ $name }' exists.
command-sproc-exists-no = Stored procedure '{ $name }' does not exist.
command-sproc-error-missing_subcommand = Missing subcommand. Use one of: list, show, exists, create, exec, edit, delete.
command-sproc-error-invalid_subcommand = Unknown subcommand '{ $subcommand }'. Use one of: list, show, exists, create, exec, edit, delete.
command-sproc-error-missing_name = Missing stored procedure name. Specify the id, for example: sproc show myProc.
command-sproc-error-missing_file = No source provided. Specify a JavaScript file or pipe the body in, for example: sproc create myProc ./myProc.js.
command-sproc-error-file_not_found = File not found: '{ $file }'.
command-sproc-error-already_exists = Stored procedure '{ $name }' already exists. Use --force to replace it.
command-sproc-error-not_found = Stored procedure '{ $name }' was not found.
command-sproc-error-invalid_params = Invalid parameters. Provide a JSON array of arguments, for example: '["a", 1, true]'.
command-sproc-error-invalid_pk = Invalid partition key JSON. Use { "{" }{ "}" }, a JSON scalar, or an array of one to three string, finite number, boolean, null, or { "{" }{ "}" } components. Non-empty objects and nested arrays are not supported.
command-sproc-error-missing_partition_key = A partition key is required to execute a stored procedure. Use --partition-key.
command-sproc-error-not_interactive = 'sproc edit' needs an interactive terminal and cannot run from a script or piped input.
command-sproc-error-no_editor = No editor found. Set $VISUAL or $EDITOR to your preferred editor.

command-udf-description = Manages user-defined functions on a container via list, show, exists, create, edit, and delete subcommands.
command-udf-description-subcommand = The action to perform: list, show, exists, create, edit, or delete.
command-udf-description-name = The user-defined function id.
command-udf-description-value = The JavaScript file to read for create.
command-udf-description-force = Replace the user-defined function if it already exists.
command-udf-description-database = The database containing the container.
command-udf-description-container = The container that owns the user-defined functions.
command-udf-created = Created user-defined function '{ $name }' (RU charge: { $charge }).
command-udf-replaced = Replaced user-defined function '{ $name }' (RU charge: { $charge }).
command-udf-deleted = Deleted user-defined function '{ $name }' (RU charge: { $charge }).
command-udf-edit-launching = Editing user-defined function '{ $name }' with { $editor }.
command-udf-edit-unchanged = User-defined function '{ $name }' was not changed.
command-udf-edit-exit-nonzero = Editor '{ $editor }' exited with status { $code }.
command-udf-edit-wait = The editor returned immediately. Finish editing, save the file, then press Enter to continue...
command-udf-create-preview = User-defined function '{ $name }':
command-udf-create-confirm = Create this user-defined function
command-udf-create-discarded = Discarded user-defined function '{ $name }'.
command-udf-list-empty = No user-defined functions found.
command-udf-list-title = User-defined functions
command-udf-list-column-id = Id
command-udf-list-column-size = Size (chars)
command-udf-exists-yes = User-defined function '{ $name }' exists.
command-udf-exists-no = User-defined function '{ $name }' does not exist.
command-udf-error-missing_subcommand = Missing subcommand. Use one of: list, show, exists, create, edit, delete.
command-udf-error-invalid_subcommand = Unknown subcommand '{ $subcommand }'. Use one of: list, show, exists, create, edit, delete.
command-udf-error-missing_name = Missing user-defined function name. Specify the id, for example: udf show myFunc.
command-udf-error-missing_file = No source provided. Specify a JavaScript file or pipe the body in, for example: udf create myFunc ./myFunc.js.
command-udf-error-file_not_found = File not found: '{ $file }'.
command-udf-error-already_exists = User-defined function '{ $name }' already exists. Use --force to replace it.
command-udf-error-not_found = User-defined function '{ $name }' was not found.
command-udf-error-not_interactive = 'udf edit' needs an interactive terminal and cannot run from a script or piped input.
command-udf-error-no_editor = No editor found. Set $VISUAL or $EDITOR to your preferred editor.

command-trigger-description = Manages triggers on a container via list, show, exists, create, edit, and delete subcommands.
command-trigger-description-subcommand = The action to perform: list, show, exists, create, edit, or delete.
command-trigger-description-name = The trigger id.
command-trigger-description-value = The JavaScript file to read for create.
command-trigger-description-type = The trigger type for create: pre or post.
command-trigger-description-operation = The operation the trigger fires on: all, create, replace, delete, or update. Defaults to all.
command-trigger-description-force = Replace the trigger if it already exists.
command-trigger-description-database = The database containing the container.
command-trigger-description-container = The container that owns the triggers.
command-trigger-created = Created trigger '{ $name }' (RU charge: { $charge }).
command-trigger-replaced = Replaced trigger '{ $name }' (RU charge: { $charge }).
command-trigger-deleted = Deleted trigger '{ $name }' (RU charge: { $charge }).
command-trigger-edit-launching = Editing trigger '{ $name }' with { $editor }.
command-trigger-edit-unchanged = Trigger '{ $name }' was not changed.
command-trigger-edit-exit-nonzero = Editor '{ $editor }' exited with status { $code }.
command-trigger-edit-wait = The editor returned immediately. Finish editing, save the file, then press Enter to continue...
command-trigger-create-preview = Trigger '{ $name }':
command-trigger-create-confirm = Create this trigger
command-trigger-create-discarded = Discarded trigger '{ $name }'.
command-trigger-list-empty = No triggers found.
command-trigger-list-title = Triggers
command-trigger-list-column-id = Id
command-trigger-list-column-type = Type
command-trigger-list-column-operation = Operation
command-trigger-list-column-size = Size (chars)
command-trigger-exists-yes = Trigger '{ $name }' exists.
command-trigger-exists-no = Trigger '{ $name }' does not exist.
command-trigger-error-missing_subcommand = Missing subcommand. Use one of: list, show, exists, create, edit, delete.
command-trigger-error-invalid_subcommand = Unknown subcommand '{ $subcommand }'. Use one of: list, show, exists, create, edit, delete.
command-trigger-error-missing_name = Missing trigger name. Specify the id, for example: trigger show myTrigger.
command-trigger-error-missing_file = No source provided. Specify a JavaScript file or pipe the body in, for example: trigger create myTrigger ./myTrigger.js --type pre.
command-trigger-error-file_not_found = File not found: '{ $file }'.
command-trigger-error-already_exists = Trigger '{ $name }' already exists. Use --force to replace it.
command-trigger-error-not_found = Trigger '{ $name }' was not found.
command-trigger-error-missing_type = A trigger type is required. Use --type pre or --type post.
command-trigger-error-invalid_type = Invalid trigger type '{ $type }'. Use pre or post.
command-trigger-error-invalid_operation = Invalid trigger operation '{ $operation }'. Use all, create, replace, delete, or update.
command-trigger-error-not_interactive = 'trigger edit' needs an interactive terminal and cannot run from a script or piped input.
command-trigger-error-no_editor = No editor found. Set $VISUAL or $EDITOR to your preferred editor.

command-ls-description = List resources in the current context.
command-ls-description-filter = The filter pattern.
command-ls-description-max = Maximum number of items returned when listing container items. Defaults to 100 if omitted. Use 0 or a negative value for no limit.
command-ls-description-format = { command-query-description-format }
command-ls-description-recursive = List items recursively
command-ls-description-database = The database to list from
command-ls-description-container = The container to list items from
command-ls-description-key = The property to match against (default: container partition key property)
command-ls-found_items =
    { $count ->
        [0] no items found in container { $container }.
        [one] found { $display } item in container { $container }.
       *[other] found { $display } items in container { $container }.
    }
command-ls-found_databases =
    { $count ->
        [0] no databases found.
        [one] found { $display } database.
       *[other] found { $display } databases.
    }
command-ls-found_containers =
    { $count ->
        [0] no containers found in database { $database }.
        [one] found { $display } container in database { $database }.
       *[other] found { $display } containers in database { $database }.
    }
command-ls-empty_databases_hint = No databases were returned. If you expected some, the connected identity may lack account-level read access, or you may be connected to a different account. Run 'connect' to verify the target account.
command-ls-empty_containers_hint = No containers were returned for database { $database }. If you expected some, the connected identity may lack read access to this database, or you may be targeting the wrong account.
command-ls-table-header-database = Database
command-ls-table-header-container = Container
command-ls-error-request_failed = List request failed with status code { $statusCode } ({ $status }).
command-ls-error-no_content_stream = The list request completed, but Cosmos DB returned no response body. This is not an empty-container result; retry the command and use --verbose if it keeps happening.
command-ls-error-empty_content = The list request completed, but Cosmos DB returned an empty response body. This is not an empty-container result; retry the command and use --verbose if it keeps happening.
command-results-limit_reached =
    { $count ->
        [one] Results limited to { $count } item. Use --max to change the limit or --max 0 for no limit.
       *[other] Results limited to { $count } items. Use --max to change the limit or --max 0 for no limit.
    }

command-watch-description = Tail the change feed of a container, streaming new and modified items as they arrive.
command-watch-description-from-beginning = Start from the beginning of the change feed instead of from now.
command-watch-description-partition-key = Scope the change feed to a single partition key value. Use { "{" }{ "}" } for an undefined value.
command-watch-description-max = Stop after receiving this many changes. Required and positive in machine mode. In interactive mode, omit or use 0 or a negative value to follow until Ctrl+C.
command-watch-description-interval = Seconds to wait between change feed polls once caught up. Defaults to 1; values below 0.1 are clamped.
command-watch-description-format = { command-query-description-format }
command-watch-description-database = The database containing the container to watch.
command-watch-description-container = The container to watch.
command-watch-started = Watching changes in { $container }. Press Ctrl+C to stop.
command-watch-stopped = Stopped watching after { $count } changes.
command-watch-error-request_failed = Change feed request failed with status code { $statusCode } ({ $status }).
command-watch-error-invalid_interval = Interval value '{ $interval }' is invalid. Specify a finite number of seconds.
command-watch-error-machine_max_required = Machine-mode watch requires a positive --max value. Use interactive mode to follow changes without a limit.

command-jq-description = Commandline JSON processor
command-jq-description-args = Arguments for the jq command
command-filter-description = Filter and transform piped JSON with the native filter expression language
command-filter-description-expression = Filter expression to evaluate against the piped JSON input
command-filter-error-no_expression = Filter expression is missing.
command-filter-error-no_input = The filter command requires piped JSON input.
command-filter-error-invalid_input = The filter command can only process JSON input.
command-filter-error-trailing_tokens = Unexpected '{ $token }' after the filter expression. Check for stray characters or unbalanced quotes.
command-filter-error-not_json = The filter requires JSON input to evaluate '{ $context }'.
command-filter-error-argument_count = The '{ $name }' filter expects { $expected } argument(s).
command-filter-error-unknown_builtin = Unknown filter builtin '{ $name }'.
command-filter-error-length_type = length supports arrays, objects, strings, and null, not { $type }.
command-filter-error-keys_type = keys requires an object input, not { $type }.
command-filter-error-map_type = map requires an array input, not { $type }.
command-filter-error-select_type = select requires an array input, not { $type }.
command-filter-error-sort_by_type = sort_by requires an array input, not { $type }.
command-filter-error-property_type = Cannot read property '{ $name }' from { $type }.
command-filter-error-index_type = Cannot index { $type } with [{ $index }].
command-filter-error-iterate_type = Cannot iterate over { $type }.
command-filter-error-evaluation = Failed to evaluate the filter expression: { $message }
command-ftab-description = Render piped JSON as a table
command-ftab-description-fields = Comma-separated field names to include in the table (Optional)
command-ftab-description-take = Limit the number of rendered rows (Optional)
command-ftab-description-sort = Sort rows by a field before rendering. Use field or field:asc|desc (Optional)
command-ftab-description-colorize = Colorize terminal cells using field:value:style rules separated by ';' (Optional)
command-ftab-description-format = Output format: default, markdown, or html (Optional)

command-cls-description = Clears the console screen.

command-exit-description = Exits cosmos db shell.

command-disconnect-description = Disconnect the current connection.
command-disconnect-success = Disconnected from '{ $endpoint }'
command-disconnect-not_connected = Not connected to any account.
command-delete-description = Delete items/container or databases.
command-delete-description-item = The object to delete: item, container or database.
command-delete-description-pattern = The items/container/database to delete.
command-delete-description-force = Skip the interactive shell prompt. MCP still requires explicit user confirmation.
command-delete-description-database = The database for the delete operation
command-delete-description-container = The container for deleting items
command-delete-description-dry-run = Preview the deletion without applying it.
command-delete-error-invalid_item_type = You need to specify an item type: 'item', 'database' or 'container' as first parameter.

command-create-description = Creates items/container or databases.
command-create-description-item = The object to create item, container or database.
command-create-description-name = The container or database name to create.
command-create-description-partition_key = { command-mkcon-description-partition_key }
command-create-description-unique_key = { command-mkcon-description-unique_key }
command-create-description-unique_key_policy = { command-mkcon-description-unique_key_policy }
command-create-error_unique_key_policy_only_for_containers = The --unique_key_policy option is only valid for `create container`.
command-create-description-scale = Throughput mode: manual (m) or auto. Databases default to no shared throughput; specify --scale or --ru to provision it. Containers default to auto. Not supported on serverless accounts.
command-create-description-ru = Database or container RU/s (autoscale maximum in auto mode; default: 1000 when throughput is provisioned). Databases omit shared throughput unless --scale or --ru is specified. Not supported on serverless accounts.
command-create-description-data = JSON data for the item to create
command-create-description-database = The database for the create operation
command-create-description-container = The container for creating items
command-create-description-index_policy = { command-mkcon-description-index_policy }
command-create-description-force = { command-mkitem-description-force }
command-create-error-container_name_required = Create container requires a container name.
command-create-error-partition_key_required = Create container requires a partition key path that starts with '/', for example: create container name /pk. Learn more: https://github.com/Azure/CosmosDBShell/blob/main/docs/commands.md#create
command-create-error-database_name_required = Create database requires a database name.
command-create-error-invalid_item_type = { command-delete-error-invalid_item_type }
command-create-error-force_only_for_items = The --force/--upsert option is only valid for `create item`.

command-connect-description = Connect command.
command-connect-description-connectionString = The account connection string can be a plain url with browser access token or a full connection string with AccountEndpoint and AccountKey values.
command-connect-description-hint = Avoids the account prompt and pre-populates the username of the account to login.
command-connect-description-key = Account key for authentication
command-connect-description-endpoint = Account endpoint URL
command-connect-description-mode = Connection mode: 'direct' (default) or 'gateway'
command-connect-description-tenant = The Entra ID tenant ID to authenticate against.
command-connect-description-authority-host = The authority host URL (The default is https://login.microsoftonline.com/).
command-connect-description-managed-identity = The client ID of a user-assigned managed identity to authenticate with.
command-connect-description-azure-cli = Use the signed-in Azure CLI (az login) identity for authentication. Bypasses managed identity, which is useful in environments such as Azure Cloud Shell where the managed identity may lack Cosmos DB data-plane access.
command-connect-description-subscription = Azure subscription ID for ARM database and container operations. Must be paired with --resource-group.
command-connect-description-resource-group = Azure resource group name for ARM database and container operations. Must be paired with --subscription.
command-connect-error-no_endpoint = An account endpoint or connection string must be specified.
command-connect-connected = Connected to account '{ $account }'
command-connect-emulator-connected = Connected to local Cosmos DB emulator at { $endpoint }
command-connect-emulator-detected = Emulator endpoint detected, using well-known account key and gateway mode.
command-connect-switching = Disconnecting from '{ $endpoint }'...
command-connect-not_connected = Not connected to any Cosmos DB account.
command-connect-not_connected-usage-header = Use 'connect <endpoint>' to authenticate. Common forms:
command-connect-not_connected-usage-footer = Run 'help connect' for the full list of options.
command-connect-info-title = Connection Information
command-connect-info-property = Property
command-connect-info-value = Value
command-connect-info-account = Account
command-connect-info-arm-account = ARM Account
command-connect-info-endpoint = Endpoint
command-connect-info-mode = Connection Mode
command-connect-info-read-regions = Read Regions
command-connect-info-write-regions = Write Regions
command-connect-info-location = Current Location
command-connect-info-credential = Credential
command-pwd-description = Shows the current Cosmos DB location and local working directory.
command-pwd-cosmos-location = Cosmos location
command-pwd-local-directory = Local directory
command-pwd-not-connected = not connected
command-connect-rbac-error =
  You need the 'Data Contributor' RBAC role permission to enable all
  Azure Databases Extension features for the selected account.

  Principal id: '{ $id }'

  It should be enough to run:
  az cosmosdb sql role assignment create --account-name $accountName --resource-group $resourceGroupName --scope "/" --principal-id "{ $id }" --role-definition-id "00000000-0000-0000-0000-000000000002"

  Learn more: https://aka.ms/cosmos-native-rbac

command-cd-description = Changes to container or database
command-cd-description-item = The database or container to select.
command-cd-description-database = The database to navigate to
command-cd-description-container = The container to navigate to
command-cd-description-quiet = Suppress output messages
command-cd-error-failed_change = Failed to change to { $item }: { $msg }
command-cd-changed_to_db = Changed to database { $db }
command-cd-changed_to_connected_state = Changed to connected state.
command-cd-changed_to_container = Changed to container { $container }
command-cd-error-item_empty = Invalid operation - item was empty
command-cd-error-cant_change_inside_container = Can't change from in a container
command-cd-error-database_does_not_exist = Database '{ $db }' not found.
command-cd-error-container_does_not_exist = Container '{ $container }' not found.
command-cd-error-item_and_options = Cannot specify both path and --database/--container options.
command-cd-error-path_too_deep = '{ $path }' goes beyond the /database/container hierarchy. Use 'cd ..' to go up first, or use an absolute path like '/database/container'.

command-cat-description = Displays a file
command-cat-description-path = The path of the file to view.
command-cat-description-encoding = File encoding (utf8, utf16, ascii)

command-edit-description = Opens a file in an external editor and waits for it to close.
command-edit-description-path = The path of the file to edit (created if it does not exist).
command-edit-missing-path = 'edit' requires a file path.
command-edit-not-interactive = 'edit' needs an interactive terminal and cannot run from a script or piped input.
command-edit-create-failed = Could not create '{ $path }': { $message }
command-edit-no-editor = No editor found. Set $VISUAL or $EDITOR to your preferred editor.
command-edit-launching = Editing { $path } with { $editor }
command-edit-launch-failed = Failed to launch editor '{ $editor }' for { $path }: { $message }
command-edit-exit-nonzero = Editor '{ $editor }' exited with status { $code }.
command-edit-saved = Saved { $path }

command-dir-description = Lists files and directories in the local file system.
command-dir-description-filter = File name pattern filter (e.g., *.json, *.cs)
command-dir-description-directory = The directory to list files from
command-dir-description-recursive = List files recursively in subdirectories
command-dir-description-list = Show file names only (simple list format)
command-dir-directory_not_found = Directory '{ $directory }' not found.
command-dir-access_denied = Access denied: { $message }
command-dir-invalid_filter = Invalid filter pattern: { $message }
command-dir-summary = { $fileCount } { $fileCount ->
    [one] file
    *[other] files
}, { $dirCount } { $dirCount ->
    [one] directory
    *[other] directories
}

command-echo-description = Displays messages.
command-echo-description-messages = The messages to display.
command-echo-description-no_newline = Do not append a newline

command-bucket-description = Manages throughput buckets: client-side bucket selection plus container bucket limits via show, set, and clear.
command-bucket-description-action = The action: a bucket id (0-5) to select client-side, or show, set, or clear for container limits.
command-bucket-description-id = The throughput bucket id (1-5) to set or clear a limit for.
command-bucket-description-percent = The maximum percentage (1-100) of container throughput the bucket may use.
command-bucket-description-database = The database to target, or that contains the target container.
command-bucket-description-container = The container whose throughput bucket limits to read or change.
command-bucket-description-yes = Skip the confirmation prompt before changing a bucket limit.
command-bucket-current = Current throughput bucket: { $bucket }
command-bucket-no_bucket = No throughput bucket is currently set.
command-bucket-reset_bucket = Reset throughput bucket to default.
command-bucket-switched_bucket = Switched to throughput bucket { $bucket }
command-bucket-label-id = Bucket
command-bucket-label-percent = Max throughput %
command-bucket-no_limits = No throughput bucket limits are configured on '{ $resource }'.
command-bucket-set_done = Throughput bucket limit updated successfully.
command-bucket-clear_done = Throughput bucket limit removed successfully.
command-bucket-cancelled = Throughput bucket change cancelled.
command-bucket-confirm = Apply this throughput bucket change
command-bucket-confirm_set_summary = About to limit bucket { $id } to { $percent }% of throughput on '{ $container }'.
command-bucket-confirm_clear_summary = About to remove the limit for bucket { $id } on '{ $container }'.
command-bucket-error-invalid_subcommand = Unknown bucket action '{ $subcommand }'. Use a bucket id (0-5), or one of: show, set, clear.
command-bucket-error-unexpected_args = Unexpected arguments. Use 'bucket' or 'bucket <0-5>' for client selection, or 'bucket show|set|clear' for container limits.
command-bucket-error-container_required = A container is required. Move into a container or pass --container.
command-bucket-error-missing_id = Missing bucket id. Specify a bucket id (1-5), for example: bucket set 3 50.
command-bucket-error-invalid_id = Invalid bucket id '{ $id }'. Valid range is 1-5.
command-bucket-error-missing_percent = Missing percentage. Specify a value (1-100), for example: bucket set 3 50.
command-bucket-error-invalid_percent = Invalid percentage '{ $percent }'. Valid range is 1-100.
command-bucket-error-not_configured = Resource '{ $resource }' has no provisioned throughput, so bucket limits cannot be configured. It may be serverless or use shared database throughput.
command-bucket-error-arm_required =
  Throughput bucket limits can only be configured on an Azure AD (Entra) connection.

  Connect with an Entra credential, or use the Azure portal, Azure CLI, or PowerShell. The client-side 'bucket <0-5>' selection still works on any connection.


command-info-description = Shows configuration and usage statistics for the current container, database, or account.
command-info-description-format = Output format (user, json, table, csv)
command-info-error-container-without-database = A container was specified without a database. Provide --database, or run info from within a database or container scope.
command-info-error-partitions-requires-container = --partitions only applies to a container. Specify a container with --database and --container, or run info from within a container scope.
command-info-error-invalid-format = Unknown info output format '{ $format }'. Use 'user', 'json', 'table', or 'csv'.
command-settings-scale-heading = Scale
command-settings-scale-usage = Based on usage, your container throughput will scale from { $min } RU/s (10% of max RU/s) - { $max } RU/s
command-settings-scale-serverless = Throughput settings are not available for serverless accounts.
command-settings-title = Configuration
command-settings-na = N/A
command-settings-ttl-label = Time to Live
command-settings-Off = Off
command-settings-On = On (no default)
command-settings-ttl-seconds = { $seconds } seconds
command-settings-geospatial-label = Geospatial Configuration
command-settings-geospatial-geography = Geography
command-settings-geospatial-geometry = Geometry
command-settings-partition-key-label = Partition key
command-settings-fulltext-title = Full Text Policy
command-settings-fulltext-default-language-label = Default language
command-settings-fulltext-path-label = Full Text Path
command-settings-fulltext-language-label = Language
command-settings-indexing-title = Indexing Policy
command-settings-indexing-mode-label = Indexing mode
command-settings-indexing-automatic-label = Automatic
command-settings-indexing-paths-label = Paths
command-settings-indexing-paths-value = { $included } included, { $excluded } excluded
command-settings-indexing-composite-label = Composite indexes
command-settings-indexing-spatial-label = Spatial indexes
command-settings-indexing-vector-label = Vector indexes
command-settings-rbac-error =
  You need the '{ $permission }' RBAC role permission for '{ $request }' for the selected account.

  Principal id: '{ $id }'

  Learn more: https://aka.ms/cosmos-native-rbac
command-settings-overview = Overview
command-settings-read_locations = Read Locations
command-settings-write_locations = Write Locations
command-settings-subscription_id = Subscription ID
command-settings-account_id = Account ID
command-settings-uri = URI
command-settings-not-available = N/A
command-info-description-database = Target database name
command-info-description-container = Target container name
command-info-description-partitions = Add the per-physical-partition document distribution (consumes request units)
command-info-description-detailed = Add storage breakdown and top partition keys (performs a full scan and consumes request units)
command-settings-usage-heading = Usage

command-stats-na = N/A
command-stats-database-heading = Database Statistics
command-stats-label-document-count = Document count
command-stats-label-data-size = Data size
command-stats-label-index-size = Index size
command-stats-label-total-size = Total size
command-stats-throughput-heading = Throughput
command-stats-throughput-max = Max RU/s
command-stats-throughput-min = Min RU/s
command-stats-partitions-heading = Physical Partition Distribution
command-stats-partitions-col-partition = Partition
command-stats-partitions-col-count = Document count
command-stats-partitions-col-share = Share
command-stats-partitions-skew = Largest partition holds { $percent }% of documents.
command-stats-partitions-cost-note = Scanning partitions consumes request units.
command-stats-detailed-heading = Top Partition Keys
command-stats-detailed-col-key = Partition key value
command-stats-detailed-col-count = Document count
command-stats-detailed-cost-note = Computing top partition keys performs a full scan and consumes request units.
command-stats-database-label-id = Database
command-stats-database-label-container-count = Containers
command-stats-database-label-total-documents = Total documents
command-stats-database-label-total-size = Total size
command-stats-database-shared-throughput-none = No shared throughput configured.
command-stats-containers-heading = Containers
command-stats-containers-col-name = Container
command-stats-containers-col-count = Documents
command-stats-containers-col-size = Size
command-stats-account-label-database-count = Databases
command-stats-account-label-total-containers = Total containers
command-stats-account-label-total-documents = Total documents
command-stats-account-label-total-size = Total size
command-stats-account-databases-heading = Databases
command-stats-account-databases-col-name = Database
command-stats-account-databases-col-containers = Containers
command-stats-account-databases-col-count = Documents
command-stats-account-databases-col-size = Size
command-stats-account-detailed-cost-note = Aggregating account totals reads every container's quota and consumes request units.
command-stats-session-heading = Session Usage
command-stats-session-request-charge = Observed request charge (RUs)
command-stats-session-charged-operations = Charged operations
command-stats-session-request-charge-warning-threshold = Warning threshold (RUs)
warning-session-request-charge-threshold-reached = Session request charge { $requestCharge } RUs has reached the configured warning threshold of { $warningThreshold } RUs.
error-session-variable-read-only = Variable '${ $name }' is read-only.
error-session-request-charge-warning-threshold-invalid = Variable '$sessionRequestChargeWarningThreshold' must be a non-negative number. Set it to 0 to disable the warning.

command-version-description = Displays the version of Cosmos DB Shell.
command-version = Cosmos Shell version: { $version }
command-version-mcp = MCP running on port { $mcp_port}
command-version-mcp-off = MCP server is off.
command-version-repo = Report issues at [link={ $url }]{ $url }[/]

command-whoami-description = Shows the authenticated identity and credential type for the current connection.
command-whoami-description-format = { command-query-description-format }
command-whoami-title = Identity
command-whoami-credential-type = Credential Type
command-whoami-principal-id = Principal Id
command-whoami-tenant-id = Tenant Id
command-whoami-application-id = Application Id
command-whoami-user-principal-name = User Principal Name
command-whoami-display-name = Display Name
command-whoami-identity-type = Identity Type
command-whoami-token-expires = Token Expires
command-whoami-key-auth-note = Connected with account-key or emulator credentials; no Entra identity is available.
command-whoami-token-error = Could not acquire an access token to determine identity: { $message }

command-can-i-description = Probes whether the current identity can perform an action against a container without mutating data.
command-can-i-description-action = The action to probe: read, query, write, or manage.
command-can-i-description-database = The database to probe (defaults to the current database).
command-can-i-description-container = The container to probe (defaults to the current container).
command-can-i-description-format = { command-query-description-format }
command-can-i-title = Access Check
command-can-i-action = Action
command-can-i-scope = Scope
command-can-i-decision = Decision
command-can-i-method = Method
command-can-i-status = Status Code
command-can-i-invalid-action = Unknown action '{ $action }'. Use read, query, write, or manage.
command-can-i-requires-container = A container is required. Provide --database and --container, or run can-i from within a container scope.
command-can-i-manage-note = 'manage' cannot be probed on the data plane without a mutating or control-plane operation.
command-can-i-key-note = Connected with a master key (account-key or emulator); all data actions are permitted.
command-can-i-write-heuristic-note = Heuristic: write access is inferred from delete permission via a non-mutating probe.
command-can-i-throttled-note = Request was throttled (429); the action appears permitted.
command-can-i-unexpected-status = The probe returned an unexpected status ({ $status }); access could not be determined.
command-can-i-query-notfound-note = The query returned 404 Not Found; the target database or container may not exist, so query access could not be determined.

help-RequiredWord = Required.
help-ErrorsHeadingText = ERROR(S):
help-UsageHeadingText  = USAGE:
help-UsageSynopsis = { $command } [options] [-c|-k <command>...]
help-CommandTailNote = Everything after -c / -k (or /c, /k) is taken as the command (no quoting needed). App-level options must come before -c / -k.
help-OptionsHeadingText = OPTIONS:
help-NotesHeadingText = NOTES:
help-HelpOptionDescription = Show this help text and exit.
help-VersionOptionDescription = Show product version and exit.
help-OptionGroupWord = Group
help-HelpCommandScreenText = Display this help screen.
help-HelpCommandMoreText = Display more information on a specific command.
help-VersionCommandText = Display version information.
help-cmd = Specifies the command you want to carry out.

help-SentenceMutuallyExclusiveSetErrors =
  { $count ->
    [one] -> Option '{ $option }' is not compatible with: { $incompat }
    *[other] -> Options '{ $option }' are not compatible with: { $incompat }
  }
help-error-BadFormatTokenError = Token '{ $token }' is not recognized.
help-error-MissingValueOptionError = Option '{ $option }' has no value.
help-error-UnknownOptionError = Option '{ $option }' is unknown.
help-error-UnknownArgumentError = Unrecognized argument '{ $argument }'.
help-error-MissingRequiredOptionError1 = A required value not bound to option name is missing.
help-error-MissingRequiredOptionError2 = Required option '{ $option }' is missing.
help-error-BadFormatConversionError1 = A value not bound to option name is defined with a bad format.
help-error-BadFormatConversionError2 = Option '{ $option }' is defined with a bad format.
help-error-SequenceOutOfRangeError1 = A sequence value not bound to option name is defined with few items than required.
help-error-SequenceOutOfRangeError2 = "A sequence option '{ $option }' is defined with fewer or more items than required.
help-error-BadVerbSelectedError = Verb '{ $token }' is not recognized.
help-error-NoVerbSelectedError = No verb selected.
help-error-RepeatedOptionError = Option '{ $option }' is defined multiple times.
help-error-SetValueExceptionError = Error setting value to option '{ $option }': { $message }
help-error-MissingGroupOptionError = At least one option from group '{ $option }"' ({ $req_options }) is required.
help-error-GroupOptionAmbiguityError= Both SetName and Group are not allowed in option: ({ $option })

help-ExecuteAndContinue = Execute the specified command, then keep the shell running.
help-ExecuteAndQuit = Execute the specified command, then exit.
help-ColorSystem = Color system: 0=off, 1=standard, 2=true color (default: 2).
help-ClearHistory = Clears command history and exits.
help-ConnectionString = The endpoint URL or connection string to connect to.
help-ConnectionMode = Connection mode: 'direct' (default) or 'gateway'
help-ConnectTenant = The Entra ID tenant ID to authenticate against at startup.
help-ConnectHint = Login hint for browser authentication at startup.
help-ConnectAuthorityHost = The authority host URL at startup (default: https://login.microsoftonline.com/).
help-ConnectManagedIdentity = The client ID of a user-assigned managed identity at startup.
help-ConnectSubscription = Azure subscription ID for ARM database and container operations at startup.
help-ConnectResourceGroup = Azure resource group name for ARM database and container operations at startup.
help-ConnectVSCodeCredential = Use Visual Studio Code credential for authentication at startup.
help-ConnectAzureCli = Use the signed-in Azure CLI (az login) identity for authentication at startup.
help-StartupDatabase = Navigate to this database after connecting at startup.
help-StartupContainer = Navigate to this container after connecting at startup. Requires --database.
help-EnableMcpServer = Enable MCP server for programmatic control of the shell
help-EnableLspServer = Enable Language Server Protocol (LSP) server for editor integration
help-McpPort = Enable MCP HTTP server with Streamable HTTP and legacy SSE. Optionally specify a port with --mcp <port>; default is 6128.
help-Verbose = Print full exception details instead of only the message.
help-Theme = Color theme profile to apply at startup. Falls back to the COSMOSDB_SHELL_THEME environment variable.
help-Diagnostics = Write timestamped diagnostic logs to a file. Optionally specify a path with --diagnostics <path>; defaults to a timestamped file in the shell configuration directory.
help-Otel = Enable distributed tracing so requests carry a sampled W3C traceparent. Optionally specify an OTLP endpoint with --otel <endpoint>; falls back to the OTEL_EXPORTER_OTLP_ENDPOINT environment variable.
mcp-error-invalid-port = Error: --mcp port must be greater than 0.
diagnostics-enabled = Writing diagnostic log to { $path }.
diagnostics-error-create = Error: could not create diagnostic log at '{ $path }': { $message }
otel-error-invalid-endpoint = Error: --otel endpoint '{ $endpoint }' is not a valid absolute URI.

warning-unknown-theme = Unknown theme '{ $name }'. Available themes: { $themes }. Falling back to default.

command-theme-description = Inspects and switches the active color theme.
command-theme-description-action = What to do: 'list', 'show', 'use', 'load', 'validate', 'save', 'edit', 'open', or 'reload' (default lists the active theme).
command-theme-description-name = Theme name (for show/use/save/edit) or path to a TOML file (for load/validate/edit).
command-theme-description-path = Optional path. For 'save' the file path to write (default: ~/.cosmosdbshell/themes/<name>.toml). For 'load' and 'validate' the TOML file to read.
command-theme-description-force = Overwrite an existing file when saving, or seed the built-in profile when editing.
command-theme-description-strict = Treat warnings as errors when validating.
command-theme-active = Active theme: { $name }
command-theme-applied = Switched to theme: { $name }
command-theme-sample-heading = Sample of theme '{ $name }':
command-theme-unknown = Unknown theme '{ $name }'. Available themes: { $themes }
command-theme-unknown-action = Unknown 'theme' action '{ $action }'. Available actions: { $actions }
command-theme-use-missing-name = 'theme use' requires a theme name. Run 'theme list' to see available themes.
command-theme-source-builtin = (built-in)
command-theme-source-file = ({ $path })
command-theme-loaded = Loaded theme '{ $name }' from { $path }
command-theme-load-missing-path = 'theme load' requires a path to a TOML file.
command-theme-load-not-found = Theme file not found: { $path }
command-theme-validated = Theme file is valid: '{ $name }' from { $path }
command-theme-validate-missing-path = 'theme validate' requires a path to a TOML file.
command-theme-validate-summary = { $valid } of { $total } theme file(s) valid in { $directory }.
command-theme-validate-no-files = No theme files found in { $directory }.
command-theme-validate-strict-failed = Theme '{ $name }' has { $count } warning(s); strict mode treats them as errors.
command-theme-saved = Saved theme '{ $name }' to { $path }
command-theme-save-missing-name = 'theme save' requires a theme name.
command-theme-save-invalid-name = Invalid theme name '{ $name }'. When --path is omitted, the name must be a simple filename without path separators or invalid characters.
command-theme-save-exists = File already exists: { $path }. Pass --force to overwrite.
command-theme-save-failed = Failed to save theme to { $path }: { $message }
command-theme-save-hint-reload = Run 'theme reload' to register the new file (or 'theme load { $name }' to register and switch to it).
command-theme-reloaded = Reloaded { $count } theme(s) from { $directory }
command-theme-edit-missing-name = 'theme edit' requires a theme name or path. Run 'theme list' to see available themes.
command-theme-edit-builtin-needs-force = '{ $name }' is a built-in theme and has no editable file. Pass --force to copy it to { $path } and edit the copy.
command-theme-edit-seeded = Seeded built-in theme '{ $name }' to { $path }
command-theme-edit-launching = Editing { $path } with { $editor }
command-theme-edit-no-editor = No editor found. Set $VISUAL or $EDITOR to your preferred editor.
command-theme-edit-launch-failed = Failed to launch editor '{ $editor }' for { $path }: { $message }
command-theme-edit-exit-nonzero = Editor '{ $editor }' exited with status { $code }; theme was not reloaded.
command-theme-edit-reload-failed = Theme file '{ $path }' could not be reloaded: { $message }
command-theme-edit-applied = Reloaded and applied theme '{ $name }' from { $path }
command-theme-opened = Opened { $path } in OS file browser.
command-theme-open-failed = Failed to open { $path } in OS file browser: { $message }

theme-file-error-parse = Failed to parse theme file '{ $source }': { $details }
theme-file-error-extends-unknown = Theme file '{ $source }' extends unknown theme '{ $name }'.
theme-file-error-extends-self = Theme file '{ $source }' extends itself ('{ $name }').
theme-file-error-extends-cycle = Theme '{ $name }' (from '{ $source }') is part of an extends cycle.
theme-file-error-extends-too-deep = Theme '{ $name }' (from '{ $source }') has an extends chain that is too deep.
theme-file-error-empty-bracket-cycle = Theme file '{ $source }' has an empty bracket_cycle. At least one color is required.
theme-file-error-invalid-color = Theme file '{ $source }' has invalid value for '{ $key }': '{ $value }'. Allowed colors: { $allowed }
theme-file-error-invalid-color-suggested = Theme file '{ $source }' has invalid value for '{ $key }': '{ $value }'. Allowed colors: { $allowed }. Did you mean '{ $suggestion }'?
theme-file-error-invalid-style = Theme file '{ $source }' has invalid style for '{ $key }': '{ $value }'. Styles may contain modifiers ({ $modifiers }) and at most one color ({ $colors }).
theme-file-error-invalid-style-suggested = Theme file '{ $source }' has invalid style for '{ $key }': '{ $value }'. Styles may contain modifiers ({ $modifiers }) and at most one color ({ $colors }). Did you mean '{ $suggestion }'?
theme-file-warning-bracket-cycle-not-array = Theme file '{ $source }' specifies bracket_cycle but it is not an array; ignoring.
theme-file-warning-bracket-cycle-single = Theme file '{ $source }' has only one bracket_cycle color; nested brackets will not vary by depth.
theme-file-warning-bracket-cycle-duplicates = Theme file '{ $source }' has duplicate bracket_cycle colors; consecutive depths will share a color.
theme-file-warning-unknown-key = Theme file '{ $source }' has unknown key in [{ $section }]: '{ $key }' (ignored).
theme-registry-warning-shadow-builtin = Theme '{ $name }' shadows the built-in profile.
theme-registry-warning-load-failed = Failed to load theme file '{ $path }': { $message }

json_error_property_not_found = Property '{ $property }' not found.
json_error_no_array = JSON data is not an array.
json_error_array_index_out_of_bounds = Array index {$index} is out of bounds. Array length is {$length}.
json_error_parsing_arg =
    Error parsing JSON: {$message}

    Argument must be a valid JSON.
json_error_empty_arraya_brackets = Empty array brackets [] not yet supported.
json_error_invalid_array_index = Invalid array index: [{$index}]
json_error_invalid_char_in_array = Invalid character '{$char}' in array index.
json_error_path_ends_with_escape = Path ends with escape character.
json_error_unclosed_array_bracket = Unclosed array bracket.
json_error_result_evaluation_null = Result evaluation returned null.

expression_error_no_more_tokens = No more tokens
expression_error_expected_open_paren = Expected '('
expression_error_expected_close_paren = Expected ')' after expression
expression_error_expected_close_bracket = Expected ']'
expression_error_expected_array_index = Expected array index
expression_error_invalid_number = Invalid number format: {$value}
expression_error_unexpected_end = Unexpected end of expression
expression_error_unexpected_token = Unexpected token: {$type} '{$value}'
expression_error_unmatched_braces = Unmatched braces in JSON object
expression_error_unmatched_brackets = Unmatched brackets in JSON array
expression_error_invalid_json = Invalid JSON: {$message}
expression_error_expected_comma_or_bracket = Expected ',' or ']' in JSON array (got '{$token}')
expression_error_expected_property_name = Expected property name in JSON object, but got '{ $token }'
expression_error_expected_comma_or_brace = Expected ',' or '{"}"}' in JSON object, but got '{ $token }'
expression_error_command_in_interpolation = Commands are not allowed inside interpolated string expressions.

statement_error_expected_after_pipe = Expected statement after pipe '|'
statement_error_expected_if = Expected 'if'
statement_error_expected_after_if = Expected statement after 'if' condition
statement_error_expected_while = Expected 'while'
statement_error_expected_after_while = Expected statement after 'while' condition
statement_error_expected_for = Expected 'for'
statement_error_expected_variable_after_for = Expected variable name after 'for'
statement_error_expected_in = Expected 'in'
statement_error_expected_after_for_collection = Expected statement after 'for' collection
statement_error_expected_do = Expected 'do'
statement_error_expected_after_do = Expected statement after 'do'
statement_error_expected_loop = Expected 'loop'
statement_error_expected_after_loop = Expected statement after 'loop'
statement_error_expected_def = Expected 'def'
statement_error_expected_function_name = Expected function name
statement_error_expected_parameter_name = Expected parameter name
statement_error_expected_close_parenthesis = Expected ')'
statement_error_expected_close_bracket = Expected ']'
statement_error_expected_after_function_def = Expected statement after function definition
statement_error_expected_return = Expected 'return'
statement_error_expected_break = Expected 'break'
statement_error_expected_continue = Expected 'continue'
statement_error_expected_open_brace = Expected '{ "{" }'
statement_error_expected_close_brace = Expected '{ "}" }'
statement_error_unexpected_close_brace = Unexpected '{ "}" }'
statement_error_unexpected_end = Unexpected end of input
statement_error_unexpected_end_parsing_command = Unexpected end of input when parsing command
lexer_error_unterminated_string = Unterminated string literal
statement_error_expected_command_name = Expected command name
statement_error_expected_option_name = Expected option name after '{$prefix}'
statement_error_invalid_option_value = Invalid value for option '{ $option }'
statement_error_expected_redirect_destination = Expected file name after '{$redirect}'
statement_error_invalid_redirect_destination = Invalid destination for '{$redirect}' redirection
statement_error_duplicate_out_redirect = Duplicate output redirection
statement_error_duplicate_err_redirect = Duplicate error redirection

parser-error-prefix = parse error
parser-warning-prefix = parse warning
query-error-prefix = query error
runtime-error-prefix = error
runtime-error-canceled = Canceled.
expression-error-empty-property-key = Property key cannot be null or empty
expression-error-convert-property-key = Failed to convert property key { $type } to string
expression-error-convert-json = Failed to convert { $type } to JsonElement
expression-error-convert-integer = Failed to convert { $type } to integer
expression-error-convert-decimal = Failed to convert { $type } to decimal
expression-error-convert-boolean = Failed to convert { $type } to boolean
expression-error-convert-string = Failed to convert { $type } to string
expression-error-convert-string-representation = Failed to convert { $type } to string representation
expression-error-expected-json = Expected JSON value but got { $type }
expression-error-unsupported-unary-operator = Unary operator { $operator } is not supported
conversion-error-text-boolean = Cannot convert text '{ $value }' to boolean
conversion-error-text-number = Cannot convert text '{ $value }' to number
conversion-error-text-double = Cannot convert text '{ $value }' to double
conversion-error-text-json = Cannot convert text '{ $value }' to JSON: { $error }
conversion-error-text-type = Cannot convert text to { $type }
conversion-error-identifier-boolean = Cannot convert identifier '{ $value }' to boolean
conversion-error-identifier-number = Cannot convert identifier '{ $value }' to number
conversion-error-identifier-double = Cannot convert identifier '{ $value }' to double
conversion-error-identifier-json = Cannot convert identifier '{ $value }' to JSON: { $error }
conversion-error-identifier-type = Cannot convert identifier to { $type }
conversion-error-json-boolean = Cannot convert JSON { $kind } to boolean
conversion-error-json-number = Cannot convert JSON { $kind } to number
conversion-error-json-decimal = Cannot convert JSON { $kind } to decimal
conversion-error-json-type = Cannot convert JSON to { $type }
conversion-error-boolean-type = Cannot convert boolean to { $type }
conversion-error-number-type = Cannot convert number to { $type }
conversion-error-decimal-type = Cannot convert decimal to { $type }
expression-error-json-path-type = Cannot apply JSON path to non-JSON value. Expected JSON but got: { $type }
expression-error-null-not = Operand evaluation returned null for NOT operation
expression-error-null-decimal-negation = Operand evaluation returned null for decimal negation
expression-error-null-numeric-negation = Operand evaluation returned null for numeric negation
expression-error-null-decimal-plus = Operand evaluation returned null for unary plus on decimal
expression-error-null-plus = Operand evaluation returned null for unary plus
expression-error-no-tokens = No tokens to parse
statement-error-null-do-while-condition = Condition evaluation returned null for do-while statement
statement-error-empty-exec = exec: command expression evaluated to empty or null. Expected a valid command or script path.
statement-error-for-collection = Collection must evaluate to a JSON array
statement-error-null-if-condition = Condition evaluation returned null for if statement
statement-error-empty-pipe = Pipe statement must contain at least one statement.
statement-error-null-while-condition = Condition evaluation returned null for while statement
connection-error-invalid-endpoint-url = Invalid endpoint URL format.
connection-error-undetermined-endpoint = Cannot determine endpoint from the provided connection string or URL.

json_error_empty_array_brackets = Empty array brackets are not allowed.

# Binary operator error messages
expression_error_null_boolean_left = Left operand evaluation returned null for boolean operation
expression_error_null_boolean_right = Right operand evaluation returned null for boolean operation
expression_error_null_json_concat = Operand evaluation returned null for JSON array concatenation
expression_error_null_decimal_add = Operand evaluation returned null for decimal addition
expression_error_null_numeric_add = Operand evaluation returned null for numeric addition
expression_error_null_decimal_subtract = Operand evaluation returned null for decimal subtraction
expression_error_null_numeric_subtract = Operand evaluation returned null for numeric subtraction
expression_error_null_decimal_multiply = Operand evaluation returned null for decimal multiplication
expression_error_null_numeric_multiply = Operand evaluation returned null for numeric multiplication
expression_error_null_decimal_divide = Operand evaluation returned null for decimal division
expression_error_null_numeric_divide = Operand evaluation returned null for numeric division
expression_error_divide_by_zero = Division by zero
expression_error_null_decimal_modulo = Operand evaluation returned null for decimal modulo operation
expression_error_null_numeric_modulo = Operand evaluation returned null for modulo operation
expression_error_modulo_by_zero = Modulo by zero
expression_error_null_decimal_power = Operand evaluation returned null for decimal power operation
expression_error_null_numeric_power = Operand evaluation returned null for power operation
expression_error_negative_exponent_integer = Negative exponents are not supported for integer power operation.
expression_error_null_numeric_equal = Operand evaluation returned null for numeric equality comparison
expression_error_null_decimal_equal = Operand evaluation returned null for decimal equality comparison
expression_error_null_boolean_equal = Operand evaluation returned null for boolean equality comparison
expression_error_null_not_equal = Equality evaluation returned null for not-equal comparison
expression_error_null_decimal_less_than = Operand evaluation returned null for decimal less-than comparison
expression_error_null_numeric_less_than = Operand evaluation returned null for less-than comparison
expression_error_null_decimal_greater_than = Operand evaluation returned null for decimal greater-than comparison
expression_error_null_numeric_greater_than = Operand evaluation returned null for greater-than comparison
expression_error_null_decimal_less_equal = Operand evaluation returned null for decimal less-than-or-equal comparison
expression_error_null_numeric_less_equal = Operand evaluation returned null for less-than-or-equal comparison
expression_error_null_decimal_greater_equal = Operand evaluation returned null for decimal greater-than-or-equal comparison
expression_error_null_numeric_greater_equal = Operand evaluation returned null for greater-than-or-equal comparison
expression_error_null_xor = Operand evaluation returned null for XOR operation
expression_error_unsupported_operator = Binary operator { $operator } is not supported

# MCP Server messages
mcp-error-creating-server = Error creating MCP server: { $message }
mcp-error-server-failed-start = MCP server failed to start: { $message }


# Statements
help-statements = Statements
help-example = Example
help-syntax = Syntax
help-available-commands = Available Commands
help-control-flow-statements = Control Flow Statements
help-list-of-available-commands = List of available commands
help-category-connection = Connection
help-category-connection-styled = Connection
help-category-data-operations = Data Operations
help-category-data-operations-styled = Data Operations
help-category-management = Management
help-category-management-styled = Management
help-category-utilities = Utilities
help-category-utilities-styled = Utilities
help-error-FormatMutuallyExclusiveSetErrors = Conflicting options: { $option }. These cannot be used with { $incompat }.

statement-if-description = Performs conditional processing in shell scripts.
statement-if-syntax = if <expression> <statement> [[[ else <statement> ]]]
statement-if-example =
 if ($age > 18) {"{"}
 {"    "}echo "Adult"
 {"}"} else {"{"}
 {"    "}echo "Minor"
 {"}"}

statement-while-description = Repeats a statement while the given expression evaluates to true.
statement-while-syntax = while <expression> <statement>
statement-while-example =
 while ($count < 10) {"{"}
 {"    "}echo $count
 {"    "}$count = $count + 1
 {"}"}

statement-loop-description = Repeats a statement indefinitely until a break statement is encountered.
statement-loop-syntax = loop <statement>
statement-loop-example =
 loop {"{"}
 {"    "}echo $count
 {"    "}if ($count >= 10) {"{"}
 {"        "}echo "Done"
 {"        "}break
 {"    "}{"}"}
 {"    "}$count = $count + 1
 {"}"}

statement-do-description = Executes a statement once, then repeats it while the expression remains true.
statement-do-syntax = do <statement> while <expression>
statement-do-example =
 do {"{"}
 {"    "}echo $count
 {"    "}$count = $count + 1
 {"}"} while ($count < 10)

statement-for-description = Iterates over each element of a collection, assigning it to a loop variable and executing a statement.
statement-for-syntax = for $<variable> in <expression> <statement>
statement-for-example =
 for $item in [["apple","banana","cherry"]] {"{"}
 {"    "}echo $item
 {"}"}

statement-def-description = Defines a named function with optional parameters that can be invoked later.
statement-def-syntax = def <name> [[[[parameter1 parameter2 ...]]]] <statement>
statement-def-example =
 def greet [[name]] {"{"}
 {"    "}echo "Hello, " $name
 {"}"}

statement-return-description = Exits the current function (or script) optionally returning a value.
statement-return-syntax = return [[[ <expression> ]]]
statement-return-example =
 def add [[a b]] {"{"}
 {"    "}$sum = $a + $b
 {"    "}return $sum
 {"}"}

statement-break-description = Exits the nearest enclosing loop immediately.
statement-break-syntax = break
statement-break-example =
 while ($count < 10) {"{"}
 {"    "}if ($count == 5) {"{"}
 {"        "}echo "Stopping at 5"
 {"        "}break
 {"    "}{"}"}
 {"    "}echo $count
 {"    "}$count = $count + 1
 {"}"}

statement-continue-description = Skips the remainder of the current loop iteration and continues with the next iteration.
statement-continue-syntax = continue
statement-continue-example =
 for $item in [["apple","skip","cherry"]] {"{"}
 {"    "}if ($item == "skip") {"{"}
 {"        "}continue
 {"    "}{"}"}
 {"    "}echo $item
 {"}"}

statement-exec-description = Dynamically evaluates an expression to get a command or script path and executes it with optional arguments.
statement-exec-syntax = exec <expression> [[[ <argument> ... ]]]
statement-exec-example =
 $script = {"{"}path: "myscript.csh", name: "My Script"{"}"}
 exec $script.path arg1 arg2

 for $file in (dir "*.csh") {"{"}
 {"    "}exec $file.path
 {"}"}


hover-statement-title = `{ $keyword }` statement
hover-variable-title = Variable `$`{ $name }
hover-variable-defined = Defined at line { $line }, column { $column }.
hover-variable-references = References: { $count }
hover-command-unknown = Unknown command '{ $name }'.
hover-function-title = Function '{ $name }'
hover-command-restricted-warning = This command is restricted in MCP contexts.
hover-command-usage = **Usage:**
hover-command-arguments = **Arguments:**
hover-command-options = **Options:**
hover-command-examples = **Examples:**
hover-optional = (optional)
hover-aliases = aliases
hover-no-description = (no description)
hover-syntax = **Syntax:**
hover-example = **Example:**

command-batch-example-1 = Atomically apply multiple operations in a single transaction
command-batch-example-2 = Start a stateful batch for partition key 'a'
command-batch-example-3 = Queue an operation onto the active batch
command-batch-example-4 = Queue a patch operation onto the active batch
command-batch-example-5 = Execute the queued operations atomically
command-batch-example-6 = Show the active batch and its queued operations
command-batch-example-7 = Print the queued operations as a JSON array
command-batch-example-8 = Discard the active batch
command-bulk-example-1 = Run independent operations across partition keys with up to 32 concurrent writes
command-bulk-example-2 = Run operations from a JSON Lines file with a resumable journal
command-bulk-example-3 = Preview a patch of every matching item and save the generated operations
command-bulk-example-4 = Delete every matching item; items changed since selection fail instead
command-bulk-example-5 = Start a stateful bulk job with a default partition key
command-bulk-example-6 = Queue an operation onto the active bulk job
command-bulk-example-7 = Execute the queued operations
command-bucket-example-1 = Display the current client-side throughput bucket selection
command-bucket-example-2 = Tag this client's requests with throughput bucket 3
command-bucket-example-3 = Clear the client-side throughput bucket selection
command-bucket-example-4 = Show the current container's throughput bucket limits
command-bucket-example-5 = Limit bucket 3 to 50% of the container's throughput
command-bucket-example-6 = Remove the limit configured for bucket 3
command-can-i-example-1 = Probe whether the current identity can read items in the current container
command-can-i-example-2 = Probe query access against a specific container
command-can-i-example-3 = Probe write access using a safe, non-mutating operation
command-can-i-example-4 = Emit the access check as a JSON object
command-cat-example-1 = Display contents of a JSON configuration file
command-cat-example-2 = Display contents of a text file
command-cd-example-1 = Navigate into a database
command-cd-example-2 = Navigate into a container within current database
command-cd-example-3 = Go back to parent level
command-cd-example-4 = Navigate to container using full path
command-cd-example-5 = Navigate to container using absolute path
command-cd-example-6 = Navigate using options
command-cls-example-1 = Clear the console screen
command-cls-example-2 = Clear the console screen
command-conflict-example-1 = Display the current container's conflict resolution policy
command-conflict-example-2 = Use last-writer-wins resolution based on the /_ts path
command-conflict-example-3 = Use a stored procedure to resolve conflicts
command-connect-example-1 = Show current connection information and mode
command-connect-example-2 = Connect using connection string with account key
command-connect-example-3 = Connect to the local Cosmos DB Emulator (uses well-known key and gateway mode)
command-connect-example-4 = Connect using Entra ID authentication with login hint
command-connect-example-5 = Connect using Entra ID with gateway connection mode
command-connect-example-6 = Connect using a user-assigned managed identity
command-connect-example-7 = Connect using the signed-in Azure CLI (az login) identity, bypassing managed identity
command-connect-example-8 = Connect using Entra ID with an explicit Azure Resource Manager subscription and resource group (skips ARM auto-discovery)
command-connect-example-9 = Connect using Entra ID authentication with DefaultAzureCredential
command-create-example-1 = Create a new container with partition key
command-create-example-2 = Create database with autoscale throughput
command-delete-example-1 = Delete items matching the pattern
command-delete-example-2 = Delete a container
command-delete-example-3 = Delete a database
command-delete-example-4 = Preview a deletion without applying it
command-dir-example-1 = List files in the current directory
command-dir-example-2 = List files in a specific directory
command-dir-example-3 = List files using the directory option
command-dir-example-4 = List only JSON files in current directory
command-dir-example-5 = List C# files in the src directory
command-dir-example-6 = List files recursively
command-dir-example-7 = List file names only
command-disconnect-example-1 = Disconnect from the current Cosmos DB account
command-doctor-example-1 = Check the local environment and current connection
command-doctor-example-2 = Include the known identity and access context without acquiring a token
command-doctor-example-3 = Check a container and run a bounded query probe
command-echo-example-1 = Print a simple text message
command-echo-example-2 = Print multiple arguments concatenated with spaces
command-echo-example-3 = Output JSON data
command-echo-example-4 = Pipe text output to jq for processing
command-edit-example-1 = Open deploy.csh in $EDITOR, creating it if needed
command-exit-example-1 = Exit the Cosmos DB Shell
command-export-example-1 = Export every item in the current container as a JSON array
command-export-example-2 = Export the results of a query
command-export-example-3 = Export, overwriting an existing file
command-export-example-4 = Export items as CSV (one column per top-level property)
command-export-example-5 = Export up to 1000 items from a specific database and container
command-filter-example-1 = Extract the first query result
command-filter-example-2 = Project selected fields from query results
command-filter-example-3 = Count listed items
command-filter-example-4 = Extract ids from each item
command-ftab-example-1 = Display query results in tabular format
command-ftab-example-2 = Select columns and limit rendered rows
command-ftab-example-3 = Sort rows by a field before rendering
command-ftab-example-4 = Colorize matching cells in terminal output
command-ftab-example-5 = Render table output as markdown
command-ftab-example-6 = Render table output as HTML
command-ftab-example-7 = Display list results as a table
command-help-example-1 = Display list of all available commands
command-help-example-2 = Show detailed help for the query command
command-help-example-3 = Show detailed help for all commands
command-help-example-4 = Show keyboard shortcuts for the interactive prompt
command-import-example-1 = Import items from a JSON file containing an array of items or a single item
command-import-example-2 = Import items from a JSON Lines file (one JSON object per line)
command-import-example-3 = Import items from a CSV file (the header row defines property names)
command-import-example-4 = Import CSV and nest the matching column under a nested partition key path
command-import-example-5 = Insert new items and replace any existing items with the same id
command-import-example-6 = Keep importing after individual item write failures
command-import-example-7 = Validate the file without writing any items
command-import-example-8 = Import with up to 32 concurrent writes
command-index-example-1 = Display the current container's indexing policy
command-index-example-2 = Add a path to the included paths of the indexing policy
command-index-example-3 = Remove a path from the indexing policy
command-index-example-4 = Update the indexing mode and automatic flag
command-info-example-1 = Display configuration and usage statistics for the current container, database, or account
command-info-example-2 = Display info for a specific database and container
command-info-example-3 = Add the per-physical-partition document distribution for a container
command-info-example-4 = Add a storage breakdown and top partition keys (performs a full scan)
command-jq-example-1 = Process JSON with jq
command-jq-example-2 = Extract first item from query results
command-jq-example-3 = Count number of items in list
command-ls-example-1 = List all databases, containers, or items depending on current context
command-ls-example-2 = Filter results using wildcard pattern
command-ls-example-3 = Limit results to maximum of 10 items
command-ls-example-4 = List all matching items without a limit
command-ls-example-5 = List items from specific database and container
command-ls-example-6 = Filter and display results in table format
command-ls-example-7 = Filter items where 'status' field equals 'active'
command-mkcon-example-1 = Create container with single partition key
command-mkcon-example-2 = Create container with hierarchical partition keys
command-mkcon-example-3 = Create container with unique key constraint and autoscale throughput
command-mkcon-example-4 = Create container in specific database
command-mkcon-example-5 = Create container with custom indexing policy
command-mkdb-example-1 = Create a database without shared throughput; provision throughput on its containers
command-mkdb-example-2 = Create database with autoscale and 4000 RU/s maximum throughput
command-mkdb-example-3 = Create database with manual throughput of 1000 RU/s
command-mkitem-example-1 = Create a single item from JSON string
command-mkitem-example-2 = Create or replace a single item
command-mkitem-example-3 = Create item from piped input
command-mkitem-example-4 = Create item in specific database and container
command-patch-example-1 = Set a field to a string value
command-patch-example-2 = Set a field to a number
command-patch-example-3 = Increment a numeric field
command-patch-example-4 = Remove a field
command-patch-example-5 = Insert at the start of an array
command-patch-example-6 = Patch with optimistic concurrency
command-print-example-1 = Retrieve and display a specific item by ID and partition key
command-print-example-2 = Retrieve item from specific database and container
command-print-example-3 = Read an item with a numeric partition key
command-print-example-4 = Read an item with a numeric-looking string partition key
command-print-example-5 = Read an item with a complete mixed-type hierarchical partition key
command-pwd-example-1 = Show the current Cosmos DB location and local working directory
command-query-example-1 = Query all documents from container
command-query-example-2 = Query with filter condition
command-query-example-3 = Query specific fields with result limit
command-query-example-4 = Query all matching documents without a limit
command-query-example-5 = Query with performance metrics displayed
command-query-example-6 = Show the query execution plan and index usage without returning documents
command-query-example-7 = Query specific database and container
command-replace-example-1 = Replace one existing item
command-replace-example-2 = Replace item from piped input
command-replace-example-3 = Replace item in specific database and container
command-rm-example-1 = Delete all items where partition key matches pattern starting with 'test-'
command-rm-example-2 = Delete all items where partition key matches pattern ending with '-temp'
command-rm-example-3 = Delete items where 'id' field matches pattern
command-rm-example-4 = Delete items from specific database and container
command-rm-example-5 = Preview how many items would be deleted without deleting them
command-rm-example-6 = Preview deleting one item by id within a single logical partition, including its current ETag
command-rm-example-7 = Delete one item only if it has not changed since the dry run
command-rmcon-example-1 = Delete container with confirmation prompt
command-rmcon-example-2 = Delete container skipping the interactive confirmation prompt (over MCP, confirmation is still required)
command-rmcon-example-3 = Delete container from specific database
command-rmcon-example-4 = Preview the deletion without deleting the container
command-rmdb-example-1 = Delete database with confirmation prompt
command-rmdb-example-2 = Delete database skipping the interactive confirmation prompt (over MCP, confirmation is still required)
command-rmdb-example-3 = Preview the deletion without deleting the database
command-schema-example-1 = Infer the schema of the current container from a small sample
command-schema-example-2 = Sample up to 50 documents when inferring the schema
command-schema-example-3 = Return only the inferred fields and sampled document count
command-schema-example-4 = Infer the schema for a specific database and container
command-sproc-example-1 = List the stored procedures in the current container
command-sproc-example-2 = Display the body of a stored procedure
command-sproc-example-3 = Check whether a stored procedure exists (usable in if conditions)
command-sproc-example-4 = Create a stored procedure from a JavaScript file
command-sproc-example-5 = Create or replace a stored procedure
command-sproc-example-6 = Edit a stored procedure body in an external editor
command-sproc-example-7 = Execute a stored procedure with parameters
command-sproc-example-8 = Delete a stored procedure
command-theme-example-1 = Show the active theme name
command-theme-example-10 = Open the user themes folder in your OS file browser
command-theme-example-11 = Re-scan the user themes directory
command-theme-example-2 = List all available themes (built-in plus user files)
command-theme-example-3 = Print a sample of every role using the active theme
command-theme-example-4 = Print a sample using the light theme without switching to it
command-theme-example-5 = Switch the active theme for the rest of the session
command-theme-example-6 = Load a theme from a TOML file and switch to it
command-theme-example-7 = Validate a theme TOML file without loading it
command-theme-example-8 = Save the active theme as ~/.cosmosdbshell/themes/my-theme.toml
command-theme-example-9 = Open my-theme.toml in $EDITOR and reload it on exit
command-throughput-example-1 = Display the current provisioned throughput (RU/s)
command-throughput-example-2 = Set manual throughput to 4000 RU/s
command-throughput-example-3 = Switch to manual provisioning at 4000 RU/s
command-throughput-example-4 = Switch to autoscale with a maximum of 10000 RU/s
command-throughput-example-5 = Set throughput without the confirmation prompt
command-throughput-example-6 = Preview the change without applying it
command-trigger-example-1 = List the triggers in the current container
command-trigger-example-2 = Display the body of a trigger
command-trigger-example-3 = Check whether a trigger exists (usable in if conditions)
command-trigger-example-4 = Create a pre-trigger for create operations
command-trigger-example-5 = Create or replace a post-trigger for all operations
command-trigger-example-6 = Edit a trigger body in an external editor
command-trigger-example-7 = Delete a trigger
command-ttl-example-1 = Display the current container's default time-to-live configuration
command-ttl-example-2 = Expire items 86400 seconds (1 day) after they were last modified
command-ttl-example-3 = Enable TTL with no container default, so only items with their own 'ttl' expire
command-ttl-example-4 = Disable TTL so items never expire
command-ttl-example-5 = Display the current container's analytical store time-to-live configuration
command-ttl-example-6 = Retain analytical store data for 2592000 seconds (30 days)
command-ttl-example-7 = Enable the analytical store with indefinite retention
command-ttl-example-8 = Disable the analytical store
command-udf-example-1 = List the user-defined functions in the current container
command-udf-example-2 = Display the body of a user-defined function
command-udf-example-3 = Check whether a user-defined function exists (usable in if conditions)
command-udf-example-4 = Create a user-defined function from a JavaScript file
command-udf-example-5 = Create or replace a user-defined function
command-udf-example-6 = Edit a user-defined function body in an external editor
command-udf-example-7 = Delete a user-defined function
command-version-example-1 = Display the current Cosmos Shell version
command-watch-example-1 = Tail new changes in the current container as they arrive
command-watch-example-2 = Replay the change feed from the beginning of the container
command-watch-example-3 = Watch a single partition key and stop after 100 changes
command-watch-example-4 = Poll the change feed every 5 seconds instead of the 1 second default
command-watch-example-5 = Watch a specific database and container
command-welcome-example-1 = Display the welcome screen
command-whoami-example-1 = Show the authenticated identity and credential type
command-whoami-example-2 = Emit the identity as a JSON object
command-whoami-example-3 = Emit the identity as a single CSV row
