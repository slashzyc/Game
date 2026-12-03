using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using SecondPerson.UnityRuntime;

public static class ChapterSpatialAudit
{
    static float[] V(Vector3 p) => new[]{p.x,p.y,p.z};
    public static object Run()
    {
        var session=UnityEngine.Object.FindFirstObjectByType<LabSession>();
        if(!session)throw new InvalidOperationException("No active session");
        var points=new List<object>(); var issues=new List<string>();
        foreach(var item in session.objects.Where(x=>x))
        {
            Vector3 stand=item.standPoint?item.standPoint.position:item.transform.position;
            Vector3 contact=item.contactPoint?item.contactPoint.position:item.Focus;
            var occupied=Physics.OverlapCapsule(stand+Vector3.up*.35f,stand+Vector3.up*1.45f,.25f,1,QueryTriggerInteraction.Ignore)
                .Where(c=>!c.transform.IsChildOf(session.player.transform)).Select(c=>c.name).Distinct().ToArray();
            RaycastHit obstruction;
            Vector3 origin=stand+Vector3.up*1.25f, delta=contact-origin;
            bool blocked=Physics.Raycast(origin,delta.normalized,out obstruction,delta.magnitude,1,QueryTriggerInteraction.Ignore)
                &&obstruction.transform!=item.transform&&!obstruction.transform.IsChildOf(item.transform);
            bool floor=Physics.Raycast(stand+Vector3.up*.2f,Vector3.down,.5f,session.player.groundMask,QueryTriggerInteraction.Ignore);
            bool contactRequired=item.kind==InteractionKind.Sensor||item.kind==InteractionKind.Socket||item.kind==InteractionKind.Power||item.stableId=="signing_table";
            if(item.standPoint && occupied.Length>0)issues.Add(item.stableId+": standing capsule overlaps "+string.Join(",",occupied));
            if(item.standPoint&&!floor)issues.Add(item.stableId+": no ground below stand point");
            if(contactRequired && (!item.contactPoint||delta.magnitude>1.2f||blocked))issues.Add(item.stableId+": contact impossible, reach="+delta.magnitude+", blocker="+(blocked?obstruction.collider.name:"none"));
            points.Add(new{id=item.stableId,title=item.title,kind=item.kind.ToString(),position=V(item.transform.position),focus=V(item.Focus),stand=V(stand),contact=V(contact),hasStand=!!item.standPoint,hasContact=!!item.contactPoint,contactRequired,reach=delta.magnitude,floor,occupied,blocker=blocked?obstruction.collider.name:null});
        }
        return new{scope="Native physics geometry inspection; not proof of player navigation, hand alignment or route completion",frame=Time.frameCount,scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,player=V(session.player.transform.position),points,issues};
    }
}
