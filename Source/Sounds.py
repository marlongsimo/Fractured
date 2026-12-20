import math,random,wave,struct
random.seed(72)
for name,length,base,noise,decay in [('step',.21,105,.48,22),('jump',.34,130,.72,13),('land',.3,76,.58,16),('shot',.46,146,.92,14),('reload',1.4,530,.9,35),('ping',.16,1010,.11,21),('crit',.22,1490,.08,18),('laser',.32,720,.09,14),('warn',.22,860,.03,14),('impact',.15,390,.92,31),('dash',.22,98,.86,13)]:
 with wave.open('Assets/Resources/Audio/'+name+'.wav','wb') as f:
  f.setparams((1,2,44100,0,'NONE','NONE'))
  filt=0
  for i in range(int(44100*length)):
   t=i/44100
   if name=='reload':t-=max(x for x in [0,.16,.82,1.08,1.14] if x<=t)
   a=.83 if name in ['shot','reload','impact'] else .18
   filt+=a*(random.uniform(-1,1)-filt)
   pitch=base*(1+(.75*math.exp(-t*12) if name in ['laser','shot','jump'] else 0))
   v=(math.sin(6.283185*pitch*t)*(1-noise)+filt*noise*1.6)*math.exp(-decay*t)*min(1,t*1200)
   f.writeframesraw(struct.pack('<h',int(math.tanh(v*1.55)*30000)))
