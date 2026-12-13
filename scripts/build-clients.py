import json
import pathlib
import re
import shutil
import sys

root = pathlib.Path(__file__).resolve().parent.parent
document = json.loads((root / "docs/api/openapi.json").read_text())
schemas = document["components"]["schemas"]
shared = document["components"]["parameters"]
net = root / "clients/dotnet/Visibeam.Client/Generated"
web = root / "clients/typescript/src/generated"
reference = root / "docs/api/reference.md"
friendly = {"f": "Filters", "p": "PropertyFilters", "q": "Search", "is": "GoalValue"}
common = ["range", "compare", "zone", "f", "p", "match", "bounces", "segment", "cohort"]
methods = ["get", "post", "put", "delete"]
longest = 400


def title(name):
    return name[0].upper() + name[1:]


def ref(schema):
    return schema["$ref"].split("/")[-1] if "$ref" in schema else None


def unwrap(schema):
    if "oneOf" in schema:
        inner = [part for part in schema["oneOf"] if part.get("type") != "null"]
        return inner[0], True
    kind = schema.get("type")
    if isinstance(kind, list):
        rest = [part for part in kind if part != "null"]
        return {**schema, "type": rest[0]}, "null" in kind
    return schema, False


def net_type(schema):
    schema, _ = unwrap(schema)
    name = ref(schema)
    if name:
        return "string" if "enum" in schemas[name] else name
    kind, form = schema.get("type"), schema.get("format")
    if kind == "array":
        return f"IReadOnlyList<{net_type(schema['items'])}>"
    if kind == "string":
        return {"uuid": "Guid", "date-time": "DateTimeOffset", "date": "DateOnly", "time": "TimeOnly", "decimal": "decimal"}.get(form, "string")
    return {"integer": "long" if form == "int64" else "int", "number": "double", "boolean": "bool"}[kind]


def web_type(schema):
    schema, nullable = unwrap(schema)
    name = ref(schema)
    if name:
        text = name
    elif "enum" in schema:
        text = " | ".join(f"'{value}'" for value in schema["enum"])
    elif schema.get("type") == "array":
        inner = web_type(schema["items"])
        text = f"({inner})[]" if "|" in inner else f"{inner}[]"
    else:
        text = {"string": "string", "integer": "number", "number": "number", "boolean": "boolean"}[schema["type"]]
    return f"{text} | null" if nullable else text


def operations():
    for path, item in document["paths"].items():
        for method in methods:
            if method in item:
                yield path.removeprefix("/api/v1/"), method, item[method]


def resolved(operation):
    return [shared[part["$ref"].split("/")[-1]] if "$ref" in part else part for part in operation.get("parameters", [])]


def in_query(operation):
    return [part for part in resolved(operation) if part["in"] == "query"]


def in_path(operation, path):
    known = {part["name"]: part for part in resolved(operation) if part["in"] == "path"}
    return [known[name] for name in re.findall(r"{(\w+)}", path)]


def answer(operation):
    for status in ("200", "201"):
        if status in operation["responses"]:
            return ref(operation["responses"][status]["content"]["application/json"]["schema"])
    return None


def body(operation):
    return ref(operation["requestBody"]["content"]["application/json"]["schema"]) if "requestBody" in operation else None


def query_name(operation):
    names = [part["name"] for part in in_query(operation)]
    if not names:
        return None
    if names == common:
        return "ReportQuery"
    return title(re.sub(r"^(get|list|find|try)", "", operation["operationId"])) + "Query"


def groups():
    found = {}
    for path, method, operation in operations():
        found.setdefault(operation["tags"][0], []).append((path, method, operation))
    return dict(sorted(found.items()))


def group_name(tag):
    return "".join(title(word) for word in tag.split(" ") if word != "and")


def write(path, lines):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text("\n".join(lines) + "\n")


def net_models():
    for name, schema in schemas.items():
        if "enum" in schema:
            lines = ["namespace Visibeam.Client;", "", f"public static class {name}", "{"]
            for position, value in enumerate(schema["enum"]):
                lines += ([""] if position else []) + [f'    public const string {title(value)} = "{value}";']
            write(net / f"Models/{name}.cs", lines + ["}"])
            continue
        properties = schema.get("properties", {})
        page = name.endswith("Page") and "items" in properties
        base = f" : IPage<{net_type(properties['items']['items'])}>" if page else ""
        lines = ["namespace Visibeam.Client;", "", f"public sealed record {name}{base}", "{"]
        for position, (key, value) in enumerate(properties.items()):
            _, nullable = unwrap(value)
            required = key in schema.get("required", [])
            kind = net_type(value) + ("?" if nullable or not required else "")
            lines += ([""] if position else []) + [f"    public {'required ' if required else ''}{kind} {title(key)} {{ get; init; }}"]
        write(net / f"Models/{name}.cs", lines + ["}"])


def net_queries():
    done = set()
    for _, _, operation in operations():
        name = query_name(operation)
        if name is None or name in done:
            continue
        done.add(name)
        fields = [(part["name"], friendly.get(part["name"], title(part["name"])), part) for part in in_query(operation)]
        lines = ["namespace Visibeam.Client;", "", f"public sealed record {name} : IQuery", "{"]
        for key, property_name, part in fields:
            kind = net_type(part["schema"])
            lines += [f"    public {'required ' if part.get('required') else ''}{kind}{'' if part.get('required') else '?'} {property_name} {{ get; init; }}", ""]
        lines += ["    void IQuery.Write(QueryText query)", "    {"]
        lines += [f'        query.Add("{key}", {property_name});' for key, property_name, _ in fields]
        write(net / f"Queries/{name}.cs", lines + ["    }", "}"])


def net_path(path, parameters):
    for part in parameters:
        if net_type(part["schema"]) == "string":
            path = path.replace(f"{{{part['name']}}}", f"{{Uri.EscapeDataString({part['name']})}}")
    return path


def net_groups():
    types = set()
    for tag, items in groups().items():
        name = group_name(tag)
        lines = ["namespace Visibeam.Client;", "", f"public sealed class {name}Api", "{", "    private readonly ApiConnection _connection;", "",
                 f"    internal {name}Api(ApiConnection connection) => _connection = connection;"]
        for path, method, operation in items:
            parameters = in_path(operation, path)
            query, draft, result = query_name(operation), body(operation), answer(operation)
            arguments = [f"{net_type(part['schema'])} {part['name']}" for part in parameters]
            arguments += [f"{draft} draft"] if draft else []
            needed = any(part.get("required") for part in in_query(operation))
            arguments += [f"{query} query" if needed else f"{query}? query = null"] if query else []
            arguments += ["CancellationToken cancellationToken = default"]
            address = net_path(path, parameters)
            dollar = "$" if "{" in address else ""
            call = [f"HttpMethod.{title(method)}", f'{dollar}"{address}"', "query" if query else "null"]
            call += [f"ApiJsonContext.Default.{result}"] if result else []
            call += ["cancellationToken"]
            if draft:
                call.insert(2, f"JsonContent.Create(draft, ApiJsonContext.Default.{draft})")
            else:
                call.insert(2, "null")
            types.update(filter(None, (draft, result)))
            lines += ["", f"    public Task{f'<{result}>' if result else ''} {title(operation['operationId'])}Async(",
                      f"        {', '.join(arguments)}) =>", f"        _connection.SendAsync({', '.join(call)});"]
        write(net / f"Groups/{name}Api.cs", (["using System.Net.Http.Json;", ""] if any(body(item[2]) for item in items) else []) + lines + ["}"])
    lines = ["using System.Text.Json.Serialization;", "", "namespace Visibeam.Client;", "",
             "[JsonSourceGenerationOptions(",
             "    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,",
             "    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,",
             "    NumberHandling = JsonNumberHandling.AllowReadingFromString)]"]
    lines += [f"[JsonSerializable(typeof({name}))]" for name in sorted(types | {"Problem"})]
    write(net / "ApiJsonContext.cs", lines + ["internal sealed partial class ApiJsonContext : JsonSerializerContext;"])
    lines = ["namespace Visibeam.Client;", "", "public sealed class VisibeamClient", "{",
             "    public VisibeamClient(HttpClient http, VisibeamClientOptions options)", "    {", "        var connection = new ApiConnection(http, options);"]
    names = [group_name(tag) for tag in groups()]
    lines += [f"        {name} = new(connection);" for name in names] + ["    }"]
    for name in names:
        lines += ["", f"    public {name}Api {name} {{ get; }}"]
    write(net / "VisibeamClient.cs", lines + ["}"])


def web_models():
    lines = []
    for name, schema in schemas.items():
        if "enum" in schema:
            lines += ["", f"export type {name} = {' | '.join(repr(value) for value in schema['enum'])};"]
            continue
        lines += ["", f"export type {name} = {{"]
        for key, value in schema.get("properties", {}).items():
            lines += [f"  {key}{'' if key in schema.get('required', []) else '?'}: {web_type(value)};"]
        lines += ["};"]
    blocks = "\n".join(lines).strip("\n").split("\n\n")
    parts = [[]]
    for block in blocks:
        if sum(part.count("\n") + 2 for part in parts[-1]) + block.count("\n") > longest:
            parts.append([])
        parts[-1].append(block)
    home = {re.match(r"export type (\w+)", block).group(1): number for number, part in enumerate(parts) for block in part}
    for number, part in enumerate(parts):
        used = {}
        for name in sorted(set(re.findall(r"\b[A-Z]\w+\b", re.sub(r"'[^']*'", "", "\n".join(part))))):
            if home.get(name, number) != number:
                used.setdefault(home[name], []).append(name)
        head = [f"import type {{ {', '.join(names)} }} from './models-{other + 1}.ts';" for other, names in sorted(used.items())]
        write(web / f"models-{number + 1}.ts", head + ([""] if head else []) + "\n\n".join(part).split("\n"))
    write(web / "models.ts", [f"export type * from './models-{number + 1}.ts';" for number in range(len(parts))])


def web_groups():
    names = set()
    lines = []
    for _, _, operation in operations():
        name = query_name(operation)
        if name is None or name in names:
            continue
        names.add(name)
        own = [part for part in in_query(operation) if name == "ReportQuery" or part["name"] not in common]
        extends = name != "ReportQuery" and [part["name"] for part in in_query(operation)][:len(common)] == common
        own = own if extends or name == "ReportQuery" else in_query(operation)
        fields = " ".join(f"{part['name']}{'' if part.get('required') else '?'}: {web_type(part['schema'])};" for part in own)
        lines += [f"export type {name} = {'ReportQuery & ' if extends else ''}{{ {fields} }};"]
    write(web / "queries.ts", lines)
    for tag, items in groups().items():
        name, used, queries, content = group_name(tag), set(), set(), []
        for path, method, operation in items:
            query, draft, result = query_name(operation), body(operation), answer(operation)
            used.update(filter(None, (draft, result)))
            queries.update(filter(None, (query,)))
            parameters = in_path(operation, path)
            arguments = [f"{part['name']}: {web_type(part['schema'])}" for part in parameters] + ([f"draft: {draft}"] if draft else [])
            needed = any(part.get("required") for part in in_query(operation))
            arguments += [f"query: {query}" if needed else f"query: {query} = {{}}"] if query else []
            address = re.sub(r"{(\w+)}", r"${encodeURIComponent(\1)}", path)
            options = [f"body: draft"] if draft else []
            options += ["query"] if query else []
            extra = f", {{ {', '.join(options)} }}" if options else ""
            content += [f"  {operation['operationId']}: ({', '.join(arguments)}): Promise<{result or 'void'}> =>",
                        f"    send('{method.upper()}', `{address}`{extra}),"]
        head = ["import type { Send } from '../connection.ts';", f"import type {{ {', '.join(sorted(used))} }} from './models.ts';"]
        head += [f"import type {{ {', '.join(sorted(queries))} }} from './queries.ts';"] if queries else []
        write(web / f"{name[0].lower() + name[1:]}.ts", head + ["", f"export const {name[0].lower() + name[1:]} = (send: Send) => ({{"] + content + ["});"])
    names = [group_name(tag)[0].lower() + group_name(tag)[1:] for tag in groups()]
    lines = ["import type { Send } from '../connection.ts';"] + [f"import {{ {name} }} from './{name}.ts';" for name in names]
    write(web / "groups.ts", lines + ["", "export const groups = (send: Send) => ({"] + [f"  {name}: {name}(send)," for name in names] + ["});"])


def pages():
    lines = ["# Endpoints", "", "Made from [openapi.json](openapi.json) by `scripts/build-api.sh`. Every address starts with `/api/v1/`. The [guide](README.md) explains periods,",
             "filters, paging and errors.", ""]
    for tag, items in groups().items():
        about = next(item["description"] for item in document["tags"] if item["name"] == tag)
        lines += [f"## {tag}", "", about, "", "| Address | What it does | Own parameters |", "|---|---|---|"]
        for path, method, operation in items:
            own = [f"`{part['name']}`" for part in in_query(operation) if part["name"] not in common]
            marker = "the usual ones" if any(part["name"] == "f" for part in in_query(operation)) else ""
            lines += [f"| `{method.upper()} {path}` | {operation['summary']} | {', '.join(filter(None, [marker, *own]))} |"]
        lines += [""]
    write(reference, lines[:-1])


def snapshot():
    files = [*net.rglob("*.cs"), *web.rglob("*.ts"), reference]
    return {str(path): path.read_text() for path in files if path.exists()}


before = snapshot()
for folder in (net, web):
    shutil.rmtree(folder, ignore_errors=True)
net_models()
net_queries()
net_groups()
web_models()
web_groups()
pages()
if "--check" in sys.argv and before != snapshot():
    sys.exit("The clients and docs/api/openapi.json differ. Run scripts/build-api.sh.")
print("Clients and reference match the document." if "--check" in sys.argv else f"Wrote {len(snapshot())} files.")
