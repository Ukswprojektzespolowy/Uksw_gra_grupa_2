import shutil
import subprocess
import sys
from pathlib import Path
from typing import List, Optional
import html
import re


def run(cmd: List[str], cwd: Optional[Path] = None) -> None:
    print(">", " ".join(str(c) for c in cmd))
    subprocess.run(cmd, cwd=str(cwd) if cwd else None, check=True)


def build_python_docs(py_file: Path, out_dir: Path, python_exe: str) -> None:
    out_dir.mkdir(parents=True, exist_ok=True)
    run([python_exe, "-m", "pip", "install", "--disable-pip-version-check", "pdoc"])
    run([python_exe, "-m", "pdoc", "-o", str(out_dir), str(py_file)])


def find_defaultdocumentation() -> Optional[str]:
    found = shutil.which("defaultdocumentation")
    if found:
        return found
    dotnet_tool = (
        Path.home()
        / ".dotnet"
        / "tools"
        / ("defaultdocumentation.exe" if sys.platform == "win32" else "defaultdocumentation")
    )
    if dotnet_tool.exists():
        return str(dotnet_tool)
    return None


def _clean_xml_doc(raw_comments: str) -> str:
    summaries = re.findall(r"///\s*<summary>(.*?)</summary>", raw_comments, re.DOTALL | re.IGNORECASE)
    if summaries:
        text = " ".join(summaries)
    else:
        lines = []
        for line in raw_comments.splitlines():
            stripped = re.sub(r"^\s*///\s?", "", line).strip()
            if stripped and not stripped.startswith("<"):
                lines.append(stripped)
        text = " ".join(lines)

    text = re.sub(r"<see\s+cref=\"([^\"]+)\"\s*/>", r"<code>\1</code>", text)
    text = re.sub(r"<paramref\s+name=\"([^\"]+)\"\s*/>", r"<code>\1</code>", text)
    text = re.sub(r"<c>(.*?)</c>", r"<code>\1</code>", text, flags=re.DOTALL)
    text = re.sub(r"<[^>]+>", "", text)
    return re.sub(r"\s+", " ", html.unescape(text)).strip()


def build_csharp_docs(unity_dir: Path, out_dir: Path) -> None:
    out_dir.mkdir(parents=True, exist_ok=True)
    assets_dir = unity_dir / "Assets"
    search_root = assets_dir if assets_dir.exists() else unity_dir

    ignored = {"Library", "Temp", "obj", "Packages", "Logs", ".git", ".vs"}
    pattern = re.compile(
        r"((?:[ \t]*///[^\r\n]*\r?\n)+)"
        r"(?:[ \t]*\[[^\r\n]*\]\s*\r?\n)*"
        r"[ \t]*(?:(?:public|private|protected|internal)\s+)?"
        r"(?:(?:static|virtual|override|abstract|sealed|partial|async|readonly|const|new|unsafe|extern)\s+)*"
        r"(?:"
        r"(?:class|struct|enum|interface|delegate)\s+(\w+)"
        r"|"
        r"([\w.<>\[\],\s]+?)\s+(\w+)\s*(?:<[^>]+>)?\s*(\(|\s*[;=:{])"
        r")",
        re.MULTILINE,
    )

    sections = []
    for cs_file in sorted(search_root.rglob("*.cs")):
        if any(part in ignored for part in cs_file.parts):
            continue
        content = cs_file.read_text(encoding="utf-8", errors="ignore")
        items = []
        seen = set()

        for m in pattern.finditer(content):
            summary = _clean_xml_doc(m.group(1))
            if not summary:
                continue
            if m.group(2):
                name = m.group(2)
            else:
                ftype = re.sub(r"\s+", " ", (m.group(3) or "")).strip()
                fname = m.group(4) + ("()" if (m.group(5) or "").startswith("(") else "")
                name = f"{ftype} {fname}".strip()

            key = (name, summary)
            if key in seen:
                continue
            seen.add(key)
            items.append(f"<li><strong>{html.escape(name)}</strong> — {summary}</li>")

        if items:
            rel = html.escape(str(cs_file.relative_to(search_root)))
            sections.append(f"<section><h2>{rel}</h2><ul>{''.join(items)}</ul></section>")

    body = "\n".join(sections) if sections else "<p>Brak komentarzy <code>/// &lt;summary&gt;</code> w plikach .cs.</p>"
    page = (
        "<!DOCTYPE html><html lang=\"pl\"><head><meta charset=\"utf-8\">"
        "<title>Dokumentacja C# — Media Run</title>"
        "<style>*{box-sizing:border-box}body{font-family:system-ui,sans-serif;max-width:960px;margin:2rem auto;padding:0 1rem;background:#0f172a;color:#e2e8f0;line-height:1.6}"
        "section{background:#1e293b;border:1px solid #334155;border-radius:8px;padding:1rem 1.25rem;margin-bottom:1rem}"
        "h2{margin:0 0 .5rem;font-size:1.05rem;color:#38bdf8;font-family:monospace}"
        "code{background:#0b1220;padding:.1rem .35rem;border-radius:4px}</style></head><body>"
        f"<h1>Dokumentacja C# — Media Run</h1>{body}</body></html>"
    )
    out_file = out_dir / "index.html"
    out_file.write_text(page, encoding="utf-8")
    print(f"Wygenerowano C#: {out_file}")


def main() -> None:
    script_dir = Path(__file__).resolve().parent
    docs_root = (script_dir / "docs").resolve()

    py_file = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else (script_dir / "cv_module.py").resolve()
    unity_dir = Path(sys.argv[2]).resolve() if len(sys.argv) > 2 else (script_dir / ".." / "Media Run").resolve()

    python_exe = sys.executable

    if py_file.exists():
        build_python_docs(py_file, docs_root / "py", python_exe)
    else:
        print(f"Pominieto Python — brak pliku: {py_file}")

    if unity_dir.exists():
        build_csharp_docs(unity_dir, docs_root / "cs")
    else:
        print(f"Pominieto C# — brak folderu: {unity_dir}")

    print(f"Gotowe. Wyniki w: {docs_root}")


if __name__ == "__main__":
    main()