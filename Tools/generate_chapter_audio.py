"""Original layered shoe/door/room PCM for the offline chapter. No third-party audio."""
from pathlib import Path
import math, random, struct, wave
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Assets/SecondPerson/Common/Audio'
OUT.mkdir(parents=True,exist_ok=True)
RATE=24000

def write(name,duration,kind):
    rng=random.Random(204173+len(name)); samples=[]; low=0.0
    for i in range(int(duration*RATE)):
        t=i/RATE; noise=rng.uniform(-1,1); low=.97*low+.03*noise
        if kind=='shoe':
            heel=math.sin(2*math.pi*72*t)*math.exp(-28*t)*.19
            sole=noise*.10*math.exp(-((t-.075)/.035)**2)
            brush=low*.18*math.exp(-((t-.15)/.06)**2)
            v=heel+sole+brush
        elif kind=='wood':
            heel=(math.sin(2*math.pi*105*t)*.13+math.sin(2*math.pi*245*t)*.045)*math.exp(-23*t)
            v=heel+noise*.07*math.exp(-((t-.07)/.03)**2)
        elif kind=='vent':
            v=low*.15+.009*math.sin(2*math.pi*55*t)+.003*math.sin(2*math.pi*110*t)
        else:
            v=.075*math.sin(2*math.pi*(150+90*t)*t)*math.exp(-2*t)+low*.12
        edge=min(1,t/.006,(duration-t)/.016)
        samples.append(max(-.9,min(.9,v*edge)))
    with wave.open(str(OUT/(name+'.wav')),'wb') as f:
        f.setnchannels(1);f.setsampwidth(2);f.setframerate(RATE)
        f.writeframes(struct.pack('<'+'h'*len(samples),*[int(v*32767) for v in samples]))
    print(name,len(samples))
write('FootstepSoft',.32,'shoe')
write('FootstepWood',.30,'wood')
write('Ventilation',16,'vent')
write('TerminalAccept',.45,'terminal')
