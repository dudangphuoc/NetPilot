"""Copilot file sandbox (C-28): a fixed set of file operations for the expert's plugins.

Every request carries its input files as base64 and returns output files as base64; nothing is kept between requests.
There is no endpoint that runs caller-supplied code.
"""
import base64, html, io, os, zipfile
from typing import Optional

import pandas as pd
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel, Field

MAX_TEXT = 200_000
MAX_UNZIP_FILES = 200
MAX_UNZIP_BYTES = 100 * 1024 * 1024
MAX_OUT = 25 * 1024 * 1024

app = FastAPI(title="copilot-sandbox", docs_url=None, redoc_url=None)


class InFile(BaseModel):
    name: str
    media_type: str = ""
    content: str  # base64


class OutFile(BaseModel):
    name: str
    media_type: str
    content: str


class Result(BaseModel):
    text: str = ""
    data: dict = Field(default_factory=dict)
    files: list[OutFile] = Field(default_factory=list)


def raw(f: InFile) -> bytes:
    return base64.b64decode(f.content)


def out(name: str, media_type: str, data: bytes) -> OutFile:
    if len(data) > MAX_OUT:
        raise HTTPException(413, f"{name} is larger than 25 MB")
    return OutFile(name=name, media_type=media_type, content=base64.b64encode(data).decode())


def ext(name: str) -> str:
    return os.path.splitext(name)[1].lower()


@app.get("/health")
def health():
    return {"ok": True}


# ---------- reading ----------

class ExtractReq(BaseModel):
    file: InFile
    max_chars: int = 50_000


@app.post("/ops/extract_text", response_model=Result)
def extract_text(req: ExtractReq):
    data, e = raw(req.file), ext(req.file.name)
    if e == ".pdf":
        from pypdf import PdfReader
        reader = PdfReader(io.BytesIO(data))
        text = "\n\n".join(f"--- page {i + 1} ---\n{p.extract_text() or ''}" for i, p in enumerate(reader.pages))
        meta = {"pages": len(reader.pages)}
    elif e == ".docx":
        import docx
        d = docx.Document(io.BytesIO(data))
        parts = [p.text for p in d.paragraphs]
        for t in d.tables:
            parts += [" | ".join(c.text for c in row.cells) for row in t.rows]
        text, meta = "\n".join(parts), {"paragraphs": len(d.paragraphs), "tables": len(d.tables)}
    elif e == ".pptx":
        from pptx import Presentation
        p = Presentation(io.BytesIO(data))
        slides = []
        for i, s in enumerate(p.slides):
            texts = [sh.text_frame.text for sh in s.shapes if sh.has_text_frame]
            slides.append(f"--- slide {i + 1} ---\n" + "\n".join(texts))
        text, meta = "\n\n".join(slides), {"slides": len(p.slides)}
    elif e in (".xlsx", ".xls", ".csv"):
        frames = read_tables(req.file)
        text = "\n\n".join(f"--- sheet {n} ({len(df)} rows) ---\n{df.head(200).to_csv(index=False)}" for n, df in frames.items())
        meta = {"sheets": {n: len(df) for n, df in frames.items()}}
    elif e in (".html", ".htm"):
        from bs4 import BeautifulSoup
        text, meta = BeautifulSoup(data, "html.parser").get_text("\n"), {}
    else:
        text, meta = data.decode("utf-8", errors="replace"), {}
    limit = max(1, min(req.max_chars, MAX_TEXT))
    meta.update({"chars": len(text), "truncated": len(text) > limit})
    return Result(text=text[:limit], data=meta)


def read_tables(f: InFile) -> dict:
    data = raw(f)
    if ext(f.name) == ".csv":
        return {"csv": pd.read_csv(io.BytesIO(data))}
    return pd.read_excel(io.BytesIO(data), sheet_name=None)


class TableReq(BaseModel):
    file: InFile
    sheet: Optional[str] = None
    rows: int = 20


@app.post("/ops/table_preview", response_model=Result)
def table_preview(req: TableReq):
    frames = read_tables(req.file)
    name = req.sheet if req.sheet in frames else next(iter(frames))
    df = frames[name]
    n = max(1, min(req.rows, 200))
    stats = df.describe(include="all").fillna("").astype(str).to_dict()
    return Result(text=df.head(n).to_csv(index=False),
                  data={"sheet": name, "sheets": list(frames), "rows": len(df), "columns": [str(c) for c in df.columns], "stats": stats})


# ---------- archives ----------

class UnzipReq(BaseModel):
    file: InFile


@app.post("/ops/unzip", response_model=Result)
def unzip(req: UnzipReq):
    files, total = [], 0
    with zipfile.ZipFile(io.BytesIO(raw(req.file))) as z:
        entries = [i for i in z.infolist() if not i.is_dir()]
        if len(entries) > MAX_UNZIP_FILES:
            raise HTTPException(413, f"archive has {len(entries)} files (max {MAX_UNZIP_FILES})")
        for info in entries:
            total += info.file_size
            if total > MAX_UNZIP_BYTES or info.file_size > MAX_OUT:
                raise HTTPException(413, "archive expands beyond the limit")
            name = os.path.normpath(info.filename).replace("\\", "/")
            if name.startswith("../") or name.startswith("/"):
                continue
            files.append(out(name.replace("/", "__"), "", z.read(info)))
    return Result(text=f"{len(files)} files extracted", data={"names": [f.name for f in files]}, files=files)


# ---------- creating ----------

class ReportReq(BaseModel):
    title: str
    markdown: str
    format: str = "docx"  # docx | pdf | xlsx | html | md
    tables: list[dict] = Field(default_factory=list)  # [{"name": str, "columns": [..], "rows": [[..]]}]
    images: list[InFile] = Field(default_factory=list)  # charts to embed (docx/pdf/html)


@app.post("/ops/report", response_model=Result)
def report(req: ReportReq):
    fmt = req.format.lower()
    base = safe_name(req.title) or "report"
    if fmt == "md":
        return Result(files=[out(base + ".md", "text/markdown", (f"# {req.title}\n\n" + req.markdown).encode())])
    if fmt == "html":
        return Result(files=[out(base + ".html", "text/html", html_doc(req).encode())])
    if fmt == "xlsx":
        return Result(files=[out(base + ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", xlsx_doc(req))])
    if fmt == "pdf":
        return Result(files=[out(base + ".pdf", "application/pdf", pdf_doc(req))])
    if fmt == "docx":
        return Result(files=[out(base + ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", docx_doc(req))])
    raise HTTPException(400, "format must be docx, pdf, xlsx, html or md")


def safe_name(s: str) -> str:
    keep = "".join(c if c.isalnum() or c in " -_." else "_" for c in s).strip()
    return keep[:80].replace(" ", "_")


def html_doc(req: ReportReq) -> str:
    import markdown as md
    body = md.markdown(req.markdown, extensions=["tables", "fenced_code"])
    for t in req.tables:
        body += f"<h2>{html.escape(str(t.get('name', '')))}</h2>" + pd.DataFrame(t.get("rows", []), columns=t.get("columns")).to_html(index=False)
    for img in req.images:
        body += f'<img alt="{html.escape(img.name)}" src="data:image/png;base64,{img.content}" style="max-width:100%">'
    return f"<!doctype html><meta charset=utf-8><title>{html.escape(req.title)}</title><body style='font-family:sans-serif;max-width:900px;margin:auto'><h1>{html.escape(req.title)}</h1>{body}</body>"


def xlsx_doc(req: ReportReq) -> bytes:
    buf = io.BytesIO()
    with pd.ExcelWriter(buf, engine="openpyxl") as w:
        for i, t in enumerate(req.tables or [{"name": "Report", "columns": ["text"], "rows": [[l] for l in req.markdown.splitlines()]}]):
            pd.DataFrame(t.get("rows", []), columns=t.get("columns")).to_excel(w, sheet_name=(t.get("name") or f"Sheet{i + 1}")[:31], index=False)
    return buf.getvalue()


def docx_doc(req: ReportReq) -> bytes:
    import docx
    from docx.shared import Inches
    d = docx.Document()
    d.add_heading(req.title, 0)
    for block in req.markdown.split("\n"):
        line = block.rstrip()
        if line.startswith("### "):
            d.add_heading(line[4:], 3)
        elif line.startswith("## "):
            d.add_heading(line[3:], 2)
        elif line.startswith("# "):
            d.add_heading(line[2:], 1)
        elif line.startswith(("- ", "* ")):
            d.add_paragraph(line[2:], style="List Bullet")
        elif line:
            d.add_paragraph(line)
    for t in req.tables:
        d.add_heading(t.get("name", ""), 2)
        cols = t.get("columns", [])
        table = d.add_table(rows=1, cols=len(cols))
        table.style = "Light Grid Accent 1"
        for i, c in enumerate(cols):
            table.rows[0].cells[i].text = str(c)
        for row in t.get("rows", []):
            cells = table.add_row().cells
            for i, v in enumerate(row[: len(cols)]):
                cells[i].text = "" if v is None else str(v)
    for img in req.images:
        d.add_picture(io.BytesIO(raw(img)), width=Inches(6))
    buf = io.BytesIO()
    d.save(buf)
    return buf.getvalue()


def pdf_doc(req: ReportReq) -> bytes:
    from reportlab.lib.pagesizes import A4
    from reportlab.lib.styles import getSampleStyleSheet
    from reportlab.pdfbase import pdfmetrics
    from reportlab.pdfbase.ttfonts import TTFont
    from reportlab.platypus import Image, Paragraph, SimpleDocTemplate, Spacer, Table
    from xml.sax.saxutils import escape
    pdfmetrics.registerFont(TTFont("DejaVu", "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"))
    styles = getSampleStyleSheet()
    for s in styles.byName.values():
        s.fontName = "DejaVu"
    story = [Paragraph(escape(req.title), styles["Title"])]
    for line in req.markdown.split("\n"):
        line = line.rstrip()
        style = styles["Heading2"] if line.startswith("#") else styles["BodyText"]
        if line:
            story.append(Paragraph(escape(line.lstrip("#- *")), style))
    for t in req.tables:
        story += [Spacer(1, 8), Paragraph(escape(t.get("name", "")), styles["Heading3"]),
                  Table([t.get("columns", [])] + [[("" if v is None else str(v)) for v in r] for r in t.get("rows", [])])]
    for img in req.images:
        story.append(Image(io.BytesIO(raw(img)), width=480, height=300, kind="proportional"))
    buf = io.BytesIO()
    SimpleDocTemplate(buf, pagesize=A4).build(story)
    return buf.getvalue()


class ChartReq(BaseModel):
    kind: str = "bar"  # bar | line | pie | scatter
    title: str = ""
    labels: list = Field(default_factory=list)
    series: dict[str, list[float]] = Field(default_factory=dict)
    x_label: str = ""
    y_label: str = ""


@app.post("/ops/chart", response_model=Result)
def chart(req: ChartReq):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    fig, ax = plt.subplots(figsize=(8, 4.5), dpi=120)
    if req.kind == "pie":
        first = next(iter(req.series.values()), [])
        ax.pie(first, labels=req.labels, autopct="%1.0f%%")
    else:
        x = list(range(len(req.labels)))
        width = 0.8 / max(1, len(req.series))
        for i, (name, values) in enumerate(req.series.items()):
            if req.kind == "line":
                ax.plot(req.labels, values, marker="o", label=name)
            elif req.kind == "scatter":
                ax.scatter(req.labels, values, label=name)
            else:
                ax.bar([v + i * width for v in x], values, width=width, label=name)
        if req.kind == "bar":
            ax.set_xticks([v + width * (len(req.series) - 1) / 2 for v in x], req.labels)
        ax.set_xlabel(req.x_label)
        ax.set_ylabel(req.y_label)
        if len(req.series) > 1:
            ax.legend()
    ax.set_title(req.title)
    fig.tight_layout()
    buf = io.BytesIO()
    fig.savefig(buf, format="png")
    plt.close(fig)
    return Result(files=[out((safe_name(req.title) or "chart") + ".png", "image/png", buf.getvalue())])


class ConvertReq(BaseModel):
    file: InFile
    to: str  # csv | xlsx


@app.post("/ops/convert", response_model=Result)
def convert(req: ConvertReq):
    frames = read_tables(req.file)
    base = os.path.splitext(req.file.name)[0]
    if req.to == "csv":
        return Result(files=[out(f"{base}__{n}.csv" if len(frames) > 1 else base + ".csv", "text/csv", df.to_csv(index=False).encode()) for n, df in frames.items()])
    if req.to == "xlsx":
        buf = io.BytesIO()
        with pd.ExcelWriter(buf, engine="openpyxl") as w:
            for n, df in frames.items():
                df.to_excel(w, sheet_name=str(n)[:31], index=False)
        return Result(files=[out(base + ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", buf.getvalue())])
    raise HTTPException(400, "to must be csv or xlsx")


# ---------- task report templates (C-57, W4) ----------

MAX_SECTIONS = 100
MAX_SECTION_HTML = 200_000
MAX_RENDER_HTML = 5 * 1024 * 1024

TABLE_FIELDS = {
    "key": ("mã", "mã task", "key", "id"),
    "title": ("tiêu đề", "tên", "title", "summary", "nội dung"),
    "status": ("trạng thái", "status"),
    "assignee": ("người nhận", "người thực hiện", "phụ trách", "assignee"),
    "priority": ("ưu tiên", "priority"),
    "due_at": ("hạn", "hạn chót", "due", "due date", "deadline"),
    "story_points": ("điểm", "story point", "story points", "sp"),
    "labels": ("nhãn", "labels"),
    "estimate_hours": ("ước lượng", "estimate", "giờ"),
}
SIGNATURE_WORDS = ("ký", "signature", "sign-off", "approval")


class SplitReq(BaseModel):
    file: InFile


@app.post("/ops/template_split", response_model=Result)
def template_split(req: SplitReq):
    """DOCX → sections: header, footer (python-docx text), then the body cut by mammoth's HTML at h1–h3 and tables.

    A table whose header row names task fields keeps its header row and turns its second row into
    {{#each tasks}}…{{/each}} with {{field}} cells; the caller shows that binding for the user to confirm.
    Page breaks are not kept (mammoth drops them).
    """
    if ext(req.file.name) != ".docx":
        raise HTTPException(400, "template must be a .docx file")
    import docx
    import mammoth
    data = raw(req.file)
    check_docx_archive(data)
    converted = mammoth.convert_to_html(io.BytesIO(data), convert_image=mammoth.images.data_uri)
    document = docx.Document(io.BytesIO(data))
    header = part_html(document.sections[0].header) if document.sections else ""
    footer = part_html(document.sections[0].footer) if document.sections else ""
    sections = [{"kind": "header", "title": "Header", "html": header}] if header else []
    sections += body_sections(converted.value)
    if footer:
        sections.append({"kind": "footer", "title": "Footer", "html": footer})
    if len(sections) > MAX_SECTIONS:
        raise HTTPException(413, f"template has {len(sections)} sections (max {MAX_SECTIONS})")
    for i, s in enumerate(sections):
        if len(s["html"]) > MAX_SECTION_HTML:
            raise HTTPException(413, f"section {i + 1} is larger than {MAX_SECTION_HTML} characters")
        s["key"] = f"s{i + 1}"
    warnings = [m.message for m in converted.messages][:20]
    return Result(text=f"{len(sections)} sections", data={"sections": sections, "warnings": warnings})


def check_docx_archive(data: bytes) -> None:
    try:
        with zipfile.ZipFile(io.BytesIO(data)) as z:
            entries = z.infolist()
    except zipfile.BadZipFile:
        raise HTTPException(400, "template is not a valid .docx archive")
    if len(entries) > MAX_UNZIP_FILES:
        raise HTTPException(400, f"template archive has {len(entries)} entries (max {MAX_UNZIP_FILES})")
    total = sum(i.file_size for i in entries)
    if total > MAX_UNZIP_BYTES:
        raise HTTPException(400, f"template expands to {total} bytes (max {MAX_UNZIP_BYTES})")


def part_html(part) -> str:
    lines = [p.text.strip() for p in part.paragraphs if p.text.strip()]
    return "".join(f"<p>{html.escape(line, quote=False)}</p>" for line in lines)


def body_sections(body: str) -> list:
    from bs4 import BeautifulSoup
    soup = BeautifulSoup(body, "html.parser")
    sections, current = [], None
    for el in soup.find_all(recursive=False):
        text = el.get_text(" ", strip=True)
        if el.name in ("h1", "h2", "h3"):
            current = {"kind": block_kind(text), "title": text[:200] or "Block", "html": str(el)}
            sections.append(current)
        elif el.name == "table":
            title = (current["title"] if current else "Table")[:190]
            sections.append({"kind": "table", "title": title + " (table)", "html": loop_table(el)})
            current = None
        else:
            if current is None:
                current = {"kind": "block", "title": text[:60] or "Block", "html": ""}
                sections.append(current)
            current["html"] += str(el)
    return sections


def block_kind(title: str) -> str:
    low = title.lower()
    return "signature" if any(w in low for w in SIGNATURE_WORDS) else "block"


def field_of(header: str):
    low = " ".join(header.lower().split())
    for field, names in TABLE_FIELDS.items():
        if low in names:
            return field
    return None


def loop_table(table) -> str:
    rows = table.find_all("tr")
    if len(rows) < 2:
        return str(table)
    heads = rows[0].find_all(["th", "td"], recursive=False)
    cells = rows[1].find_all(["th", "td"], recursive=False)
    fields = [field_of(h.get_text(" ", strip=True)) for h in heads]
    if not any(fields):
        return str(table)
    for cell, field in zip(cells, fields):
        if field:
            cell.clear()
            cell.append("{{" + field + "}}")
    return f"<table>{rows[0]}{{{{#each tasks}}}}{rows[1]}{{{{/each}}}}</table>"


class PdfReq(BaseModel):
    title: str = "report"
    html: str
    css: str = ""


BASE_CSS = ("@page { size: A4; margin: 20mm 15mm; } body { font-family: 'DejaVu Sans', sans-serif; font-size: 10.5pt; } "
            "table { border-collapse: collapse; width: 100%; } td, th { border: 1px solid #999; padding: 3pt 5pt; vertical-align: top; }")


@app.post("/ops/pdf_render", response_model=Result)
def pdf_render(req: PdfReq):
    """HTML + CSS → PDF. Only inline data: URIs resolve; http(s)/file URLs fail, so rendering never leaves the box."""
    if len(req.html) + len(req.css) > MAX_RENDER_HTML:
        raise HTTPException(413, "html is larger than 5 MB")
    from weasyprint import CSS, HTML
    from weasyprint.urls import URLFetcher
    fetcher = URLFetcher(timeout=1, allowed_protocols={"data"}, allow_redirects=False)
    sheets = [CSS(string=BASE_CSS, url_fetcher=fetcher), CSS(string=req.css or "/* */", url_fetcher=fetcher)]
    pdf = HTML(string=req.html, url_fetcher=fetcher, base_url=None).write_pdf(stylesheets=sheets)
    return Result(files=[out((safe_name(req.title) or "report") + ".pdf", "application/pdf", pdf)])


# ---------- report layout import (plan 13 D39 step 1) ----------

MAX_LAYOUT_FILE = 20 * 1024 * 1024
MAX_LAYOUT_ATTACHMENTS = 10
MAX_LAYOUT_ATTACHMENT = 5 * 1024 * 1024
MAX_LAYOUT_BLOCKS = 200
MAX_LAYOUT_TEXT = 4000
MAX_LAYOUT_ROWS = 50
IMAGE_TYPES = {".png": "image/png", ".jpg": "image/jpeg", ".jpeg": "image/jpeg", ".gif": "image/gif", ".webp": "image/webp"}
IMAGE_EXT = {v: k for k, v in IMAGE_TYPES.items()}


class LayoutExtractReq(BaseModel):
    file: InFile


class LayoutDraft:
    def __init__(self):
        self.blocks, self.files, self.warnings = [], [], []

    def add(self, kind: str, text: str, **extra):
        text = text.strip() if kind == "bullet_list" else " ".join(text.split())
        if not text:
            return
        block = {"type": kind, "text": text[:MAX_LAYOUT_TEXT]}
        block.update(extra)
        self.blocks.append(block)

    def table(self, rows):
        cleaned = [[" ".join(str(c).split())[:500] for c in r] for r in rows if any(str(c).strip() for c in r)]
        if cleaned:
            self.blocks.append({"type": "table", "rows": cleaned[:MAX_LAYOUT_ROWS]})

    def attach(self, name: str, media_type: str, data: bytes):
        if len(self.files) >= MAX_LAYOUT_ATTACHMENTS:
            self.warnings.append("attachment limit reached")
            return
        if len(data) > MAX_LAYOUT_ATTACHMENT:
            self.warnings.append(f"{name} is larger than 5 MB")
            return
        self.blocks.append({"type": "image", "attachment": len(self.files)})
        self.files.append(out(safe_name(name) or f"image{len(self.files) + 1}", media_type, data))


@app.post("/ops/layout_extract", response_model=Result)
def layout_extract(req: LayoutExtractReq):
    """Any report file → ordered blocks (heading, paragraph, bullet_list, table, image) plus embedded images as files."""
    data, e = raw(req.file), ext(req.file.name)
    if len(data) > MAX_LAYOUT_FILE:
        raise HTTPException(413, "file is larger than 20 MB")
    draft = LayoutDraft()
    if e == ".pdf":
        layout_pdf(data, draft)
    elif e == ".docx":
        check_docx_archive(data)
        layout_docx(data, draft)
    elif e == ".pptx":
        layout_pptx(data, draft)
    elif e in (".xlsx", ".xls", ".csv"):
        for name, df in read_tables(req.file).items():
            draft.add("heading", str(name), level=2)
            draft.table([[str(c) for c in df.columns]] + df.head(MAX_LAYOUT_ROWS).fillna("").astype(str).values.tolist())
    elif e in (".html", ".htm", ".md", ".markdown", ".txt"):
        text = data.decode("utf-8", errors="replace")
        if e not in (".html", ".htm"):
            import markdown
            text = markdown.markdown(text, extensions=["tables"])
        layout_html(text, draft)
    elif e in IMAGE_TYPES:
        draft.attach(req.file.name, IMAGE_TYPES[e], data)
    else:
        raise HTTPException(400, "unsupported file type")
    if len(draft.blocks) > MAX_LAYOUT_BLOCKS:
        draft.warnings.append(f"only the first {MAX_LAYOUT_BLOCKS} blocks are kept")
    blocks = draft.blocks[:MAX_LAYOUT_BLOCKS]
    return Result(text=f"{len(blocks)} blocks", data={"blocks": blocks, "warnings": draft.warnings[:20]}, files=draft.files)


def layout_pdf(data: bytes, draft: LayoutDraft):
    """Lines keep their font size; a size well above the median is a heading. Consecutive lines split into the same number of
    columns (gaps wider than ~1.5 characters) form a table."""
    from pypdf import PdfReader
    lines = []
    for page in PdfReader(io.BytesIO(data)).pages:
        rows = {}

        def visit(text, cm, tm, font, size):
            if text.strip():
                scale = abs(tm[3] * cm[3]) or 1
                y = round((tm[5] * cm[3] + cm[5]) / 2)
                rows.setdefault(y, []).append((tm[4] * cm[0] + cm[4], text.strip(), (size or 10) * scale))

        page.extract_text(visitor_text=visit)
        for y in sorted(rows, reverse=True):
            lines.append(pdf_cells(sorted(rows[y])))
    if not lines:
        return
    sizes = sorted(size for _, size in lines)
    body = sizes[len(sizes) // 2]
    table = []
    for cells, size in lines:
        if len(cells) >= 2 and (not table or len(table[-1]) == len(cells)):
            table.append(cells)
            continue
        pdf_flush(table, draft)
        text = " ".join(cells)
        if size >= body * 1.15 and len(text) <= 200:
            draft.add("heading", text, level=1 if size >= body * 1.6 else 2)
        else:
            draft.add("paragraph", text)
    pdf_flush(table, draft)


def pdf_cells(fragments):
    cells, end = [], None
    for x, text, size in fragments:
        if end is not None and x - end < size * 1.5:
            cells[-1] += " " + text
        else:
            cells.append(text)
        end = x + len(text) * size * 0.5
    return cells, max(f[2] for f in fragments)


def pdf_flush(table: list, draft: LayoutDraft):
    if len(table) >= 2:
        draft.table(table)
    elif table:
        draft.add("paragraph", " ".join(table[0]))
    table.clear()


def layout_docx(data: bytes, draft: LayoutDraft):
    import docx
    from docx.table import Table
    from docx.text.paragraph import Paragraph
    document = docx.Document(io.BytesIO(data))
    bullets = []
    for child in document.element.body.iterchildren():
        tag = child.tag.rsplit("}", 1)[-1]
        if tag == "tbl":
            docx_bullets(bullets, draft)
            draft.table([[c.text for c in row.cells] for row in Table(child, document).rows])
        elif tag == "p":
            docx_paragraph(Paragraph(child, document), bullets, draft)
            docx_images(child, document, draft)
    docx_bullets(bullets, draft)


def docx_paragraph(p, bullets: list, draft: LayoutDraft):
    style = (p.style.name if p.style is not None else "").lower()
    numbered = p._p.pPr is not None and p._p.pPr.numPr is not None
    if numbered or "list" in style:
        bullets.append(p.text)
        return
    docx_bullets(bullets, draft)
    if style.startswith("heading") or style == "title":
        digits = "".join(ch for ch in style if ch.isdigit())
        draft.add("heading", p.text, level=max(1, min(4, int(digits))) if digits else 1)
    else:
        draft.add("paragraph", p.text)


def docx_images(element, document, draft: LayoutDraft):
    for blip in element.iter("{http://schemas.openxmlformats.org/drawingml/2006/main}blip"):
        rid = blip.get("{http://schemas.openxmlformats.org/officeDocument/2006/relationships}embed")
        part = document.part.related_parts.get(rid) if rid else None
        if part is not None and part.content_type.startswith("image/"):
            draft.attach(os.path.basename(str(part.partname)), part.content_type, part.blob)


def docx_bullets(bullets: list, draft: LayoutDraft):
    if bullets:
        draft.add("bullet_list", "\n".join(b.strip() for b in bullets if b.strip()))
        bullets.clear()


def layout_pptx(data: bytes, draft: LayoutDraft):
    from pptx import Presentation
    for i, slide in enumerate(Presentation(io.BytesIO(data)).slides):
        title = slide.shapes.title
        draft.add("heading", title.text_frame.text if title is not None and title.has_text_frame else "", level=2)
        if title is None:
            draft.add("heading", f"Slide {i + 1}", level=2)
        points = []
        for shape in slide.shapes:
            if shape.has_text_frame and (title is None or shape.shape_id != title.shape_id):
                points += [p.text for p in shape.text_frame.paragraphs if p.text.strip()]
        draft.add("bullet_list", "\n".join(points))


def layout_html(text: str, draft: LayoutDraft):
    from bs4 import BeautifulSoup
    soup = BeautifulSoup(text, "html.parser")
    for el in soup.find_all(["h1", "h2", "h3", "h4", "h5", "h6", "p", "ul", "ol", "table", "img"]):
        if el.name != "img" and el.find_parent(["ul", "ol", "table"]) is not None:
            continue
        if el.name[0] == "h" and el.name[1:].isdigit():
            draft.add("heading", el.get_text(" ", strip=True), level=min(4, int(el.name[1:])))
        elif el.name == "p":
            draft.add("paragraph", el.get_text(" ", strip=True))
        elif el.name in ("ul", "ol"):
            draft.add("bullet_list", "\n".join(li.get_text(" ", strip=True) for li in el.find_all("li")))
        elif el.name == "table":
            draft.table([[c.get_text(" ", strip=True) for c in tr.find_all(["th", "td"])] for tr in el.find_all("tr")])
        else:
            src = el.get("src") or ""
            if src.startswith("data:image/") and ";base64," in src:
                media, payload = src[5:].split(";base64,", 1)
                draft.attach("image" + IMAGE_EXT.get(media, ".png"), media, base64.b64decode(payload))
