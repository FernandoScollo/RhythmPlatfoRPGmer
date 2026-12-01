from pathlib import Path
import re
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

root = Path(__file__).resolve().parent
source = root / 'Manual tecnico Player y Enemigos.md'
doc = Document()
s = doc.sections[0]
s.page_width = Inches(8.5)
s.page_height = Inches(11)
s.top_margin = s.bottom_margin = Inches(.7)
s.left_margin = s.right_margin = Inches(.75)
s.header_distance = s.footer_distance = Inches(.3)
normal = doc.styles['Normal']
normal.font.name = 'Calibri'
normal.font.size = Pt(11)
normal.paragraph_format.space_after = Pt(7)
normal.paragraph_format.line_spacing = 1.05
for name, size in [('Title', 27), ('Heading 1', 20), ('Heading 2', 13)]:
    st = doc.styles[name]
    st.font.name = 'Calibri'
    st.font.size = Pt(size)
    st.font.color.rgb = RGBColor(0,0,0)
    st.paragraph_format.space_before = Pt(10 if name == 'Heading 2' else 0)
    st.paragraph_format.space_after = Pt(7)
    st.paragraph_format.keep_with_next = True
for name in ['List Bullet','List Number']:
    doc.styles[name].font.size = Pt(11)
    doc.styles[name].paragraph_format.space_after = Pt(5)
h = s.header.paragraphs[0]
h.text = 'MUSIC BELOW  /  REFERENCIA TÉCNICA'
h.style = 'Caption'
h.runs[0].font.color.rgb = RGBColor(70,70,70)
f = s.footer.paragraphs[0]
f.text = 'Player y Enemigos · 16 noviembre 2026'
f.add_run(' '*8+'Página ')
fld = OxmlElement('w:fldSimple'); fld.set(qn('w:instr'),'PAGE'); f._p.append(fld)
for r in f.runs: r.font.size = Pt(9)

def inline(p, text):
    for i, part in enumerate(text.split('`')):
        r = p.add_run(part)
        if i % 2:
            r.font.name = 'Consolas'
            r.font.size = Pt(9)

def table(rows):
    t=doc.add_table(rows=0, cols=len(rows[0])); t.style='Light Shading Accent 1'
    t.autofit=False
    for idx,row in enumerate(rows):
        cells=t.add_row().cells
        for c,txt in zip(cells,row):
            inline(c.paragraphs[0],txt)
            for r in c.paragraphs[0].runs:
                r.font.size=Pt(9.5); r.font.color.rgb=RGBColor(0,0,0)
                r.bold=idx==0
            c.paragraphs[0].paragraph_format.space_after=Pt(4)
            c.paragraphs[0].paragraph_format.space_before=Pt(4)
        trPr=t.rows[-1]._tr.get_or_add_trPr()
        no=OxmlElement('w:cantSplit'); trPr.append(no)
        if idx==0:
            rep=OxmlElement('w:tblHeader'); trPr.append(rep)
    doc.add_paragraph().paragraph_format.space_after=Pt(0)

pages=source.read_text(encoding='utf-8').split('<!-- page -->')
for page, text in enumerate(pages):
    if page: doc.add_page_break()
    lines=text.strip().splitlines(); i=0
    while i<len(lines):
        line=lines[i].strip()
        if not line: i+=1; continue
        if line.startswith('|'):
            rows=[]
            while i<len(lines) and lines[i].strip().startswith('|'):
                vals=[v.strip() for v in lines[i].strip().strip('|').split('|')]
                if not all(re.fullmatch(r'[-: ]+',v) for v in vals): rows.append(vals)
                i+=1
            table(rows); continue
        if line.startswith('# '):
            doc.add_paragraph(line[2:], 'Title' if page==0 else 'Heading 1')
        elif line.startswith('## '): doc.add_paragraph(line[3:], 'Heading 2')
        elif line.startswith('- '): inline(doc.add_paragraph(style='List Bullet'),line[2:])
        elif re.match(r'^\d+\. ',line): inline(doc.add_paragraph(style='List Number'),re.sub(r'^\d+\. ','',line))
        else: inline(doc.add_paragraph(),line)
        i+=1
doc.core_properties.title='Manual técnico de Player y Enemigos'
doc.core_properties.subject='Uso de clases y prefabs de Music Below'
doc.core_properties.author='Music Below'
out=root/'Manual tecnico Player y Enemigos.docx'
doc.save(out)
print(f'Created {out}; {len(pages)} chapters; {len(source.read_text(encoding="utf-8").split())} words')
