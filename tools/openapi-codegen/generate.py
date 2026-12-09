#!/usr/bin/env python3
"""
Reproducible OpenAPI 3.1.0 splitter and C# (.NET 9.0) companion package code generator
for ElevenLabs-DotNet.

Features:
- Pure Python 3 standard library (zero external dependencies).
- Splits the ElevenLabs OpenAPI 3.1.0 specification by route prefix into isolated domain specs:
  * ElevenLabs-DotNet.Agents    (/v1/convai)
  * ElevenLabs-DotNet.Studio    (/v1/studio)
  * ElevenLabs-DotNet.Music     (/v1/music)
  * ElevenLabs-DotNet.Workspace (/v1/workspace, /v1/workspaces)
- Excludes deprecated operations by default.
- Generates #nullable enable, zero-warning C# models and ElevenLabsBaseEndPoint subclasses.
- Supports --check (CI regeneration verification) and --drift-check (live/spec drift detection).
"""

from __future__ import annotations

import argparse
import hashlib
import json
import os
import re
import sys
import tempfile
import urllib.request
from dataclasses import dataclass
from pathlib import Path
from typing import Any

HTTP_METHODS = ("get", "post", "put", "patch", "delete")

CSHARP_KEYWORDS = {
    "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char",
    "checked", "class", "const", "continue", "decimal", "default", "delegate",
    "do", "double", "else", "enum", "event", "explicit", "extern", "false",
    "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit",
    "in", "int", "interface", "internal", "is", "lock", "long", "namespace",
    "new", "null", "object", "operator", "out", "override", "params", "private",
    "protected", "public", "readonly", "ref", "return", "sbyte", "sealed",
    "short", "sizeof", "stackalloc", "static", "string", "struct", "switch",
    "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked",
    "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
}

DEFAULT_SPEC_URL = "https://api.elevenlabs.io/openapi.json"


@dataclass(frozen=True)
class DomainConfig:
    name: str
    slug: str
    project_dir: str
    namespace: str
    endpoint_class: str
    root: str
    prefixes: tuple[str, ...]


DOMAINS: tuple[DomainConfig, ...] = (
    DomainConfig(
        name="Agents",
        slug="agents",
        project_dir="ElevenLabs-DotNet.Agents",
        namespace="ElevenLabs.Agents",
        endpoint_class="AgentsEndpoint",
        root="convai",
        prefixes=("/v1/convai",),
    ),
    DomainConfig(
        name="Studio",
        slug="studio",
        project_dir="ElevenLabs-DotNet.Studio",
        namespace="ElevenLabs.Studio",
        endpoint_class="StudioEndpoint",
        root="studio",
        prefixes=("/v1/studio",),
    ),
    DomainConfig(
        name="Music",
        slug="music",
        project_dir="ElevenLabs-DotNet.Music",
        namespace="ElevenLabs.Music",
        endpoint_class="MusicEndpoint",
        root="music",
        prefixes=("/v1/music",),
    ),
    DomainConfig(
        name="Workspace",
        slug="workspace",
        project_dir="ElevenLabs-DotNet.Workspace",
        namespace="ElevenLabs.Workspace",
        endpoint_class="WorkspaceEndpoint",
        root="",
        prefixes=("/v1/workspace", "/v1/workspaces"),
    ),
)

CORE_MEDIA_DOMAINS: dict[str, tuple[str, ...]] = {
    "AudioNative": ("/v1/audio-native",),
    "ForcedAlignment": ("/v1/forced-alignment",),
}


def matches_prefix(path: str, prefixes: tuple[str, ...]) -> bool:
    return any(path == p or path.startswith(p + "/") for p in prefixes)


def to_pascal_case(name: str) -> str:
    parts = re.split(r"[^a-zA-Z0-9]+", name)
    result = "".join(p[:1].upper() + p[1:] for p in parts if p)
    if not result:
        return "Value"
    if result[0].isdigit():
        result = "N" + result
    return result


def to_camel_case(name: str) -> str:
    pascal = to_pascal_case(name)
    camel = pascal[:1].lower() + pascal[1:] if pascal else "value"
    if camel in CSHARP_KEYWORDS:
        return "@" + camel
    return camel


def safe_cs_identifier(name: str, is_type: bool = False) -> str:
    ident = to_pascal_case(name)
    if not is_type and ident.lower() in CSHARP_KEYWORDS:
        ident = ident + "Value"
    return ident


def sanitize_doc(text: str | None) -> str:
    if not text:
        return ""
    cleaned = " ".join(text.strip().split())
    cleaned = (
        cleaned.replace("&", "&amp;")
        .replace("<", "&lt;")
        .replace(">", "&gt;")
    )
    if len(cleaned) > 220:
        cleaned = cleaned[:217] + "..."
    return cleaned


def collect_schema_refs(obj: Any, refs: set[str]) -> None:
    if isinstance(obj, dict):
        ref = obj.get("$ref")
        if isinstance(ref, str) and ref.startswith("#/components/schemas/"):
            refs.add(ref.split("/")[-1])
        for v in obj.values():
            collect_schema_refs(v, refs)
    elif isinstance(obj, list):
        for item in obj:
            collect_schema_refs(item, refs)


def split_domain_spec(full_spec: dict[str, Any], domain: DomainConfig) -> tuple[dict[str, Any], list[dict[str, str]], int]:
    all_schemas = full_spec.get("components", {}).get("schemas", {})
    domain_paths: dict[str, Any] = {}
    direct_refs: set[str] = set()
    operations: list[dict[str, str]] = []
    deprecated_count = 0

    for path in sorted(full_spec.get("paths", {}).keys()):
        if not matches_prefix(path, domain.prefixes):
            continue
        path_item = full_spec["paths"][path]
        filtered_item: dict[str, Any] = {}
        if "parameters" in path_item:
            filtered_item["parameters"] = path_item["parameters"]
        for method in HTTP_METHODS:
            if method not in path_item:
                continue
            op = path_item[method]
            if op.get("deprecated", False):
                deprecated_count += 1
                continue
            filtered_item[method] = op
            collect_schema_refs(op, direct_refs)
            operations.append({
                "method": method.upper(),
                "path": path,
                "operationId": op.get("operationId", f"{method}_{path}"),
            })
        if any(m in filtered_item for m in HTTP_METHODS):
            if "parameters" in filtered_item:
                collect_schema_refs(filtered_item["parameters"], direct_refs)
            domain_paths[path] = filtered_item

    # Transitive closure of schemas
    queue = list(direct_refs)
    seen = set(direct_refs)
    while queue:
        schema_name = queue.pop()
        if schema_name in all_schemas:
            sub: set[str] = set()
            collect_schema_refs(all_schemas[schema_name], sub)
            for s in sub:
                if s not in seen:
                    seen.add(s)
                    queue.append(s)

    domain_schemas = {k: all_schemas[k] for k in sorted(seen) if k in all_schemas}

    subset = {
        "openapi": full_spec.get("openapi", "3.1.0"),
        "info": {
            "title": f"ElevenLabs {domain.name} API (Split Subset)",
            "version": full_spec.get("info", {}).get("version", "1.0"),
        },
        "paths": domain_paths,
        "components": {
            "schemas": domain_schemas,
        },
    }
    return subset, operations, deprecated_count


def build_schema_name_map(schemas: dict[str, Any]) -> dict[str, str]:
    mapping: dict[str, str] = {}
    used: set[str] = set()
    for raw_name in sorted(schemas.keys()):
        candidate = safe_cs_identifier(raw_name, is_type=True)
        # Avoid colliding with common BCL/endpoint names
        if candidate in {"Object", "String", "Task", "Stream", "HttpClient", "HttpResponseMessage"}:
            candidate += "Model"
        base = candidate
        idx = 2
        while candidate in used:
            candidate = f"{base}{idx}"
            idx += 1
        used.add(candidate)
        mapping[raw_name] = candidate
    return mapping


def unwrap_nullable_schema(schema: dict[str, Any]) -> tuple[dict[str, Any], bool]:
    """Unwraps OpenAPI 3.1.0 nullable unions (anyOf/oneOf with null, or type: [T, 'null'])."""
    if not isinstance(schema, dict):
        return {}, True

    if isinstance(schema.get("type"), list):
        types = [t for t in schema["type"] if t != "null"]
        is_null = "null" in schema["type"]
        if len(types) == 1:
            copy = dict(schema)
            copy["type"] = types[0]
            return copy, is_null
        return schema, is_null

    for union_key in ("anyOf", "oneOf"):
        variants = schema.get(union_key)
        if isinstance(variants, list):
            non_null = [v for v in variants if not (isinstance(v, dict) and v.get("type") == "null")]
            has_null = len(non_null) < len(variants)
            if len(non_null) == 1 and isinstance(non_null[0], dict):
                return non_null[0], has_null

    return schema, False


def is_object_model_schema(schema: dict[str, Any]) -> bool:
    if not isinstance(schema, dict):
        return False
    if "enum" in schema:
        return False
    if schema.get("type") == "object" and "properties" in schema:
        return True
    if "properties" in schema and isinstance(schema["properties"], dict):
        return True
    if "allOf" in schema and isinstance(schema["allOf"], list):
        return True
    return False


def is_string_enum_schema(schema: dict[str, Any]) -> bool:
    if not isinstance(schema, dict):
        return False
    vals = schema.get("enum")
    return isinstance(vals, list) and len(vals) > 0 and all(isinstance(v, str) for v in vals)


def resolve_cs_type(
    schema: dict[str, Any] | None,
    schemas: dict[str, Any],
    name_map: dict[str, str],
    nullable: bool = True,
) -> tuple[str, bool]:
    """Returns (csharp_type_without_nullable_suffix, is_value_type)."""
    if not schema or not isinstance(schema, dict):
        return "JsonElement", True

    schema, _ = unwrap_nullable_schema(schema)

    if "$ref" in schema:
        ref_name = schema["$ref"].split("/")[-1]
        ref_schema = schemas.get(ref_name, {})
        if is_object_model_schema(ref_schema):
            return name_map[ref_name], False
        if is_string_enum_schema(ref_schema):
            return "string", False
        # Otherwise recursively resolve non-object alias schema (e.g., union/primitive/array)
        return resolve_cs_type(ref_schema, schemas, name_map, nullable)

    if "const" in schema:
        val = schema["const"]
        if isinstance(val, bool):
            return "bool", True
        if isinstance(val, int):
            return "int", True
        if isinstance(val, float):
            return "double", True
        return "string", False

    if "enum" in schema:
        vals = schema["enum"]
        if vals and all(isinstance(v, str) for v in vals):
            return "string", False
        if vals and all(isinstance(v, int) and not isinstance(v, bool) for v in vals):
            return "int", True
        return "JsonElement", True

    if "anyOf" in schema or "oneOf" in schema:
        variants = schema.get("anyOf") or schema.get("oneOf") or []
        non_null = [v for v in variants if not (isinstance(v, dict) and v.get("type") == "null")]
        if len(non_null) == 1:
            return resolve_cs_type(non_null[0], schemas, name_map, nullable)
        # If all non-null variants resolve to string, use string
        resolved = [resolve_cs_type(v, schemas, name_map, nullable) for v in non_null if isinstance(v, dict)]
        if resolved and all(t == "string" for t, _ in resolved):
            return "string", False
        return "JsonElement", True

    if "allOf" in schema:
        items = schema["allOf"]
        if len(items) == 1 and isinstance(items[0], dict):
            return resolve_cs_type(items[0], schemas, name_map, nullable)
        return "JsonElement", True

    stype = schema.get("type")
    if stype == "string":
        return "string", False
    if stype == "integer":
        fmt = schema.get("format", "")
        if fmt == "int64":
            return "long", True
        return "int", True
    if stype == "number":
        return "double", True
    if stype == "boolean":
        return "bool", True
    if stype == "array":
        item_type, _ = resolve_cs_type(schema.get("items"), schemas, name_map, nullable=False)
        return f"List<{item_type}>", False
    if stype == "object":
        addl = schema.get("additionalProperties")
        if isinstance(addl, dict):
            val_type, val_is_vt = resolve_cs_type(addl, schemas, name_map, nullable=True)
            val_nullable = f"{val_type}?" if not val_type.endswith("?") else val_type
            return f"Dictionary<string, {val_nullable}>", False
        return "Dictionary<string, JsonElement>", False

    return "JsonElement", True


def flatten_all_of_properties(schema: dict[str, Any], schemas: dict[str, Any], visited: set[str] | None = None) -> dict[str, Any]:
    if visited is None:
        visited = set()
    props: dict[str, Any] = {}
    if "allOf" in schema and isinstance(schema["allOf"], list):
        for part in schema["allOf"]:
            if not isinstance(part, dict):
                continue
            if "$ref" in part:
                ref_name = part["$ref"].split("/")[-1]
                if ref_name not in visited and ref_name in schemas:
                    visited.add(ref_name)
                    props.update(flatten_all_of_properties(schemas[ref_name], schemas, visited))
            else:
                props.update(flatten_all_of_properties(part, schemas, visited))
    if isinstance(schema.get("properties"), dict):
        props.update(schema["properties"])
    return props


def generate_models_cs(domain: DomainConfig, domain_spec: dict[str, Any]) -> tuple[str, dict[str, str]]:
    schemas = domain_spec.get("components", {}).get("schemas", {})
    name_map = build_schema_name_map(schemas)

    lines: list[str] = [
        "// <auto-generated>",
        f"// Generated by tools/openapi-codegen/generate.py for {domain.project_dir}.",
        "// Do not edit this file manually. Regenerate via: python3 tools/openapi-codegen/generate.py",
        "// </auto-generated>",
        "",
        "#nullable enable",
        "",
        "using System.Collections.Generic;",
        "using System.Text.Json;",
        "using System.Text.Json.Serialization;",
        "",
        f"namespace {domain.namespace}.Models",
        "{",
    ]

    for raw_name in sorted(schemas.keys()):
        schema = schemas[raw_name]
        cs_name = name_map[raw_name]

        if is_string_enum_schema(schema):
            doc = sanitize_doc(schema.get("description"))
            if doc:
                lines.append(f"    /// <summary>{doc}</summary>")
            lines.append(f"    public static class {cs_name}")
            lines.append("    {")
            used_members: set[str] = set()
            for raw_val in schema["enum"]:
                member = to_pascal_case(raw_val) if raw_val else "Empty"
                if member == cs_name:
                    member += "Value"
                base = member
                idx = 2
                while member in used_members:
                    member = f"{base}{idx}"
                    idx += 1
                used_members.add(member)
                escaped = raw_val.replace("\\", "\\\\").replace('"', '\\"')
                lines.append(f'        public const string {member} = "{escaped}";')
            lines.append("    }")
            lines.append("")
            continue

        if not is_object_model_schema(schema):
            continue

        props = flatten_all_of_properties(schema, schemas)
        doc = sanitize_doc(schema.get("description"))
        if doc:
            lines.append(f"    /// <summary>{doc}</summary>")
        lines.append(f"    public partial class {cs_name}")
        lines.append("    {")

        used_prop_names: set[str] = {"AdditionalProperties"}
        for prop_key, prop_schema in props.items():
            prop_name = safe_cs_identifier(prop_key, is_type=False)
            if prop_name == cs_name:
                prop_name += "Value"
            base = prop_name
            idx = 2
            while prop_name in used_prop_names:
                prop_name = f"{base}{idx}"
                idx += 1
            used_prop_names.add(prop_name)

            cs_type, _ = resolve_cs_type(prop_schema, schemas, name_map, nullable=True)
            nullable_type = cs_type if cs_type.endswith("?") else f"{cs_type}?"
            escaped_key = prop_key.replace("\\", "\\\\").replace('"', '\\"')
            lines.append(f'        [JsonPropertyName("{escaped_key}")]')
            lines.append(f"        public {nullable_type} {prop_name} {{ get; set; }}")
            lines.append("")

        lines.append("        [JsonExtensionData]")
        lines.append("        public Dictionary<string, JsonElement>? AdditionalProperties { get; set; }")
        lines.append("    }")
        lines.append("")

    lines.append("}")
    lines.append("")
    return "\n".join(lines), name_map


def relative_endpoint_path(full_path: str, root: str) -> str:
    # Strip leading /v1/
    if full_path.startswith("/v1/"):
        rel = full_path[len("/v1/"):]
    else:
        rel = full_path.lstrip("/")

    if root:
        if rel == root:
            return ""
        if rel.startswith(root + "/"):
            return rel[len(root):]
    return rel


def build_path_interpolation(rel_path: str, path_param_map: dict[str, str]) -> str:
    if not path_param_map:
        return f'"{rel_path}"'

    def repl(match: re.Match[str]) -> str:
        raw = match.group(1)
        cs_var = path_param_map.get(raw, to_camel_case(raw))
        return f'{{Uri.EscapeDataString(Convert.ToString({cs_var}, CultureInfo.InvariantCulture) ?? string.Empty)}}'

    interpolated = re.sub(r"\{([^}]+)\}", repl, rel_path)
    return f'$"{interpolated}"'


def generate_endpoint_cs(
    domain: DomainConfig,
    domain_spec: dict[str, Any],
    name_map: dict[str, str],
) -> str:
    schemas = domain_spec.get("components", {}).get("schemas", {})
    paths = domain_spec.get("paths", {})

    lines: list[str] = [
        "// <auto-generated>",
        f"// Generated by tools/openapi-codegen/generate.py for {domain.project_dir}.",
        "// Do not edit this file manually. Regenerate via: python3 tools/openapi-codegen/generate.py",
        "// </auto-generated>",
        "",
        "#nullable enable",
        "",
        "using System;",
        "using System.Collections.Generic;",
        "using System.Globalization;",
        "using System.Net.Http;",
        "using System.Text.Json;",
        "using System.Threading;",
        "using System.Threading.Tasks;",
        f"using {domain.namespace}.Models;",
        "",
        f"namespace {domain.namespace}",
        "{",
        f"    /// <summary>Auto-generated ElevenLabs {domain.name} API endpoint client.</summary>",
        f"    public partial class {domain.endpoint_class} : ElevenLabsBaseEndPoint",
        "    {",
        f"        public {domain.endpoint_class}(ElevenLabsClient client) : base(client) {{ }}",
        "",
        f'        protected override string Root => "{domain.root}";',
        "",
    ]

    used_methods: set[str] = set()

    for path in sorted(paths.keys()):
        path_item = paths[path]
        shared_params = path_item.get("parameters", [])
        for method in HTTP_METHODS:
            if method not in path_item:
                continue
            op = path_item[method]
            op_id = op.get("operationId") or f"{method}_{path}"
            method_name = to_pascal_case(op_id)
            if not method_name.endswith("Async"):
                method_name += "Async"
            base_name = method_name
            idx = 2
            while method_name in used_methods:
                method_name = f"{base_name[:-5]}{idx}Async"
                idx += 1
            used_methods.add(method_name)

            # Merge path + op parameters
            param_by_key: dict[tuple[str, str], dict[str, Any]] = {}
            for p in shared_params + op.get("parameters", []):
                if "$ref" in p:
                    continue
                key = (p.get("in", ""), p.get("name", ""))
                param_by_key[key] = p
            params = list(param_by_key.values())

            # Filter out xi-api-key header (managed by ElevenLabsClient)
            params = [
                p for p in params
                if not (p.get("in") == "header" and p.get("name", "").lower() == "xi-api-key")
            ]

            path_params = [p for p in params if p.get("in") == "path"]
            query_params = [p for p in params if p.get("in") == "query"]
            header_params = [p for p in params if p.get("in") == "header"]

            # Inspect request body
            rb = op.get("requestBody") or {}
            rb_content = rb.get("content") or {}
            rb_required = bool(rb.get("required", False))
            body_kind = "none"
            body_cs_type = ""
            if "application/json" in rb_content:
                body_kind = "json"
                body_schema = rb_content["application/json"].get("schema")
                body_cs_type, _ = resolve_cs_type(body_schema, schemas, name_map, nullable=not rb_required)
            elif "multipart/form-data" in rb_content:
                body_kind = "multipart"
                body_cs_type = "MultipartFormDataContent"
            elif rb_content:
                body_kind = "raw"
                body_cs_type = "HttpContent"

            # Inspect 2xx response
            resp_kind = "void"
            resp_cs_type = ""
            responses = op.get("responses") or {}
            success_codes = sorted([c for c in responses.keys() if str(c).startswith("2")])
            if success_codes:
                resp_obj = responses[success_codes[0]]
                resp_content = resp_obj.get("content") or {}
                if "application/json" in resp_content:
                    resp_kind = "json"
                    resp_schema = resp_content["application/json"].get("schema")
                    resp_cs_type, _ = resolve_cs_type(resp_schema, schemas, name_map, nullable=False)
                elif "multipart/mixed" in resp_content or "text/event-stream" in resp_content:
                    resp_kind = "stream_response"
                    resp_cs_type = "HttpResponseMessage"
                elif any(ct.startswith("text/") for ct in resp_content.keys()):
                    resp_kind = "text"
                    resp_cs_type = "string"
                elif resp_content:
                    resp_kind = "bytes"
                    resp_cs_type = "byte[]"

            # Build C# method signature parameters (required first, then optional, then CancellationToken)
            used_param_names: set[str] = {"cancellationToken", "queryParameters", "url", "response", "requestMessage", "httpContent"}
            path_param_vars: dict[str, str] = {}
            query_param_entries: list[tuple[str, str, bool, str, bool]] = []  # (raw_name, cs_var, is_array, cs_type, is_required)
            header_param_entries: list[tuple[str, str]] = []

            req_sigs: list[str] = []
            opt_sigs: list[str] = []

            def alloc_var(raw: str) -> str:
                v = to_camel_case(raw)
                clean = v.lstrip("@")
                base_v = clean
                n = 2
                while clean in used_param_names:
                    clean = f"{base_v}{n}"
                    n += 1
                used_param_names.add(clean)
                return ("@" + clean) if clean in CSHARP_KEYWORDS else clean

            for p in path_params:
                p_name = p["name"]
                p_var = alloc_var(p_name)
                path_param_vars[p_name] = p_var
                p_type, _ = resolve_cs_type(p.get("schema"), schemas, name_map, nullable=False)
                req_sigs.append(f"{p_type} {p_var}")

            body_var = ""
            if body_kind != "none":
                body_var = alloc_var("request" if body_kind == "json" else "content")
                if rb_required:
                    req_sigs.append(f"{body_cs_type} {body_var}")
                else:
                    opt_sigs.append(f"{body_cs_type}? {body_var} = null")

            for p in query_params:
                p_name = p["name"]
                p_var = alloc_var(p_name)
                p_schema, _ = unwrap_nullable_schema(p.get("schema") or {})
                is_array = p_schema.get("type") == "array"
                if is_array:
                    item_type, _ = resolve_cs_type(p_schema.get("items"), schemas, name_map, nullable=False)
                    p_type = f"IEnumerable<{item_type}>"
                else:
                    p_type, _ = resolve_cs_type(p_schema, schemas, name_map, nullable=True)
                is_req = bool(p.get("required", False))
                query_param_entries.append((p_name, p_var, is_array, p_type, is_req))
                if is_req:
                    req_sigs.append(f"{p_type} {p_var}")
                else:
                    opt_sigs.append(f"{p_type}? {p_var} = null")

            for p in header_params:
                p_name = p["name"]
                p_var = alloc_var(p_name)
                p_type, _ = resolve_cs_type(p.get("schema"), schemas, name_map, nullable=True)
                header_param_entries.append((p_name, p_var))
                if p.get("required", False):
                    req_sigs.append(f"{p_type} {p_var}")
                else:
                    opt_sigs.append(f"{p_type}? {p_var} = null")

            all_sigs = req_sigs + opt_sigs + ["CancellationToken cancellationToken = default"]
            ret_type = "Task" if resp_kind == "void" else f"Task<{resp_cs_type}>"

            summary = sanitize_doc(op.get("summary") or op.get("description") or f"{method.upper()} {path}")
            lines.append(f"        /// <summary>{summary} (<c>{method.upper()} {path}</c>).</summary>")
            lines.append(f"        public async {ret_type} {method_name}({', '.join(all_sigs)})")
            lines.append("        {")

            # Build query parameters
            if query_param_entries:
                lines.append("            var queryParameters = new List<KeyValuePair<string, string>>();")
                for raw_q, cs_var, is_array, p_type, is_req in query_param_entries:
                    esc_q = raw_q.replace("\\", "\\\\").replace('"', '\\"')
                    if is_array:
                        lines.append(f"            if ({cs_var} != null)")
                        lines.append("            {")
                        lines.append(f"                foreach (var item in {cs_var})")
                        lines.append("                {")
                        lines.append(f'                    queryParameters.Add(new KeyValuePair<string, string>("{esc_q}", Convert.ToString(item, CultureInfo.InvariantCulture) ?? string.Empty));')
                        lines.append("                }")
                        lines.append("            }")
                    elif p_type == "bool":
                        if is_req:
                            lines.append(f'            queryParameters.Add(new KeyValuePair<string, string>("{esc_q}", {cs_var} ? "true" : "false"));')
                        else:
                            lines.append(f"            if ({cs_var}.HasValue)")
                            lines.append("            {")
                            lines.append(f'                queryParameters.Add(new KeyValuePair<string, string>("{esc_q}", {cs_var}.Value ? "true" : "false"));')
                            lines.append("            }")
                    elif p_type == "string":
                        if is_req:
                            lines.append(f'            queryParameters.Add(new KeyValuePair<string, string>("{esc_q}", {cs_var}));')
                        else:
                            lines.append(f"            if ({cs_var} != null)")
                            lines.append("            {")
                            lines.append(f'                queryParameters.Add(new KeyValuePair<string, string>("{esc_q}", {cs_var}));')
                            lines.append("            }")
                    else:
                        if is_req:
                            lines.append(f'            queryParameters.Add(new KeyValuePair<string, string>("{esc_q}", Convert.ToString({cs_var}, CultureInfo.InvariantCulture) ?? string.Empty));')
                        else:
                            lines.append(f"            if ({cs_var} != null)")
                            lines.append("            {")
                            lines.append(f'                queryParameters.Add(new KeyValuePair<string, string>("{esc_q}", Convert.ToString({cs_var}, CultureInfo.InvariantCulture) ?? string.Empty));')
                            lines.append("            }")

            rel_path = relative_endpoint_path(path, domain.root)
            path_expr = build_path_interpolation(rel_path, path_param_vars)
            if query_param_entries:
                lines.append(f"            var url = BuildUrl({path_expr}, queryParameters);")
            else:
                lines.append(f"            var url = BuildUrl({path_expr});")

            http_method_expr = {
                "get": "HttpMethod.Get",
                "post": "HttpMethod.Post",
                "put": "HttpMethod.Put",
                "patch": "HttpMethod.Patch",
                "delete": "HttpMethod.Delete",
            }[method]

            lines.append(f"            using var requestMessage = new HttpRequestMessage({http_method_expr}, url);")

            for raw_h, cs_var in header_param_entries:
                esc_h = raw_h.replace("\\", "\\\\").replace('"', '\\"')
                lines.append(f"            if ({cs_var} != null)")
                lines.append("            {")
                lines.append(f'                requestMessage.Headers.TryAddWithoutValidation("{esc_h}", Convert.ToString({cs_var}, CultureInfo.InvariantCulture));')
                lines.append("            }")

            if body_kind == "json":
                if rb_required:
                    lines.append(f"            requestMessage.Content = CreateJsonContent({body_var});")
                else:
                    lines.append(f"            if ({body_var} != null)")
                    lines.append("            {")
                    lines.append(f"                requestMessage.Content = CreateJsonContent({body_var});")
                    lines.append("            }")
            elif body_kind in ("multipart", "raw"):
                if rb_required:
                    lines.append(f"            requestMessage.Content = {body_var};")
                else:
                    lines.append(f"            if ({body_var} != null)")
                    lines.append("            {")
                    lines.append(f"                requestMessage.Content = {body_var};")
                    lines.append("            }")

            if resp_kind == "stream_response":
                lines.append("            var response = await SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);")
                lines.append("            if (!response.IsSuccessStatusCode)")
                lines.append("            {")
                lines.append("                await CheckResponseAsync(response, requestMessage.Content, cancellationToken).ConfigureAwait(false);")
                lines.append("            }")
                lines.append("            return response;")
            elif resp_kind == "json":
                lines.append("            using var response = await SendAsync(requestMessage, cancellationToken).ConfigureAwait(false);")
                lines.append(f"            return await DeserializeAsync<{resp_cs_type}>(response, requestMessage.Content, cancellationToken).ConfigureAwait(false);")
            elif resp_kind == "text":
                lines.append("            using var response = await SendAsync(requestMessage, cancellationToken).ConfigureAwait(false);")
                lines.append("            return await ReadAsStringAsync(response, requestMessage.Content, cancellationToken).ConfigureAwait(false);")
            elif resp_kind == "bytes":
                lines.append("            using var response = await SendAsync(requestMessage, cancellationToken).ConfigureAwait(false);")
                lines.append("            await CheckResponseAsync(response, requestMessage.Content, cancellationToken).ConfigureAwait(false);")
                lines.append("            return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);")
            else:
                lines.append("            using var response = await SendAsync(requestMessage, cancellationToken).ConfigureAwait(false);")
                lines.append("            await CheckResponseAsync(response, requestMessage.Content, cancellationToken).ConfigureAwait(false);")

            lines.append("        }")
            lines.append("")

    lines.append("    }")
    lines.append("}")
    lines.append("")
    return "\n".join(lines)


def build_manifest(full_spec: dict[str, Any], domain_ops: dict[str, list[dict[str, str]]], domain_deprecated: dict[str, int], domain_hashes: dict[str, str]) -> dict[str, Any]:
    total_active = 0
    total_deprecated = 0
    core_media: dict[str, Any] = {}

    for name, prefixes in CORE_MEDIA_DOMAINS.items():
        ops: list[dict[str, str]] = []
        for path in sorted(full_spec.get("paths", {}).keys()):
            if not matches_prefix(path, prefixes):
                continue
            for m in HTTP_METHODS:
                if m in full_spec["paths"][path] and not full_spec["paths"][path][m].get("deprecated", False):
                    ops.append({
                        "method": m.upper(),
                        "path": path,
                        "operationId": full_spec["paths"][path][m].get("operationId", f"{m}_{path}"),
                    })
        core_media[name] = {
            "prefixes": list(prefixes),
            "activeOperations": len(ops),
            "operations": ops,
        }

    for path, item in full_spec.get("paths", {}).items():
        for m in HTTP_METHODS:
            if m in item:
                if item[m].get("deprecated", False):
                    total_deprecated += 1
                else:
                    total_active += 1

    companions: dict[str, Any] = {}
    for d in DOMAINS:
        companions[d.name] = {
            "packageId": d.project_dir,
            "prefixes": list(d.prefixes),
            "activeOperations": len(domain_ops[d.name]),
            "deprecatedExcluded": domain_deprecated[d.name],
            "specSha256": domain_hashes[d.name],
            "operations": domain_ops[d.name],
        }

    return {
        "openapi": full_spec.get("openapi", "3.1.0"),
        "infoVersion": full_spec.get("info", {}).get("version", "1.0"),
        "totalActiveOperations": total_active,
        "totalDeprecatedOperations": total_deprecated,
        "totalSchemas": len(full_spec.get("components", {}).get("schemas", {})),
        "companionPackages": companions,
        "coreMediaEndpoints": core_media,
    }


def load_spec(spec_path: str | None, url: str | None) -> dict[str, Any]:
    if spec_path:
        with open(spec_path, "r", encoding="utf-8") as f:
            return json.load(f)
    if url:
        with urllib.request.urlopen(url, timeout=60) as resp:
            return json.loads(resp.read().decode("utf-8"))
    raise ValueError("Either --spec or --url must be provided when splitting a full OpenAPI document.")


def sha256_text(text: str) -> str:
    return hashlib.sha256(text.encode("utf-8")).hexdigest()


def generate_from_full_spec(repo_root: Path, full_spec: dict[str, Any], check_only: bool) -> int:
    specs_dir = repo_root / "specs"
    domain_ops: dict[str, list[dict[str, str]]] = {}
    domain_deprecated: dict[str, int] = {}
    domain_hashes: dict[str, str] = {}
    expected_files: dict[Path, str] = {}

    for domain in DOMAINS:
        subset, ops, dep_count = split_domain_spec(full_spec, domain)
        domain_ops[domain.name] = ops
        domain_deprecated[domain.name] = dep_count
        spec_json = json.dumps(subset, indent=2, sort_keys=False) + "\n"
        domain_hashes[domain.name] = sha256_text(spec_json)
        expected_files[specs_dir / f"{domain.slug}.openapi.json"] = spec_json

        models_cs, name_map = generate_models_cs(domain, subset)
        endpoint_cs = generate_endpoint_cs(domain, subset, name_map)

        gen_dir = repo_root / domain.project_dir / "Generated"
        expected_files[gen_dir / "Models.g.cs"] = models_cs
        expected_files[gen_dir / f"{domain.name}Endpoint.g.cs"] = endpoint_cs

    manifest = build_manifest(full_spec, domain_ops, domain_deprecated, domain_hashes)
    expected_files[specs_dir / "openapi-manifest.json"] = json.dumps(manifest, indent=2) + "\n"

    return write_or_check(expected_files, repo_root, check_only)


def generate_from_split_specs(repo_root: Path, check_only: bool) -> int:
    specs_dir = repo_root / "specs"
    expected_files: dict[Path, str] = {}

    for domain in DOMAINS:
        spec_file = specs_dir / f"{domain.slug}.openapi.json"
        if not spec_file.exists():
            print(f"ERROR: Missing split spec {spec_file}", file=sys.stderr)
            return 1
        with open(spec_file, "r", encoding="utf-8") as f:
            subset = json.load(f)

        models_cs, name_map = generate_models_cs(domain, subset)
        endpoint_cs = generate_endpoint_cs(domain, subset, name_map)

        gen_dir = repo_root / domain.project_dir / "Generated"
        expected_files[gen_dir / "Models.g.cs"] = models_cs
        expected_files[gen_dir / f"{domain.name}Endpoint.g.cs"] = endpoint_cs

    return write_or_check(expected_files, repo_root, check_only)


def write_or_check(expected_files: dict[Path, str], repo_root: Path, check_only: bool) -> int:
    drifted: list[Path] = []
    for path, content in expected_files.items():
        if check_only:
            if not path.exists() or path.read_text(encoding="utf-8") != content:
                drifted.append(path)
        else:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(content, encoding="utf-8")

    if check_only:
        if drifted:
            print("ERROR: Generated files are out of date with OpenAPI specs:", file=sys.stderr)
            for p in drifted:
                print(f"  - {p.relative_to(repo_root)}", file=sys.stderr)
            return 1
        print("OK: All generated companion package files match the committed OpenAPI 3.1.0 split specs.")
        return 0

    print(f"Generated {len(expected_files)} files successfully.")
    return 0


def run_drift_check(repo_root: Path, full_spec: dict[str, Any]) -> int:
    manifest_path = repo_root / "specs" / "openapi-manifest.json"
    if not manifest_path.exists():
        print(f"ERROR: Manifest not found at {manifest_path}", file=sys.stderr)
        return 1

    committed = json.loads(manifest_path.read_text(encoding="utf-8"))
    drift_messages: list[str] = []

    for domain in DOMAINS:
        _, live_ops, _ = split_domain_spec(full_spec, domain)
        live_set = {(op["method"], op["path"]) for op in live_ops}
        committed_ops = committed.get("companionPackages", {}).get(domain.name, {}).get("operations", [])
        committed_set = {(op["method"], op["path"]) for op in committed_ops}

        added = sorted(live_set - committed_set)
        removed = sorted(committed_set - live_set)
        if added:
            drift_messages.append(f"[{domain.name}] {len(added)} new operation(s): {added[:5]}")
        if removed:
            drift_messages.append(f"[{domain.name}] {len(removed)} removed operation(s): {removed[:5]}")

    for name, prefixes in CORE_MEDIA_DOMAINS.items():
        live_set = set()
        for path, item in full_spec.get("paths", {}).items():
            if not matches_prefix(path, prefixes):
                continue
            for m in HTTP_METHODS:
                if m in item and not item[m].get("deprecated", False):
                    live_set.add((m.upper(), path))
        committed_ops = committed.get("coreMediaEndpoints", {}).get(name, {}).get("operations", [])
        committed_set = {(op["method"], op["path"]) for op in committed_ops}
        added = sorted(live_set - committed_set)
        removed = sorted(committed_set - live_set)
        if added:
            drift_messages.append(f"[{name}] {len(added)} new operation(s): {added[:5]}")
        if removed:
            drift_messages.append(f"[{name}] {len(removed)} removed operation(s): {removed[:5]}")

    if drift_messages:
        print("DRIFT DETECTED against OpenAPI 3.1.0 specification:", file=sys.stderr)
        for msg in drift_messages:
            print(f"  - {msg}", file=sys.stderr)
        return 2

    print("OK: No OpenAPI 3.1.0 operation drift detected across all 6 platform domains.")
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(description="ElevenLabs-DotNet OpenAPI 3.1.0 companion package generator")
    parser.add_argument("--spec", help="Path to full OpenAPI 3.1.0 JSON specification")
    parser.add_argument("--url", help=f"URL to fetch full OpenAPI 3.1.0 JSON specification (e.g. {DEFAULT_SPEC_URL})")
    parser.add_argument("--check", action="store_true", help="Verify generated code matches specs without writing files")
    parser.add_argument("--drift-check", action="store_true", help="Check for operation drift against specs/openapi-manifest.json")
    args = parser.parse_args()

    repo_root = Path(__file__).resolve().parents[2]

    if args.drift_check:
        spec = load_spec(args.spec, args.url or DEFAULT_SPEC_URL)
        return run_drift_check(repo_root, spec)

    if args.spec or args.url:
        spec = load_spec(args.spec, args.url)
        return generate_from_full_spec(repo_root, spec, check_only=args.check)

    return generate_from_split_specs(repo_root, check_only=args.check)


if __name__ == "__main__":
    sys.exit(main())
