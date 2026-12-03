import bpy,sys,pathlib
root=pathlib.Path(__file__).resolve().parents[3]
sys.path.insert(0,str(root/'Tools/mpfb2-master/src'))
bpy.utils.extension_path_user=lambda *args,**kwargs:str(root/'Tools/mpfb-user')
import mpfb
from mpfb._preferences import MpfbPreferences
bpy.utils.register_class(MpfbPreferences)
addon=bpy.context.preferences.addons.new()
addon.module="mpfb"
addon.preferences.mpfb_user_data=str(root/"Tools/mpfb-user")
mpfb.register()
from mpfb.services.locationservice import LocationService
LocationService._user_data=str(root/'Tools/makehuman-assets')
from mpfb.services.humanservice import HumanService
from mpfb.services.targetservice import TargetService
from mpfb.entities.objectproperties import HumanObjectProperties
b=HumanService.create_human()
print('HUMAN',b.name,tuple(b.dimensions))
rig=HumanService.add_builtin_rig(b,'mixamo_unity')
print('RIG',rig.name,[(x.name,tuple(x.head_local),tuple(x.tail_local)) for x in rig.data.bones])

