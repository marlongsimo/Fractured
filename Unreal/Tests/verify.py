"""Portable integrity check for Unreal's runtime geometry and animation cache."""
from pathlib import Path
from array import array
import csv
import math
import struct
import sys

root = Path(__file__).resolve().parents[1] / 'Content/Baked'
assert sys.byteorder == 'little'
files = list(root.rglob('*.fhm'))
assert len(files) == 17, files
for path in files:
    data = path.read_bytes()
    magic, n, count, frames = struct.unpack_from('<4sIII', data)
    assert magic == b'FHM1' and 3 <= n <= 1000000 and count % 3 == 0, path
    assert len(data) == 16 + 4*count + 3*n + frames*12*n, path
    expected = 68 if path.stem == 'Vex' else 69 if path.stem.startswith(('Arms','Cuff_', 'WristLight_')) else 1
    assert frames == expected, (path, frames)
    idx = array('I', data[16:16+count*4])
    assert max(idx) < n, path
    xyz = array('f', data[16+4*count+3*n:])
    assert all(map(math.isfinite, xyz)), path
    if path.stem == 'World':
        # Intersect a horizontal ray down the starting lane at chest height.
        blockers = []
        for i in range(0, count, 3):
            a,b,c = (xyz[k*3:k*3+3] for k in idx[i:i+3])
            if min(a[1],b[1],c[1]) > 0 or max(a[1],b[1],c[1]) < 0:
                continue
            u,v = ([p-q for p,q in zip(point,a)] for point in (b,c))
            det = u[1]*v[2]-u[2]*v[1]
            if abs(det) < 1e-6:
                continue
            s = (-a[1]*v[2]-(130-a[2])*v[1])/det
            t = ((130-a[2])*u[1]+a[1]*u[2])/det
            if min(s,t,1-s-t) >= 0:
                x = a[0]+s*u[0]+t*v[0]
                if -900 < x < 140:
                    blockers.append(x)
        assert not blockers, blockers[:20]
for name,rows,cols in [('Arms/Sockets',69,14),('Enemy/Poses',68,99)]:
    with (root/(name+'.csv')).open() as f:
        data = list(csv.reader(f))
    assert len(data) == rows and all(len(r) == cols and all(map(math.isfinite,map(float,r))) for r in data), name
audio = list(root.glob('Audio/*.pcm'))
assert len(audio) == 10
for path in audio:
    data = path.read_bytes()
    assert len(data)>4 and len(data)%2==0 and 8000<=struct.unpack_from('<I',data)[0]<=96000, path
print('17 meshes, spawn sightline, 137 pose rows and 10 audio clips OK')
