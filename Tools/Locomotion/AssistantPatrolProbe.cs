// External read-only observer. Never drives input, calls Update, or writes actor/game state.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using SecondPerson.UnityRuntime;

public static class AssistantPatrolProbe
{
    public const string Revision = "20261203-v1";
    static bool running;
    const float MovingThreshold = .04f;
    const float EndpointRadius = .18f;
    sealed class Point
    {
        public float x, y, z;
        public Point(Vector3 v) { x=v.x; y=v.y; z=v.z; }
    }
    sealed class Frame
    {
        public int frame, destination, animatorStateHash;
        public string utc, phase;
        public double wallSeconds, realtimeSeconds, gameTime;
        public float dt, captureDeltaTime, speed, animationSpeed, animationTime, heading, dwell, blockedFor;
        public float? playerDistance, destinationDistance;
        public bool focused, animatorTransition, enabled;
        public Point position, playerPosition, destinationPoint, privateVelocity;
    }
    static FieldInfo Field(string name)
    {
        return typeof(AssistantWalk).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)
            ?? throw new MissingFieldException(typeof(AssistantWalk).FullName,name);
    }
    static float Planar(Vector3 a,Vector3 b) { a.y=0;b.y=0;return Vector3.Distance(a,b); }
    static Vector3 Vector(Point p) { return new Vector3(p.x,p.y,p.z); }
    public static object Ready() { return new { Revision, entry="Run(string label, float seconds)", readOnly=true }; }

    public static async Task<object> Run(string label,float seconds)
    {
        if(running)throw new InvalidOperationException("A patrol observer is already running.");
        if(!Application.isPlaying||EditorApplication.isPaused)throw new InvalidOperationException("Running, unpaused Play session required.");
        if(float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<=0||seconds>120)throw new ArgumentOutOfRangeException(nameof(seconds),"Use 0 < seconds <= 120.");
        var actors=UnityEngine.Object.FindObjectsByType<AssistantWalk>(FindObjectsSortMode.None);
        if(actors.Length!=1)throw new InvalidOperationException("Expected exactly one active AssistantWalk; found "+actors.Length);
        var actor=actors[0];
        if(!actor.session||!actor.animator)throw new InvalidOperationException("Assistant session and animator bindings required.");
        var destinationField=Field("destination");var dwellField=Field("dwell");var blockedField=Field("blockedFor");var velocityField=Field("velocity");
        Vector3[] waypoints=actor.waypoints==null?new Vector3[0]:(Vector3[])actor.waypoints.Clone();
        string directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../Evidence/Locomotion"));
        if(!directory.StartsWith(@"D:\UNITY\",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Evidence must remain inside D:\\UNITY.");
        string safeLabel=new string((label??"patrol").Take(64).Select(c=>char.IsLetterOrDigit(c)||c=='-'||c=='_'?c:'_').ToArray());
        if(string.IsNullOrEmpty(safeLabel))safeLabel="patrol";
        string path=Path.Combine(directory,"assistant-"+safeLabel+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".json");
        var samples=new List<Frame>();var destinations=new List<object>();var visits=new List<object>();var reversals=new List<object>();
        var endpointSequence=new List<int>();var clock=System.Diagnostics.Stopwatch.StartNew();DateTime started=DateTime.UtcNow;
        Frame previous=null;int skippedFrames=0,lastDirection=0,positiveFrames=0,negativeFrames=0;
        float pathMetres=0,peakSpeed=0,peakAnimationSpeed=0;string failure=null;bool complete=false;
        Vector3 min=actor.transform.position,max=min,axis=waypoints.Length==2?(waypoints[1]-waypoints[0]):Vector3.zero;
        axis.y=0;if(axis.sqrMagnitude>.0001f)axis.Normalize();
        double lastNewFrameAt=0;
        running=true;
        try
        {
            while(clock.Elapsed.TotalSeconds<seconds)
            {
                if(!Application.isPlaying||EditorApplication.isPaused||!actor)throw new InvalidOperationException("Play stopped, Editor paused, or assistant destroyed during observation.");
                if(previous==null||Time.frameCount!=previous.frame)
                {
                    int destination=(int)destinationField.GetValue(actor);
                    var animator=actor.animator;Vector3 position=actor.transform.position;
                    var frame=new Frame {
                        frame=Time.frameCount,utc=DateTime.UtcNow.ToString("O"),wallSeconds=clock.Elapsed.TotalSeconds,
                        realtimeSeconds=Time.realtimeSinceStartupAsDouble,gameTime=Time.timeAsDouble,dt=Time.deltaTime,captureDeltaTime=Time.captureDeltaTime,
                        phase=actor.session.Phase.ToString(),focused=Application.isFocused,enabled=actor.enabled&&actor.gameObject.activeInHierarchy,
                        position=new Point(position),heading=actor.transform.eulerAngles.y,speed=actor.ActualSpeed,
                        animationSpeed=animator.GetFloat("Speed"),animationTime=animator.GetCurrentAnimatorStateInfo(0).normalizedTime,
                        animatorStateHash=animator.GetCurrentAnimatorStateInfo(0).fullPathHash,animatorTransition=animator.IsInTransition(0),
                        destination=destination,dwell=(float)dwellField.GetValue(actor),blockedFor=(float)blockedField.GetValue(actor),
                        privateVelocity=new Point((Vector3)velocityField.GetValue(actor))
                    };
                    if(actor.player){frame.playerPosition=new Point(actor.player.position);frame.playerDistance=Planar(position,actor.player.position);}
                    if(actor.waypoints!=null&&destination>=0&&destination<actor.waypoints.Length)
                    {frame.destinationPoint=new Point(actor.waypoints[destination]);frame.destinationDistance=Planar(position,actor.waypoints[destination]);}
                    if(previous!=null)
                    {
                        int gap=frame.frame-previous.frame; if(gap>1)skippedFrames+=gap-1;
                        float distance=Planar(position,Vector(previous.position));pathMetres+=distance;
                        if(frame.destination!=previous.destination)
                            destinations.Add(new {frame=frame.frame,wallSeconds=frame.wallSeconds,from=previous.destination,to=frame.destination,position=frame.position,
                                previousTargetDistance=previous.destinationPoint==null?(float?)null:Planar(position,Vector(previous.destinationPoint)),dwell=frame.dwell,blockedForBefore=previous.blockedFor});
                        if(axis.sqrMagnitude>.5f&&frame.speed>MovingThreshold&&distance>.0001f)
                        {
                            float projection=Vector3.Dot(position-Vector(previous.position),axis);
                            int direction=projection>.0001f?1:projection<-.0001f?-1:0;
                            if(direction>0)positiveFrames++;if(direction<0)negativeFrames++;
                            if(direction!=0&&lastDirection!=0&&direction!=lastDirection)
                                reversals.Add(new{frame=frame.frame,wallSeconds=frame.wallSeconds,from=lastDirection,to=direction,position=frame.position});
                            if(direction!=0)lastDirection=direction;
                        }
                    }
                    if(waypoints.Length==2)
                    {
                        float d0=Planar(position,waypoints[0]),d1=Planar(position,waypoints[1]);int nearest=d0<=d1?0:1;
                        if(Mathf.Min(d0,d1)<=EndpointRadius&&(endpointSequence.Count==0||endpointSequence[endpointSequence.Count-1]!=nearest))
                        {endpointSequence.Add(nearest);visits.Add(new{frame=frame.frame,wallSeconds=frame.wallSeconds,waypoint=nearest,distance=Mathf.Min(d0,d1),position=frame.position});}
                    }
                    min=Vector3.Min(min,position);max=Vector3.Max(max,position);
                    peakSpeed=Mathf.Max(peakSpeed,frame.speed);peakAnimationSpeed=Mathf.Max(peakAnimationSpeed,frame.animationSpeed);
                    samples.Add(frame);previous=frame;lastNewFrameAt=clock.Elapsed.TotalSeconds;
                }
                if(clock.Elapsed.TotalSeconds-lastNewFrameAt>8)throw new TimeoutException("No new real player frame for eight seconds; observation is incomplete.");
                await Task.Delay(3);
            }
            if(samples.Count<2||clock.Elapsed.TotalSeconds-lastNewFrameAt>1)throw new TimeoutException("Observation ended without recent advancing player frames.");
            complete=true;
        }
        catch(Exception ex){failure=ex.ToString();}
        finally{running=false;}
        int moving=samples.Count(s=>s.speed>MovingThreshold);
        int roundTrips=waypoints.Length==2?Math.Max(0,(endpointSequence.Count-1)/2):0;
        var summary=new {
            label,requestedSeconds=seconds,wallSeconds=clock.Elapsed.TotalSeconds,captureCompleted=complete,failure,
            observedFrames=samples.Count,frameStart=samples.Count>0?samples[0].frame:-1,frameEnd=samples.Count>0?samples[samples.Count-1].frame:-1,
            skippedFrameCount=skippedFrames,lastFrameAgeSeconds=clock.Elapsed.TotalSeconds-lastNewFrameAt,allPlayerFramesObserved=complete&&samples.Count>1&&skippedFrames==0,movingFrames=moving,stoppedFrames=samples.Count-moving,
            focusedFrames=samples.Count(s=>s.focused),exploreFrames=samples.Count(s=>s.phase=="Explore"),nearPlayerFrames=samples.Count(s=>s.playerDistance.HasValue&&s.playerDistance.Value<1.25f),
            peakSpeed,peakAnimationSpeed,pathMetresFromSamples=pathMetres,
            netPlanarMetres=samples.Count>1?Planar(Vector(samples[0].position),Vector(samples[samples.Count-1].position)):0,
            bounds=new{min=new Point(min),max=new Point(max),extent=new Point(max-min)},
            minPlayerDistance=samples.Where(s=>s.playerDistance.HasValue).Select(s=>s.playerDistance).DefaultIfEmpty(null).Min(),
            maxPlayerDistance=samples.Where(s=>s.playerDistance.HasValue).Select(s=>s.playerDistance).DefaultIfEmpty(null).Max(),
            destinationChanges=destinations.Count,directionReversals=reversals.Count,positiveMovingFrames=positiveFrames,negativeMovingFrames=negativeFrames,
            travelObservedInBothDirections=positiveFrames>0&&negativeFrames>0,twoWaypointRoute=waypoints.Length==2,
            endpointSequence=endpointSequence.ToArray(),observedRoundTrips=roundTrips,twoRoundTripsObserved=roundTrips>=2,
            fixedCaptureClockObserved=samples.Any(s=>s.captureDeltaTime>0),
            interpretation="Counts only observed real frames. Round trips require alternating visits within .18m of both route endpoints; no synthetic position updates. Near-player classification uses current source threshold 1.25m. This is observation, not an automatic gameplay or visual pass."
        };
        Directory.CreateDirectory(directory);
        File.WriteAllText(path,JsonConvert.SerializeObject(new {
            Revision,startedUtc=started.ToString("O"),finishedUtc=DateTime.UtcNow.ToString("O"),
            actor=actor?actor.name:"destroyed",configuredSpeed=actor?actor.speed:0,waypoints=waypoints.Select(p=>new Point(p)).ToArray(),
            summary,destinationEvents=destinations,endpointVisits=visits,directionEvents=reversals,samples,
            scope="Read-only AssistantWalk/Animator and transforms, one sample per observed Time.frameCount. No input, Update/Tick invocation, game state changes, focus changes, or actor manipulation. Not OS input or render/performance proof."
        },Formatting.Indented));
        return new {path,summary};
    }
}
