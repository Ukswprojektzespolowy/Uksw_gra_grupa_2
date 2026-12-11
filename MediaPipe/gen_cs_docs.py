import re
import sys
from pathlib import Path

folder = Path(sys.argv[1])
out_lines = ["# Dokumentacja C#\n"]

for cs_file in sorted(folder.rglob("*.cs")):
    text = cs_file.read_text(encoding="utf-8", errors="ignore")
    matches = re.findall(r"((?:\s*///.*\n)+)\s*(?:public|private|protected|internal)?\s*(?:static\s+)?(?:partial\s+)?(?:class|struct|enum|void|int|float|bool|string|Task\S*|\S+)\s+(\w+)", text)
    if not matches:
        continue
    out_lines.append(f"## `{cs_file.name}`\n")
    for comments, symbol in matches:
        summary = " ".join(re.findall(r"///\s*<summary>(.*?)</summary>", comments, re.S))
        if not summary:
            summary = " ".join(line.strip().lstrip("/").strip() for line in comments.splitlines() if "<" not in line and ">" not in line)
        summary = re.sub(r"<[^>]+>", "", summary)
        summary = re.sub(r"\s+", " ", summary).strip()
        out_lines.append(f"- **`{symbol}`**: {summary}\n")

Path("docs_cs.md").write_text("\n".join(out_lines), encoding="utf-8")