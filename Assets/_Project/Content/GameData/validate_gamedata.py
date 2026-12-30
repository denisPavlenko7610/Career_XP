"""Structural checks for Career XP CSV seed data (Python 3, no dependencies)."""
from pathlib import Path
from collections import Counter
import csv
import re
import sys

ROOT = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else Path(__file__).resolve().parent
LANGS = ['en','uk','ru','es','pt-BR','de','fr','pl','tr','ja','ko','zh-Hans','it']
FK = {'requiredCourseId','prerequisiteCourseId','requiredRankId','requiredSoftwareId','prerequisiteId','presetId','equipmentId','regionId','skillId','trainingId','professionId','providerId','actionId','rewardResourceId','scenarioId','resourceId','newsTemplateId','prerequisiteTechnologyId','unlockSkillId','requiredSkillId','nextEraId','eraId','fixedEraId','initialProfessionId','initialEngagementId'}

def read(path):
    with (ROOT/path).open(encoding='utf-8', newline='') as f:
        reader=csv.DictReader(f, strict=True)
        header=reader.fieldnames
        assert header and len(header)==len(set(header)), path
        rows=list(reader)
        assert all(None not in r and all(v is not None for v in r.values()) for r in rows), path
        return header,rows

_, manifest=read('CatalogManifest.csv')
paths={x['path'] for x in manifest}
assert len(paths)==len(manifest)
assert paths=={p.relative_to(ROOT).as_posix() for p in ROOT.rglob('*.csv') if p.name!='CatalogManifest.csv'}
tables={}
for row in manifest:
    h,rs=read(row['path']); assert len(rs)==int(row['rowCount']), row
    tables[row['path']]=(h,rs)
h,strings=tables['Localization/Strings.csv']; assert h==['key']+LANGS
_,languages=tables['Localization/Languages.csv']; assert [r['id'] for r in languages]==LANGS
keys={r['key'] for r in strings}; assert len(keys)==len(strings) and '' not in keys
for r in strings:
    p=Counter(re.findall(r'\{[A-Za-z0-9_]+\}',r['en']))
    for lang in LANGS:
        assert r[lang].strip(), (r['key'],lang,'empty')
        assert p==Counter(re.findall(r'\{[A-Za-z0-9_]+\}',r[lang])), (r['key'],lang,'placeholder mismatch')
ids={}
for path,(h,rs) in tables.items():
    for row in rs:
        if 'id' in h and path not in ('Localization/Languages.csv','Settings/Modes.csv'):
            assert row['id'] and row['id'] not in ids,(path,row['id'],'duplicate id')
            ids[row['id']]=path
for path,(h,rs) in tables.items():
    for row in rs:
        for col,v in row.items():
            if col.endswith('Key'): assert v in keys,(path,col,v,'missing localization')
            if col in FK and v: assert v in ids,(path,col,v,'missing reference')
_,eras=tables['Catalogs/Eras.csv']
prof=sum(len(rs) for path,(h,rs) in tables.items() if path.endswith('/Professions.csv'))
print(f'OK: {len(tables)+1} CSV files, {len(keys)} localization keys, {len(LANGS)} languages, {len(keys)*len(LANGS)} populated localized cells, {len(eras)} eras, {prof} professions.')
