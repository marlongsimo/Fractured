import math,wave,struct
for name,length,hz,rate in [('hit',.16,1350,-2200),('break',.45,920,-1530),('equip',.4,330,1270)]:
 with wave.open('Assets/Resources/Audio/shield_'+name+'.wav','wb') as f:
  f.setparams((1,2,44100,0,'NONE','NONE'))
  for i in range(int(length*44100)):
   t=i/44100
   a=math.tau*(hz*t+rate*t*t/2)
   v=(math.sin(a)+.32*math.sin(1.51*a))*min(1,180*t)*(1-t/length)**2
   f.writeframesraw(struct.pack('<h',int(v*18400)))
