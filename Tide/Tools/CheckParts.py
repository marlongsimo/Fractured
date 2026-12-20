from pathlib import Path
import hashlib,sys
root=Path(__file__).resolve().parents[1]
errors=[]
for line in (root/'Inventory.sha256').read_text().splitlines():
 digest,name=line.split('  ',1)
 f=root/name
 if not f.is_file() or hashlib.sha256(f.read_bytes()).hexdigest()!=digest:errors.append(name)
if errors:raise RuntimeError('Missing or changed files: '+str(errors))
print('Crew, Surge and Orion files verified')
