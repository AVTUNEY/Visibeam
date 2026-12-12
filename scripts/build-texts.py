import html
import pathlib

resources = pathlib.Path(__file__).resolve().parent.parent / 'src/Visibeam.Web/Resources'
rows = [
    line.split('|')
    for file in sorted((resources / 'Texts').glob('*.txt'))
    for line in file.read_text(encoding='utf-8').splitlines()
    if line.strip()
]
broken = [row for row in rows if len(row) != 3]
keys = [row[0] for row in rows]
twice = sorted({key for key in keys if keys.count(key) > 1})
if broken or twice:
    raise SystemExit(f'Broken lines: {broken}. Used twice: {twice}')

header = '''<?xml version="1.0" encoding="utf-8"?>
<root>
  <resheader name="resmimetype"><value>text/microsoft-resx</value></resheader>
  <resheader name="version"><value>2.0</value></resheader>
  <resheader name="reader"><value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
  <resheader name="writer"><value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>
'''
for column, name in ((1, 'Text.resx'), (2, 'Text.ka.resx')):
    items = ''.join(
        f'  <data name="{row[0]}" xml:space="preserve"><value>{html.escape(row[column], quote=False)}</value></data>\n' for row in sorted(rows)
    )
    (resources / name).write_text(header + items + '</root>\n', encoding='utf-8')
print(len(rows), 'texts')
