"""Original PCM sound design and Unity Input System bindings. Safe to repeat."""
from pathlib import Path
import json
import math
import random
import struct
import uuid
import wave

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets/SecondPerson"

def wav(name, seconds, sample):
    destination = ASSETS / "Common/Audio" / (name + ".wav")
    if destination.exists():
        return
    destination.parent.mkdir(parents=True, exist_ok=True)
    rng = random.Random(2041)
    rate = 24000
    frames = bytearray()
    for i in range(round(rate * seconds)):
        t = i / rate
        value = sample(t, rng.uniform(-1, 1))
        frames.extend(struct.pack("<h", int(max(-.95, min(.95, value)) * 32767)))
    with wave.open(str(destination), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(rate)
        f.writeframes(frames)

wav("RoomTone", 12, lambda t, n: .025*math.sin(2*math.pi*60*t)+.013*math.sin(2*math.pi*120*t)+.008*n)
wav("Footstep", .22, lambda t, n: math.exp(-30*t)*(.15*n+.12*math.sin(2*math.pi*85*t))*min(t*200,1))
wav("Paper", .4, lambda t, n: .12*n*math.sin(math.pi*t/.4)**2)
wav("Confirm", .14, lambda t, n: .1*math.sin(2*math.pi*660*t)*math.exp(-25*t)*min(80*t,1))
wav("Equipment", .7, lambda t, n: (.09*math.sin(2*math.pi*(220+120*t)*t)+.025*n)*math.sin(math.pi*t/.7)**2)
wav("Door", 1.2, lambda t, n: (.06*n+.04*math.sin(2*math.pi*92*t))*math.sin(math.pi*t/1.2)**2)

def stable(key):
    return str(uuid.uuid5(uuid.NAMESPACE_URL, "second-person/input/" + key))

maps = []
def actionmap(name, actions):
    amap = {"name": name, "id": stable(name), "actions": [], "bindings": []}
    for title, kind, control, paths in actions:
        amap["actions"].append({"name":title,"type":kind,"id":stable(name+title),"expectedControlType":control,"processors":"","interactions":"","initialStateCheck":kind=="Value"})
        for index, (bindingname, path, composite, part) in enumerate(paths):
            amap["bindings"].append({"name":bindingname,"id":stable(name+title+str(index)),"path":path,"interactions":"","processors":"","groups":"KeyboardMouse","action":title,"isComposite":composite,"isPartOfComposite":part})
    maps.append(amap)

actionmap("Explore", [
    ("Move","Value","Vector2",[("WASD","2DVector",True,False)]+[(name,"<Keyboard>/"+key,False,True) for name,key in [("up","w"),("down","s"),("left","a"),("right","d")]]),
    ("Look","Value","Vector2",[("","<Mouse>/delta",False,False)]),
    ("Interact","Button","Button",[("","<Keyboard>/e",False,False)]),
    ("Journal","Button","Button",[("","<Keyboard>/tab",False,False)]),
    ("Fast","Button","Button",[("","<Keyboard>/leftShift",False,False)]),
])
actionmap("Common", [("Pause","Button","Button",[("","<Keyboard>/escape",False,False)])])
p = ASSETS / "Input/ChapterControls.inputactions"
if not p.exists():
    p.write_text(json.dumps({"name":"ChapterControls","maps":maps,"controlSchemes":[]},indent=2),encoding="utf-8")
print("Input bindings and six original PCM clips written (existing files preserved).")
