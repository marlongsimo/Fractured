import json
a=json.load(open('Tools/Tide.json'))['items']
routes=json.load(open('QA/routes.json'))
svg=['<svg xmlns="http://www.w3.org/2000/svg" width="1450" height="1360" viewBox="0 0 1450 1360"><rect width="1450" height="1360" fill="#091827"/><g font-family="DejaVu Sans" fill="#f3f8fc">']
add=svg.append
def text(x,y,s,size=22,c='#edf5fc',w=400,anchor='start'):
 add(f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-weight="{w}" font-size="{size}" fill="{c}">{s}</text>')
def rect(x,y,w,h,c,rad=3,stroke='none'):
 add(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rad}" fill="{c}" stroke="{stroke}"/>')
teal='#42ece3';amber='#ffad45';violet='#caafff';lite='#99b8cb';red='#ff646f'
def xy(x,z):return 485+11*x,708-11*z
def disk(x,y,r,c,st,sw=2):add(f'<circle cx="{x}" cy="{y}" r="{r}" fill="{c}" stroke="{st}" stroke-width="{sw}"/>')
text(85,55,'F R A C T U R E D     /     C O R E   B R E A K     •     5 V 5',17,teal,700)
text(80,121,'NEO HARBOR',60,'white',700);text(555,118,'TIDE    /    UE 5.6',29,lite,700)
rect(89,158,792,1100,'#1b3347',3)
for i in range(-35,36,5):rect(xy(i,0)[0],158,1,1100,'#243f55')
for i in range(-50,51,5):rect(89,xy(0,i)[1],792,1,'#243f55')
for z in [27,-27]:
 y=xy(0,z)[1]
 add(f'<path d="M 257 {y} H 713" stroke="#7996ae" stroke-width="2.8" stroke-dasharray="6 6"/>')
for o in sorted(a,key=lambda o:o['k'] in ('Panel','Glass','Door','Crate','Barrier','Cargo','Rail','Lamp','Pipe','Fuse','Switch','Gate')):
 k=o['k'];m=o['m'];x,y=xy(o['x'],o['z']);w=max(o['w']*11,8 if k in ('Glass','Panel','Door','Gate') else 5);h=max(o['d']*11,8 if k in ('Glass','Panel','Door','Gate') else 5)
 if k in ['Art','Sign'] or m=='Hidden' and k!='Spawn':continue
 if k=='Spawn':disk(x,y,6,teal if o['z']<0 else red,'none');continue
 if k=='Site':
  c=teal if o['zone']=='A' else amber
  disk(x,y,38,'#0c2534',c,4);continue
 if k=='Switch':disk(x,y,8,'#0c1a28','#fff',3);continue
 c={'Up':'#4b79a0','Down':'#4b79a0','Glass':'#92d7ff','Door':red,'Panel':red,'Barrier':'#eb7b78','Crate':'#eb7b78','Gate':violet,'Crane':violet,'Bridge':violet}.get(k,'#849faf' if o['h']>1.3 else '#466076')
 if m.startswith('Container'):c='#54778d'
 if k in ('Cargo','Rail','Lamp','Pipe','Fuse'):c='#fe8182'
 if k=='Bollard':c=violet
 if o['id'] in ['Bridge','Crane','Gate','West','East']:add(f'<g id="{o["id"]}">')
 if k in ('Glass','Panel','Door','Crate','Barrier','Cargo','Rail','Lamp','Pipe','Fuse'):add(f'<g class="frag"><title>{o["id"]} · {k}</title>')
 if m=='Navy' and o['h'] in [2,4] and o['d'] in [8,22]:c='#4b79a0'
 rect(x-w/2,y-h/2,w,h,c,1.8,'#0f2335')
 if k in ('Up','Down'):
  t=1 if k=='Up' else -1
  for i in [-1,0,1]:
   yy=y+i*15
   add(f'<path d="M{x-10} {yy+5*t} l10 {-8*t} l10 {8*t}" stroke="#bce3f6" stroke-width="2" fill="none"/>')
 if k in ('Glass','Panel','Door','Crate','Barrier','Cargo','Rail','Lamp','Pipe','Fuse','Crane','Gate','Bridge','Bollard'):add('</g>')
add('<g id="paths">')
for path,col in zip(routes,[teal,'#ffffff',amber]):
 coords=' '.join('%.2f,%.2f'%xy(*p) for p in path)
 add(f'<polyline points="{coords}" stroke="{col}" stroke-linejoin="round" stroke-width="4" fill="none" stroke-dasharray="7 5"/>')
add('</g>')
for i,j,t,c in [(-24,14,'A',teal),(24,14,'B',amber)]:
 x,y=xy(i,j);disk(x,y,23,'#0c2534','none');text(x,y+11,t,31,c,700,'middle')
for i,j,t in [(-28,4,1),(0,0,2),(28.5,2,3)]:
 x,y=xy(i,j);disk(x,y,15,'#201935',violet);text(x,y+6,t,17,'white',700,'middle')
for z,t,c in [(48,'VERTEIDIGUNG',red),(-49,'ANGRIFF',teal)]:text(485,xy(0,z)[1]+5,t,14,c,700,'middle')
text(85,1310,'72 × 100 m   /   Raster 5 m   /   111 angreifbare Teile',21,lite)
text(946,175,'DREI ROUTEN',25,'white',700)
for i,(t,l,sub,c) in enumerate([('A    Frachtterminal','76 m','Kai, Kran und Keramikwand',teal),('M   Transitsteg','55 m','Unterführung und Hochweg','#fff'),('B    Kühlstation','77 m','Schleuse und Technikgänge',amber)]):
 y=225+i*85;text(946,y,t,23,c,700);text(1372,y,l,22,c,700,'end');text(946,y+30,sub,19,lite)
text(946,478,'Ab dem mittleren Angreiferstart',18,lite);text(946,505,'bis zum Ring bzw. zur Kartenmitte.',18,lite)
rect(946,540,426,2,'#304b60')
text(946,596,'ANLAGEN',25,'white',700)
for i,(t,sub) in enumerate([('Kran','Container fährt 7 m nach Osten.'),('Magnetbrücke','Hebt den Querweg um 5 m an.'),('Schleuse','Öffnet den Ostzugang zu B.')]):
 y=648+i*83;disk(963,y-7,16,'#201935',violet);text(963,y-1,i+1,17,'white',700,'middle');text(997,y,t,22,violet,700);text(997,y+29,sub,18,lite)
rect(946,893,426,2,'#304b60');text(946,946,'LEGENDE',25,'white',700)
for i,(t,c) in enumerate([('Feste Architektur','#849faf'),('Deckung und Fracht','#54778d'),('Rampen und Decks +2 / +4 m','#4b79a0'),('Zerstörbares Bauteil',red),('Glas','#92d7ff'),('Anlage oder Hubdeckung',violet),('Schalter','white')]):
 y=995+i*43
 if c=='white':disk(960,y-6,9,'none','white',3)
 else:rect(946,y-18,27,19,c)
 text(998,y,t,19)
add('</g></svg>');s=''.join(svg)
open('Preview/Tide.svg','w').write(s)
open('Preview/Tide.html','w').write('''<!doctype html><meta charset=utf-8><meta name=viewport content="width=device-width, initial-scale=1"><title>Tide • Taktikplan</title><style>body{margin:0;background:#091827;color:white;font:16px system-ui;text-align:center}nav{background:#10263b;padding:.6em;position:sticky;top:0}button{background:#1b3347;color:white;border:1px solid #6394af;padding:10px;border-radius:6px;margin:3px;cursor:pointer}button[aria-pressed=true]{color:#091827;background:#42ece3}svg{width:100%;height:auto;max-width:1180px}.frag{cursor:pointer;pointer-events:all}#Crane{transition:transform 1s}#Bridge,#Gate,#paths{transition:opacity .4s}</style><nav>'''+''.join(f'<button data-k="{key}" aria-pressed="false">{label}</button>' for key,label in [('Crane','Kran verschieben'),('Bridge','Brücke anheben'),('Gate','Tor öffnen'),('West','West'),('East','Ost'),('paths','Routen'),('frag','Alle Brüche'),('reset','Reset')])+'''<div style="font-size:13px;color:#99b8cb">West / Ost blenden die Hubdeckungen aus. · Rote und hellblaue Teile antippen, um sie zu entfernen. Routen zeigen die Grundstellung.</div></nav>'''+s+'''<script>document.querySelectorAll('.frag').forEach(e=>e.onclick=()=>e.style.opacity=e.style.opacity=='0.1'?1:.1);document.querySelectorAll('button').forEach(b=>b.onclick=()=>{let k=b.dataset.k,on=b.getAttribute('aria-pressed')!='true';b.setAttribute('aria-pressed',on);let el=document.getElementById(k);if(k=='reset')location.reload();else if(k=='frag')document.querySelectorAll('.frag').forEach(e=>e.style.opacity=on?.1:1);else if(k=='Crane')el.style.transform=on?'translateX(77px)':'none';else el.style.opacity=on?.1:1})</script>''')
