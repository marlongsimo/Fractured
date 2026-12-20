"""From the repository root, render.py first, then run with Pillow, numpy, ffmpeg."""
import os,subprocess,wave,tempfile
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageFont
from pathlib import Path
src=Path(os.environ.get('FRAMES','/tmp/nh9'))
rows=Path('Source/Trace9.txt').read_text().splitlines()
fonts={n:ImageFont.truetype('DejaVuSans-Bold.ttf',n) for n in range(9,29)}
mint='#62ffe2';gold='#ffbc52';red='#ff725e';white='white';dark=(6,19,32,231)
lead=14; total=lead+len(rows)+13
tmp=tempfile.TemporaryDirectory()
out=Path(tmp.name)
for f in range(total):
 i=min(len(rows)-1,max(0,f-lead))
 r=rows[i].split()
 im=Image.open(src/('%03d.png'%i)).convert('RGB').filter(ImageFilter.MedianFilter(3))
 buy=f<lead;win=r[1]=='Result'
 if buy or win:im=im.filter(ImageFilter.GaussianBlur(4))
 d=ImageDraw.Draw(im,'RGBA')
 def text(x,y,label,size=12,color=white):
  d.text((x,y),label,font=fonts[size],fill=color,anchor='mm')
 def panel(x,y,w,h,c=dark):
  d.polygon([(x+7,y),(x+w,y),(x+w-7,y+h),(x,y+h)],c)
 panel(14,14,165,26);text(96,27,'NEO HARBOR   /   09',12,mint)
 panel(231,14,210,26);text(336,27,'1    /    RUNDE  1    /    0' if win else '0    /    RUNDE  1    /    0',12)
 live=[int(r[7+j*4])>0 for j in range(6)]
 panel(499,14,160,26);text(579,27,'TEAM   %d     /     %d   ROT'%(sum(live[:3]),sum(live[3:])),11,mint)
 if buy:
  panel(162,65,348,250)
  text(336,92,'CORE BREAK    /    3v3',18,mint)
  text(336,120,'KAUFPHASE      1.800 CR',12)
  for n,s in enumerate(['1      SPARK          0 CR','2      RIFT          900 CR','3      VESPER 72      1.500 CR']):
   selected=n==(0 if f<4 else 2)
   if selected:panel(203,140+n*35,266,31,(22,87,92,245))
   text(336,155+n*35,s,14,mint if selected else white)
  text(336,279,'ANGRIFF    /    ZIEL A',14,gold)
 elif win:
  panel(142,129,388,122)
  text(336,163,'RUNDENSIEG',27,mint)
  text(336,197,'Verteidigung ausgeschaltet',14)
  text(336,225,'1   –   0',16,gold)
 else:
  panel(14,331,130,32);text(79,347,'VEX    '+r[7]+' LP',13,mint)
  panel(487,331,172,32);text(573,347,'VESPER 72    %02d / 24'%(24-max(0,(i*3-156)//4+1)),12)
  if i<30 or i>50:
   for a,b in [(0,1),(1,0),(0,-1),(-1,0)]:
    d.line((336+a*6,189+b*6,336+a*12,189+b*12),white,2)
   d.ellipse((334,187,338,191),mint)
  if i<30:
   panel(245,327,182,32);text(336,343,'ANGRIFF   /   ZIEL A',13,gold)
  elif i<50:
   panel(205,307,262,52);text(336,326,'G   /   KERN PLATZIEREN',13,gold)
   d.rectangle((224,342,448,347),'#36485a')
   d.rectangle((224,342,224+min(224,float(r[4])*112),347),gold)
  else:
   panel(224,318,224,43);text(336,333,'KERN A AKTIV    %d s'%(30-(i-50)//10),13,gold)
   text(336,349,'Entschärfung verhindern',10)
 im.save(out/('%03d.png'%f),compress_level=1)
buf=np.zeros((4410*total,2))
def sound(name,t,vol,pan=0):
 with wave.open('Assets/Resources/Audio/'+name+'.wav','rb') as clip:
  v=np.frombuffer(clip.readframes(clip.getnframes()),dtype='<i2').astype(float)/32768
 n=int((lead/10+t)*44100);l=min(len(v),len(buf)-n)
 buf[n:n+l]+=v[:l,None]*vol*np.array([1-pan,1+pan])
sound('ping',-1,.5)
for t in [.27,.56,.85,1.3,1.7,2.1,2.5,2.87]:sound('step',t,.75 if t<1 else .36)
for t in [1.73,2.08,2.38,3.2,3.45,3.94,4.52,4.83,5.1,5.5,6.3]:sound('laser',t,.33,.32 if t<4 else -.25)
for t in [3,3.5,4,4.5,5,6,7]:sound('warn',t,.31)
for t in range(156,216,4):
 sound('shot',t/30,.81);sound('ping',t/30+.035,.33)
sound('crit',7.23,.7)
with wave.open(str(out/'mix.wav'),'wb') as wav:
 wav.setparams((2,2,44100,0,'NONE','NONE'))
 wav.writeframes((np.tanh(buf)*30800).astype('<i2').tobytes())
ff=['ffmpeg','-y','-loglevel','error','-framerate','10','-i',str(out/'%03d.png')]
subprocess.run(ff+['-filter_complex','split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=bayer:bayer_scale=4','-loop','0','Media/CoreBreak-0.9.gif'],check=True)
subprocess.run(ff+['-i',str(out/'mix.wav'),'-c:v','libx264','-pix_fmt','yuv420p','-crf','17','-movflags','+faststart','-c:a','aac','Media/CoreBreak-0.9.mp4'],check=True)
