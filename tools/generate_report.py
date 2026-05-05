#!/usr/bin/env python3
"""
Generates BENCHMARKS.html from benchmark source files and BenchmarkDotNet results.

Usage:
    python tools/generate_report.py
    python tools/generate_report.py --output docs/report.html
    python tools/generate_report.py --open
"""

import argparse
import html as html_lib
import re
import sys
import webbrowser
from datetime import datetime
from pathlib import Path

REPO_ROOT = Path(__file__).parent.parent
SRC_DIR = REPO_ROOT / "src" / "Benchmarks.DotNet"
RESULTS_DIR = REPO_ROOT / "BenchmarkDotNet.Artifacts" / "results"
DEFAULT_OUTPUT = REPO_ROOT / "BENCHMARKS.html"

# Columns produced by BenchmarkDotNet — anything else is a [Params] column
METRIC_COLUMNS = {
    "Method", "Mean", "Error", "StdDev", "Median", "Min", "Max",
    "Ratio", "RatioSD", "Gen0", "Gen1", "Gen2", "Allocated", "Alloc Ratio",
    "Op/s", "BranchMispredictions/Op", "Completed Work Items",
}


# ---------------------------------------------------------------------------
# Source file parsing
# ---------------------------------------------------------------------------

def parse_benchmark_file(path: Path) -> dict | None:
    text = path.read_text(encoding="utf-8")

    ns_match = re.search(r"^namespace ([\w.]+)", text, re.MULTILINE)
    if not ns_match:
        return None

    class_match = re.search(r"public class (\w+Benchmarks)", text)
    if not class_match:
        return None

    lines = text.splitlines()
    return {
        "namespace": ns_match.group(1),
        "class_name": class_match.group(1),
        "description": _extract_class_comment(lines),
        "params": _extract_params(text),
        "methods": _extract_methods(lines),
        "category": path.parent.name,
        "file": str(path.relative_to(REPO_ROOT)),
    }


def _extract_class_comment(lines: list[str]) -> str:
    """Collect the // block immediately above the class attributes."""
    class_idx = next(
        (i for i, l in enumerate(lines) if re.search(r"public class \w+Benchmarks", l)),
        None,
    )
    if class_idx is None:
        return ""

    # Walk upward past attribute lines
    i = class_idx - 1
    while i >= 0 and lines[i].strip().startswith("["):
        i -= 1

    # Collect contiguous // comment lines
    comment_lines: list[str] = []
    while i >= 0:
        s = lines[i].strip()
        if s.startswith("//"):
            comment_lines.insert(0, s[2:].strip())
            i -= 1
        elif s == "" and not comment_lines:
            i -= 1  # skip leading blank lines before comment
        else:
            break

    return " ".join(comment_lines)


def _extract_params(text: str) -> dict | None:
    m = re.search(r"\[Params\(([^)]+)\)\]\s+public \w+ (\w+)\b", text)
    if not m:
        return None
    return {"values": m.group(1), "property": m.group(2)}


def _extract_methods(lines: list[str]) -> list[dict]:
    """Yield [Benchmark] methods with name, baseline flag, and preceding comment."""
    methods: list[dict] = []
    i = 0
    while i < len(lines):
        s = lines[i].strip()
        if re.match(r"\[Benchmark", s):
            is_baseline = "Baseline = true" in s or "Baseline=true" in s

            # Collect // comment lines immediately above [Benchmark]
            comment_lines: list[str] = []
            j = i - 1
            while j >= 0 and lines[j].strip().startswith("//"):
                comment_lines.insert(0, lines[j].strip()[2:].strip())
                j -= 1

            # Find the method declaration on the following lines
            k = i + 1
            while k < min(i + 6, len(lines)):
                ml = lines[k].strip()
                if ml.startswith("["):
                    k += 1
                    continue
                m = re.search(r"public \S+ (\w+)\s*\(", ml)
                if m:
                    methods.append({
                        "name": m.group(1),
                        "is_baseline": is_baseline,
                        "comment": " ".join(comment_lines),
                    })
                    break
                k += 1

            i = k + 1
        else:
            i += 1

    return methods


# ---------------------------------------------------------------------------
# Result file parsing
# ---------------------------------------------------------------------------

def parse_result_file(path: Path) -> dict | None:
    try:
        text = path.read_text(encoding="utf-8")
    except OSError:
        return None

    # Environment block (triple-backtick fenced)
    env_match = re.search(r"```\s*\n([\s\S]*?)\n```", text)
    env_info = env_match.group(1).strip() if env_match else ""

    # Extract table lines
    table_lines: list[str] = []
    in_table = False
    for line in text.splitlines():
        if line.startswith("|"):
            in_table = True
            table_lines.append(line)
        elif in_table:
            if line.strip() == "":
                table_lines.append("")
            else:
                break

    if len(table_lines) < 3:
        return None

    # Parse column headers
    columns = [c.strip() for c in table_lines[0].split("|") if c.strip()]

    # Detect [Params] column: any non-metric column after Method
    param_col = next(
        (c for c in columns[1:] if c not in METRIC_COLUMNS), None
    )

    # Parse data rows (skip header row [0] and separator row [1])
    rows: list[dict | None] = []
    for line in table_lines[2:]:
        if line == "":
            continue
        cells = line.split("|")
        if cells and cells[0].strip() == "":
            cells = cells[1:]
        if cells and cells[-1].strip() == "":
            cells = cells[:-1]
        cells = [c.strip() for c in cells[: len(columns)]]

        if all(c == "" for c in cells):
            rows.append(None)  # param group separator
            continue

        is_baseline = cells[0].startswith("**")
        row = dict(zip(columns, [c.strip("* ") for c in cells]))
        row["_is_baseline"] = is_baseline
        rows.append(row)

    # Drop trailing separators
    while rows and rows[-1] is None:
        rows.pop()

    return {
        "env_info": env_info,
        "columns": columns,
        "param_col": param_col,
        "rows": rows,
    }


# ---------------------------------------------------------------------------
# HTML rendering
# ---------------------------------------------------------------------------

def _h(text: str) -> str:
    return html_lib.escape(str(text))


def _ratio_class(value: str) -> str:
    try:
        v = float(value.replace(",", "."))
    except (ValueError, AttributeError):
        return ""
    if v < 0.5:
        return "ratio-fast2"
    if v < 0.9:
        return "ratio-fast1"
    if v <= 1.1:
        return "ratio-neutral"
    if v <= 2.0:
        return "ratio-slow1"
    return "ratio-slow2"


def _render_result_table(result: dict) -> str:
    columns = result["columns"]
    param_col = result["param_col"]
    rows = result["rows"]
    ratio_col = "Ratio" if "Ratio" in columns else None

    thead = "<thead><tr>" + "".join(f"<th>{_h(c)}</th>" for c in columns) + "</tr></thead>"

    tbody_rows: list[str] = []
    current_param: str | None = None

    for row in rows:
        if row is None:
            continue

        # Param group header when the param value changes
        if param_col and row.get(param_col) != current_param:
            current_param = row[param_col]
            tbody_rows.append(
                f'<tr class="param-group">'
                f'<td colspan="{len(columns)}" class="param-header">'
                f"{_h(param_col)} = {_h(current_param)}</td></tr>"
            )

        cells: list[str] = []
        for col in columns:
            val = row.get(col, "")
            if col == ratio_col:
                rc = _ratio_class(val)
                cells.append(f'<td class="{rc}">{_h(val)}</td>')
            else:
                cells.append(f"<td>{_h(val)}</td>")

        tr_class = "baseline" if row["_is_baseline"] else ""
        tbody_rows.append(f'<tr class="{tr_class}">{"".join(cells)}</tr>')

    return (
        f'<table class="results">'
        f"{thead}<tbody>{''.join(tbody_rows)}</tbody>"
        f"</table>"
    )


def _render_benchmark(bm: dict) -> str:
    class_name = bm["class_name"]
    anchor = f"{bm['category']}-{class_name}".lower()

    # Description
    desc_html = ""
    if bm.get("description"):
        desc_html = f'<div class="description">{_h(bm["description"])}</div>'

    # Methods collapsible
    methods_html = ""
    if bm.get("methods"):
        rows = ""
        for m in bm["methods"]:
            badge = '<span class="badge-baseline">baseline</span>' if m["is_baseline"] else ""
            comment = (
                f'<span class="method-comment">{_h(m["comment"])}</span>'
                if m["comment"]
                else '<span class="method-comment">—</span>'
            )
            rows += f"<tr><td>{_h(m['name'])}</td><td>{badge}</td><td>{comment}</td></tr>"
        n = len(bm["methods"])
        methods_html = (
            f"<details><summary>Benchmark methods ({n})</summary>"
            f'<table class="methods-table"><tbody>{rows}</tbody></table>'
            f"</details>"
        )

    # Results or placeholder
    result = bm.get("result")
    if result:
        results_html = (
            f'<div class="results-title">Latest results</div>'
            f"{_render_result_table(result)}"
        )
    else:
        filter_name = class_name.replace("Benchmarks", "")
        run_cmd = (
            f"dotnet run --project src/Benchmarks.DotNet -c Release"
            f" -- --filter \"*{filter_name}*\""
        )
        results_html = (
            f'<div class="no-results">'
            f"<p>No results yet &mdash; run:</p>"
            f"<code>{_h(run_cmd)}</code>"
            f"</div>"
        )

    return (
        f'<article class="benchmark" id="{_h(anchor)}">'
        f"<h3>{_h(class_name)}</h3>"
        f"{desc_html}{methods_html}{results_html}"
        f"</article>"
    )


def _render_category(category: str, benchmarks: list) -> str:
    cards = "".join(_render_benchmark(bm) for bm in benchmarks)
    return (
        f'<section><div class="category-header" id="{_h(category.lower())}">'
        f"<h2>{_h(category)}</h2></div>{cards}</section>"
    )


def _build_sidebar(categories: dict) -> str:
    items: list[str] = []
    for category in sorted(categories):
        items.append(f'<div class="nav-category">{_h(category)}</div>')
        for bm in categories[category]:
            anchor = f"{category}-{bm['class_name']}".lower()
            label = bm["class_name"].replace("Benchmarks", "")
            dot = "" if bm.get("result") else ' <span class="dot-missing">●</span>'
            items.append(
                f'<a class="nav-item" href="#{_h(anchor)}">{_h(label)}{dot}</a>'
            )
    return "\n".join(items)


# ---------------------------------------------------------------------------
# CSS
# ---------------------------------------------------------------------------

CSS = """
* { margin: 0; padding: 0; box-sizing: border-box; }
body {
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  font-size: 14px; color: #1e293b; background: #f1f5f9;
  display: flex; min-height: 100vh;
}
/* Sidebar */
nav {
  width: 230px; min-height: 100vh; background: #0f172a; color: #94a3b8;
  position: fixed; top: 0; left: 0; overflow-y: auto; padding: 20px 0; z-index: 10;
}
nav > .nav-title {
  font-size: 13px; font-weight: 700; letter-spacing: 0.5px; color: #e2e8f0;
  padding: 0 16px 16px; border-bottom: 1px solid #1e293b; margin-bottom: 8px;
}
.nav-category {
  font-size: 10px; font-weight: 700; text-transform: uppercase;
  letter-spacing: 1px; color: #475569; padding: 12px 16px 4px;
}
.nav-item {
  display: block; padding: 4px 16px 4px 28px; font-size: 12px;
  color: #94a3b8; text-decoration: none;
}
.nav-item:hover { color: #f1f5f9; background: #1e293b; }
.dot-missing { color: #f87171; font-size: 8px; vertical-align: middle; }
/* Main */
main { margin-left: 230px; padding: 40px 48px; flex: 1; }
header.page-header { margin-bottom: 40px; }
header.page-header h1 { font-size: 26px; font-weight: 700; color: #0f172a; margin-bottom: 10px; }
.env-info {
  font-size: 12px; color: #475569; font-family: monospace;
  background: white; border: 1px solid #e2e8f0; border-radius: 6px;
  padding: 12px 16px; margin-top: 12px; white-space: pre; line-height: 1.6;
}
.meta { font-size: 12px; color: #94a3b8; margin-top: 10px; }
/* Categories */
.category-header { margin: 48px 0 20px; padding-bottom: 10px; border-bottom: 2px solid #e2e8f0; }
.category-header h2 { font-size: 20px; font-weight: 700; color: #0f172a; }
/* Benchmark cards */
article.benchmark {
  background: white; border: 1px solid #e2e8f0; border-radius: 10px;
  padding: 24px 28px; margin-bottom: 20px;
  box-shadow: 0 1px 3px rgba(0,0,0,.04);
}
article.benchmark h3 {
  font-size: 16px; font-weight: 600; color: #0f172a; margin-bottom: 14px;
  font-family: 'SFMono-Regular', Consolas, 'Liberation Mono', monospace;
}
.description {
  color: #475569; line-height: 1.65; margin-bottom: 16px; font-size: 13px;
  background: #f8fafc; border-left: 3px solid #3b82f6;
  padding: 10px 14px; border-radius: 0 6px 6px 0;
}
/* Methods */
details { margin-bottom: 16px; }
details summary {
  cursor: pointer; color: #3b82f6; font-size: 13px; font-weight: 500;
  user-select: none; padding: 4px 0;
}
details summary:hover { color: #2563eb; }
.methods-table {
  width: 100%; border-collapse: collapse; font-size: 12px; margin-top: 10px;
}
.methods-table td {
  padding: 5px 10px; border-bottom: 1px solid #f1f5f9; vertical-align: middle;
}
.methods-table td:first-child { font-family: monospace; color: #0f172a; width: 220px; }
.methods-table td:nth-child(2) { width: 80px; }
.badge-baseline {
  background: #dbeafe; color: #1d4ed8; font-size: 10px;
  padding: 2px 7px; border-radius: 10px; font-weight: 600;
}
.method-comment { color: #64748b; }
/* Results table */
.results-title { font-weight: 600; font-size: 13px; margin-bottom: 10px; color: #374151; }
table.results { width: 100%; border-collapse: collapse; font-size: 12.5px; }
table.results th {
  background: #f8fafc; padding: 7px 14px; text-align: right;
  font-size: 11px; font-weight: 600; text-transform: uppercase;
  letter-spacing: 0.5px; color: #475569; border-bottom: 2px solid #e2e8f0;
}
table.results th:first-child { text-align: left; }
table.results td { padding: 7px 14px; border-bottom: 1px solid #f8fafc; text-align: right; }
table.results td:first-child { text-align: left; font-family: monospace; font-size: 12px; }
table.results tr.baseline { background: #eff6ff; }
table.results tr.baseline td:first-child { font-weight: 600; }
table.results tr.param-group td {
  background: #f8fafc; padding: 8px 14px; font-size: 11px; font-weight: 700;
  text-transform: uppercase; letter-spacing: 0.5px; color: #64748b;
  border-top: 1px solid #e2e8f0;
}
table.results tr:last-child td { border-bottom: none; }
/* Ratio colors */
.ratio-fast2 { color: #16a34a; font-weight: 700; }
.ratio-fast1 { color: #65a30d; font-weight: 500; }
.ratio-neutral { color: inherit; }
.ratio-slow1 { color: #ea580c; font-weight: 500; }
.ratio-slow2 { color: #dc2626; font-weight: 700; }
/* No results */
.no-results {
  background: #fafaf9; border: 1px dashed #d1d5db; border-radius: 8px;
  padding: 16px 20px; margin-top: 8px;
}
.no-results p { color: #6b7280; font-size: 13px; margin-bottom: 10px; }
.no-results code {
  display: block; background: #1e293b; color: #a5f3fc; padding: 12px 16px;
  border-radius: 6px; font-size: 12px; font-family: monospace; line-height: 1.5;
}
"""


# ---------------------------------------------------------------------------
# HTML assembly
# ---------------------------------------------------------------------------

def generate_html(categories: dict, env_info: str = "") -> str:
    sidebar = _build_sidebar(categories)
    sections = "".join(
        _render_category(cat, categories[cat]) for cat in sorted(categories)
    )
    env_block = (
        f'<pre class="env-info">{_h(env_info)}</pre>' if env_info else ""
    )
    generated_at = datetime.now().strftime("%Y-%m-%d %H:%M")
    n_total = sum(len(v) for v in categories.values())

    return f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<title>Benchmark Suite — .NET 10</title>
<style>{CSS}</style>
</head>
<body>
<nav>
  <div class="nav-title">Benchmark Suite</div>
  {sidebar}
</nav>
<main>
  <header class="page-header">
    <h1>Benchmark Suite &mdash; .NET 10</h1>
    {env_block}
    <p class="meta">Generated {_h(generated_at)} &middot; {n_total} benchmark classes</p>
  </header>
  {sections}
</main>
</body>
</html>"""


# ---------------------------------------------------------------------------
# Entry point
# ---------------------------------------------------------------------------

def main() -> None:
    parser = argparse.ArgumentParser(
        description="Generate BENCHMARKS.html from benchmark sources and BenchmarkDotNet results."
    )
    parser.add_argument(
        "--output", type=Path, default=DEFAULT_OUTPUT,
        help="Output HTML path (default: BENCHMARKS.html at repo root)",
    )
    parser.add_argument(
        "--open", action="store_true",
        help="Open the report in the browser after generation",
    )
    args = parser.parse_args()

    if not SRC_DIR.exists():
        print(f"Error: source directory not found: {SRC_DIR}", file=sys.stderr)
        sys.exit(1)

    # Parse all benchmark source files
    cs_files = sorted(
        p for p in SRC_DIR.rglob("*.cs")
        if "/bin/" not in str(p) and "/obj/" not in str(p)
    )

    categories: dict[str, list] = {}
    for cs_file in cs_files:
        bm = parse_benchmark_file(cs_file)
        if bm is None:
            continue
        categories.setdefault(cs_file.parent.name, []).append(bm)

    # Attach result data; capture the first available env info for the page header
    env_info = ""
    for bms in categories.values():
        for bm in bms:
            fname = f"{bm['namespace']}.{bm['class_name']}-report-github.md"
            rpath = RESULTS_DIR / fname
            if RESULTS_DIR.exists() and rpath.exists():
                result = parse_result_file(rpath)
                bm["result"] = result
                if result and result["env_info"] and not env_info:
                    env_info = result["env_info"]
            else:
                bm["result"] = None

    # Write output
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(generate_html(categories, env_info), encoding="utf-8")

    n_with = sum(1 for bms in categories.values() for bm in bms if bm.get("result"))
    n_total = sum(len(v) for v in categories.values())
    print(f"Generated {args.output}")
    print(
        f"  {len(categories)} categories · {n_total} benchmark classes "
        f"({n_with} with results, {n_total - n_with} pending)"
    )

    if args.open:
        webbrowser.open(args.output.as_uri())


if __name__ == "__main__":
    main()
