"""Parse C++ syntax without the UHT reflection macros. Does not substitute for UnrealBuildTool."""
from pathlib import Path
import re
import tree_sitter as ts
import tree_sitter_cpp as cpp

parser=ts.Parser(ts.Language(cpp.language()))
src=Path(__file__).resolve().parents[1]/'Source/Tide'
errors=[]
files=sorted([*src.glob('*.cpp'),*src.glob('*.h')])
for f in files:
    text=f.read_text()
    for part in src.glob('*.inl'):
        text=text.replace('#include "'+part.name+'"',part.read_text())
    text=re.sub(r'(UFUNCTION|UPROPERTY|USTRUCT|UCLASS|GENERATED_BODY)\([^)]*\)|TIDE_API','',text)
    stack=[parser.parse(text.encode()).root_node]
    while stack:
        node=stack.pop()
        if node.is_error or node.is_missing:
            errors.append((f.name,node.start_point,node.text[:75]))
        stack.extend(node.children)
if errors:
    raise SystemExit(str(errors[:12]))
print(len(files),'C++ headers and translation units parsed')
