// Read-only collision planning. Returned waypoints are reached only by queued keyboard events.
using System;
using System.Collections.Generic;
using UnityEngine;
using SecondPerson.UnityRuntime;
internal static class AcceptanceNavigation
{
    const float Cell=.35f,MinX=-9.45f,MinZ=-10.5f;
    const int Width=55,Height=62;
    static readonly Collider[] hits=new Collider[32];
    static LabSession session;
    static readonly Dictionary<int,bool> occupancy=new Dictionary<int,bool>();
    static int Id(int x,int z)=>z*Width+x;
    static Vector3 Point(int id)=>new Vector3(MinX+(id%Width)*Cell,0,MinZ+(id/Width)*Cell);
    static int Nearest(Vector3 p)=>Id(Mathf.Clamp(Mathf.RoundToInt((p.x-MinX)/Cell),0,Width-1),Mathf.Clamp(Mathf.RoundToInt((p.z-MinZ)/Cell),0,Height-1));
    static bool Clear(Vector3 p)
    {
        // Ignore low flush thresholds; the product CharacterController remains responsible for all movement/contact.
        Vector3 lower=new Vector3(p.x,.44f,p.z),upper=new Vector3(p.x,1.43f,p.z);
        int n=Physics.OverlapCapsuleNonAlloc(lower,upper,.27f,hits,(1<<0)|(1<<8),QueryTriggerInteraction.Ignore);
        if(n==hits.Length)return false;
        for(int i=0;i<n;i++)if(hits[i]&&!hits[i].transform.IsChildOf(session.player.transform))return false;
        return true;
    }
    static bool ClearId(int id){if(!occupancy.TryGetValue(id,out bool clear)){clear=Clear(Point(id));occupancy[id]=clear;}return clear;}
    static bool Segment(Vector3 from,Vector3 to)
    {
        int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(from,to)/.14f));
        for(int i=1;i<=steps;i++)if(!Clear(Vector3.Lerp(from,to,(float)i/steps)))return false;
        return true;
    }
    static int Accessible(Vector3 position)
    {
        int center=Nearest(position);int best=-1;float bestDistance=float.MaxValue;
        int cx=center%Width,cz=center/Width;
        for(int z=Mathf.Max(0,cz-3);z<=Mathf.Min(Height-1,cz+3);z++)for(int x=Mathf.Max(0,cx-3);x<=Mathf.Min(Width-1,cx+3);x++)
        {
            int id=Id(x,z);float distance=Vector3.Distance(position,Point(id));
            if(distance<bestDistance&&ClearId(id)&&Segment(position,Point(id))){best=id;bestDistance=distance;}
        }
        if(best<0)throw new InvalidOperationException("No walkable grid connection near "+position);
        return best;
    }
    internal static List<Vector3> Plan(LabSession owner,Vector3 goal)
    {
        AcceptanceRun.RequireEnabled();session=owner;occupancy.Clear();AcceptanceRun.CapturePendingUntilFrame=Time.frameCount+2;
        Vector3 start=owner.player.transform.position;start.y=0;goal.y=0;
        if(Segment(start,goal))return new List<Vector3>{goal};
        if(!Clear(goal))throw new InvalidOperationException("Requested waypoint overlaps a real collider: "+goal);
        int origin=Accessible(start),destination=Accessible(goal);
        var open=new List<int>{origin};var closed=new HashSet<int>();var parent=new Dictionary<int,int>();var cost=new Dictionary<int,float>{{origin,0}};
        bool found=false;
        for(int count=0;open.Count>0&&count<4000;count++)
        {
            int chosen=0;float best=float.MaxValue;
            for(int i=0;i<open.Count;i++){float f=cost[open[i]]+Vector3.Distance(Point(open[i]),Point(destination));if(f<best){best=f;chosen=i;}}
            int current=open[chosen];open.RemoveAt(chosen);if(current==destination){found=true;break;}closed.Add(current);
            int cx=current%Width,cz=current/Width;
            for(int dz=-1;dz<=1;dz++)for(int dx=-1;dx<=1;dx++)
            {
                if(dx==0&&dz==0)continue;int x=cx+dx,z=cz+dz;if(x<0||x>=Width||z<0||z>=Height)continue;int next=Id(x,z);
                if(closed.Contains(next)||!ClearId(next))continue;
                if(dx!=0&&dz!=0&&(!ClearId(Id(cx+dx,cz))||!ClearId(Id(cx,cz+dz))))continue;
                float nextCost=cost[current]+Cell*(dx!=0&&dz!=0?1.41421356f:1);
                if(!cost.TryGetValue(next,out float previous)||nextCost<previous){cost[next]=nextCost;parent[next]=current;if(!open.Contains(next))open.Add(next);}
            }
        }
        if(!found)throw new InvalidOperationException("No collision-free walk path to "+goal);
        var raw=new List<Vector3>{goal};for(int node=destination;node!=origin;node=parent[node])raw.Add(Point(node));raw.Add(Point(origin));raw.Reverse();
        var simplified=new List<Vector3>();Vector3 from=start;int index=0;
        while(index<raw.Count)
        {
            int far=index;for(int i=index+1;i<raw.Count;i++){if(!Segment(from,raw[i]))break;far=i;}
            simplified.Add(raw[far]);from=raw[far];index=far+1;
        }
        return simplified;
    }
}