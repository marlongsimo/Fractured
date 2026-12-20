"""Generate a standalone test entry point from the same three JSON files Unity loads."""
import json, sys
from pathlib import Path
def literal(v):
    if isinstance(v,list):
        typ='string' if isinstance(v[0],str) else 'float'
        return 'new '+typ+'[]{'+','.join(map(literal,v))+'}'
    if isinstance(v,str):return json.dumps(v)
    return str(v)+('f' if isinstance(v,float) else '')
print('class Runner { static void Main() {')
for name in ['Spark','Rift','Vesper72']:
    data=json.loads(Path('Assets/Resources/Weapons/'+name+'.json').read_text())
    print('var '+name+'=new WeaponProfile{'+','.join(k+'='+literal(v) for k,v in data.items())+'};')
target = "CheckHeroes" if "--heroes" in sys.argv else "CheckHud" if "--hud" in sys.argv else "CheckWeapons"
print(target + '.Run(Spark,Rift,Vesper72);}}')
