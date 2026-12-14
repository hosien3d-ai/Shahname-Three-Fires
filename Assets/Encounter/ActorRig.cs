using System;
using System.IO;
using UnityEngine;
public sealed partial class Bridge {
 [Serializable] public class RigBook {public Skeleton[] list;}
 [Serializable] public class Joint {public string name;public int parent,kind;public float x,y,gain;public float[] keys;}
 [Serializable] public class Gesture {[NonSerialized]public int acting;[NonSerialized]public bool described;public int motion,flags,cues;public string title;public float[] trace;}
 [Serializable] public class Contact {public int joint; public float x,y;}
 [Serializable] public class Skeleton {[NonSerialized]public float drape;public Contact[] contact;public string design;public int id,cell,baseCount,parts;public float ratio,span,stride,sink;public Joint[] bones;public Gesture[] clips;}
 Skeleton[] rigs; Skeleton rig;
 Material skin;Mesh mesh;
 Vector3[] verts;
 Vector2[] bind,posed,unit;
 float[] angles;
 bool bonesOn,inspectRig,playlist,tour;float tourRest;
 int clip=-1;
 float clipClock,fallTime,pace,moveLevel,oldBX;
 void InitRig(){
  rigs=JsonUtility.FromJson<RigBook>(File.ReadAllText(Path.Combine(root,"pieces.json"))).list;
  skin=new Material(Resources.Load<Shader>("ActorSkin"));
  mesh=new Mesh();mesh.MarkDynamic();
 }
 void BindRig(){
  playlist=false;clip=-1;clipClock=fallTime=pace=moveLevel=0;oldBX=bx;
  focus=0;separate=false;Array.Clear(fingerBends,0,5);
  if(rig!=null&&rig.id==actor.number)return;
  string folder=Path.Combine(root,"Masters");
  designs=Directory.Exists(folder)?Directory.GetFiles(folder,actor.number.ToString("D3")+"-*.json"):Array.Empty<string>();
  Array.Sort(designs,StringComparer.Ordinal);
  int selected=Array.FindIndex(designs,z=>Path.GetFileNameWithoutExtension(z).EndsWith("-"+Arg("-variant","A"),StringComparison.Ordinal));
  ApplyDesign(Math.Max(0,selected));
 }
 string[] designs=Array.Empty<string>();int choice;
 void ApplyDesign(int selection){
  choice=selection;
  rig=designs.Length>0?JsonUtility.FromJson<Skeleton>(File.ReadAllText(designs[choice])):rigs[index];
  if(rig.id!=actor.number)throw new InvalidDataException("Mismatched rig");
  if(designs.Length>0)Debug.Log("MASTER "+rig.design);
  int count=rig.bones.Length;
  bind=new Vector2[count];posed=new Vector2[count];angles=new float[count];unit=new Vector2[count];
  for(int j=0;j<count;j++){var b=rig.bones[j];bind[j]=new Vector2((b.x-.5f)*rig.ratio,b.y-1);}
  ReadPieces();
 }
 bool walkthrough;
 float reviewTime;
 void BeginReview(){
  walkthrough=tour=demo=inspectRig=true;
  reviewTime=tourRest=0;playlist=false;clip=0;clipClock=0;
  equip=index==40||index==7?3:(index+9)%50;
 }
 void ReviewStep(float dt,bool skip){
  reviewTime+=dt;
  int shot=(int)(reviewTime/2.5f);
  if(palmSlot<0&&shot>=2)shot+=2;
  float progress=reviewTime%2.5f;
  if(shot<5&&!skip){
   clip=4;clipClock=reviewTime;focus=shot==4?0:shot;
   separate=shot==4;bonesOn=progress<1.1f;
  }else{
   float sec=reviewTime-(palmSlot<0?7.5f:12.5f);
   focus=0;separate=bonesOn=false;
   clip=Mathf.Max(0,(int)(sec/3.65f));clipClock=sec%3.65f;
   if(skip||clip>=rig.clips.Length){clip=-1;inspectRig=false;clipClock=0;}
  }
 }
 bool ControlRig(){
  if(story){clip=-1;playlist=tour=walkthrough=false;return false;}
  if(designs.Length>1&&(K(KeyCode.LeftBracket)||K(KeyCode.RightBracket))){
   int was=focus;ApplyDesign((choice+(K(KeyCode.LeftBracket)?-1:1)+designs.Length)%designs.Length);
   focus=was;return true;
  }
  if(K(KeyCode.F12)){
   if(walkthrough){walkthrough=tour=false;playlist=false;}
   else{paused=false;ResetActor(index);BeginReview();}
  }
  if(walkthrough){
   if(K(KeyCode.Tab)||K(KeyCode.Escape)||K(KeyCode.Return)||K(KeyCode.F3)||K(KeyCode.F6)||K(KeyCode.F4)||K(KeyCode.F10)||Input.GetMouseButtonDown(0))walkthrough=tour=false;
   else if(K(KeyCode.F11))walkthrough=false;
   else if(K(KeyCode.PageDown)||K(KeyCode.PageUp)){Next(K(KeyCode.PageDown)?1:-1);BeginReview();return true;}
   else if(clip>=0){ReviewStep(Time.deltaTime,K(KeyCode.Space));return true;}
  }
  if(K(KeyCode.F11)){
   tour=!tour;demo=tour;ResetActor(index);tourRest=0;
   if(tour&&equip<0)equip=3;
  }
  if(K(KeyCode.Return)||K(KeyCode.F3)||K(KeyCode.F6)||K(KeyCode.F10)||K(KeyCode.Tab))tour=false;
  if(tour&&!paused&&(dead||failed||phase==null&&clock>5.4f)){
   tourRest+=Time.deltaTime;
   if(tourRest>1.3f){Next(1);tourRest=0;if(walkthrough){BeginReview();return true;}}
  }
  if(!story&&K(KeyCode.F2))bonesOn=!bonesOn;
  if(!story&&K(KeyCode.F7))inspectRig=!inspectRig;
  if(!story&&K(KeyCode.F10)){playlist=!playlist;clip=playlist?0:-1;clipClock=0;}
  if(playlist&&clipClock>=3.65f){clip=(clip+1)%rig.clips.Length;clipClock=0;}
  if(!story&&(K(KeyCode.F3)||K(KeyCode.F6))){
   playlist=false;clip=clip<0?(K(KeyCode.F6)?rig.clips.Length-1:0):(clip+(K(KeyCode.F6)?rig.clips.Length-1:1))%rig.clips.Length;clipClock=0;
  }
  if(!story&&K(KeyCode.F4)&&phase!=null){
   SetPhase((phaseNo+1)%actor.phases.Length);
  }
  if(clip>=0&&K(KeyCode.PageDown)){Next(1);clip=0;}
  if(clip>=0&&K(KeyCode.PageUp)){Next(-1);clip=0;}
  if(clip>=0&&K(KeyCode.Escape)){clip=-1;playlist=false;return true;}
  if(clip>=0&&(K(KeyCode.Tab)||K(KeyCode.Return))){clip=-1;playlist=false;}
  if(clip>=0&&focus>=2)for(int k=0;k<5;k++)fingerBends[k]=Mathf.MoveTowards(fingerBends[k],Held((KeyCode)((int)KeyCode.Alpha1+k))?1:0,Time.deltaTime*6);
  if(!paused){clipClock+=Time.deltaTime;if(dead)fallTime+=Time.deltaTime;}
  return clip>=0&&!menu;
 }
 static Vector2 Rotate(Vector2 v,Vector2 u)=>new Vector2(v.x*u.x-v.y*u.y,v.x*u.y+v.y*u.x);
 static float Sin(float v)=>Mathf.Sin(v);
 static float Smooth(float v)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(v));
 float PoseKey(Joint b,float t){
  float j=Mathf.Clamp01(t)*(b.keys.Length-1);int k=(int)j;
  return Arc(b.keys,k,j-k);
 }
 // Continuous velocity across authored keys, limited tangents at the turning points.
 static float Arc(float[] values,int k,float f){
  int end=values.Length-1;
  float a=values[Mathf.Max(k-1,0)],b=values[k],c=values[Mathf.Min(end,k+1)],d=values[Mathf.Min(end,k+2)];
  float v=(b-a)*(c-b)>0?.5f*(c-a):0;
  float w=(c-b)*(d-c)>0?.5f*(d-b):0;
  return b+f*(v+f*(3*(c-b)-2*v-w+f*(v+w-2*(c-b))));
 }
 // Read the actor's own movement score even for locomotion and short reactions.
 // Finger, elbow and shoulder peaks intentionally occur at different times.
 float Style(string seq,int channel,float t){
  float pos=Mathf.Repeat(t,1)*(seq.Length/5);
  int n=seq.Length/5,k=(int)pos;
  float a=seq[(k+n-1)%n*5+channel]-'5',b=seq[k%n*5+channel]-'5';
  float c=seq[(k+1)%n*5+channel]-'5',d=seq[(k+2)%n*5+channel]-'5';
  float f=pos-k;
  return b+.5f*f*((c-a)+f*(2*a-5*b+4*c-d+f*(3*(b-c)+d-a)));
 } 
 float personalTime;
 float Cadence(){
  if(paintingPlayer)return 1;
  string seq=phrases[rig.id];
  if(string.IsNullOrEmpty(seq))return 1;
  return .93f+.014f*(seq[1]-'0')+.008f*(seq[4]-'0')+.006f*(seq.Length/5-5);
 }
 float[] channels=new float[17];
 void SolvePose(){
  float dt=Time.deltaTime,dx=bx-oldBX;oldBX=bx;
  if(!paused&&clip<0){pace+=Mathf.Abs(dx)*.042f;moveLevel=Mathf.MoveTowards(moveLevel,Mathf.Abs(dx)>.01f?1:0,dt*6);}
  Vector2 leftCast=Vector2.zero,rightCast=Vector2.zero;
  float speed=Mathf.Clamp(1.14f-rig.ratio*.21f+actor.level*.003f+rig.span*.27f-rig.sink*.18f,.7f,1.35f);
  speed*=Cadence();
  float seconds=clip>=0?clipClock:clock;
  string score=phrases[paintingPlayer?2:rig.id];
  float breathTime=seconds*speed;roll=handLag=answer=headLead=stance=shoulder=neckDrive=wingBeat=snakeDrive=0;
  personalTime=breathTime/2.24f;
  float breath=.78f*Sin(breathTime*2.83f)+.22f*Sin(breathTime*5.66f-.89f),cycle=pace;
  float travel=moveLevel,aim=0,release=0,fall=0,recoil=0,bow=0,turnHead=0,reach=0,keys=0,action=0,hop=0;
  if(clip>=0){
   int m=rig.clips[clip].motion;
   float t=(seconds*speed/(m==2?.59f:m==3?.94f:2.24f))%1;
   if(!paintingPlayer)t=BeatClock(rig.clips[clip],score,t);
   personalTime=t;
   float beat=Sin(t*Mathf.PI);beat*=beat;
   travel=0;cycle=t*Mathf.PI*2;
   int flags=rig.clips[clip].flags;
   switch(m){
    case 0:fall=Smooth(t*2.4f)*(1-Smooth((t-.75f)*4));break;
    case 1:fall=1-Smooth(t*1.35f);break;
    case 2:travel=1.48f;bow=8;hop=10*Mathf.Abs(Sin(cycle));break;
    case 3:travel=.96f;break;
    case 4:bow=-17*beat;recoil=beat;hop=13*beat;break;
    case 5:recoil=Smooth(t*8)*(1-Smooth((t-.16f)*2));break;
    case 6:turnHead=Sin(cycle)*16;bow=4*beat;break;
    case 7:aim=beat;reach=.4f*beat;break;
    case 8:bow=14*beat;action=beat;break;
    case 9:bow=11*beat;reach=beat;aim=.65f*beat;break;
    case 10:reach=beat;keys=t;aim=Sin(t*6.28f)*beat;release=beat;break;
    case 11:keys=t;aim=Smooth(t*3)*(1-Smooth((t-.38f)*5));release=Smooth((t-.37f)*6)*(1-Smooth((t-.58f)*3));break;
    case 12:reach=beat;turnHead=5*beat;keys=t*.9f;break;
   }
   if((flags&1)!=0){cycle=-cycle;bow-=5*beat;recoil+=.22f*beat;}
   if((flags&2)!=0){turnHead=-8*beat;reach+=.45f*beat;aim+=.38f*beat;}
   if((flags&4)!=0){action+=.64f*beat;bow+=8*beat;}
   if((flags&8)!=0){turnHead+=Sin(cycle)*8;bow+=4*beat;}
   if((flags&16)!=0)reach+=beat*Sin(2*cycle)*.33f;
   if((flags&32)!=0){bow+=11*beat;reach+=.57f*beat;action+=beat*.42f;}
   if((flags&64)!=0){hop+=23*beat;bow+=4*Sin(cycle*2);aim+=beat*.37f;}
   if((flags&128)!=0){action+=.42f*beat;aim+=.31f*beat;}
   if((flags&256)!=0){keys=beat;turnHead+=Sin(3*cycle)*5;hop+=14*beat;}
   if((flags&512)!=0){release+=.46f*beat;bow+=5*beat;}
   if((flags&1024)!=0)turnHead+=9*Sin(cycle)*beat;
   var cue=rig.clips[clip];
   if(cue.trace!=null&&cue.trace.Length>=6){
    float ft=5*t;int seg=(int)ft;
    float accent=Arc(cue.trace,seg,ft-seg);
    float eased=beat*accent;
    bow+=eased*4;turnHead-=eased*6;
    if(m==2||m==3)travel*=1+eased*.18f;
    else reach+=eased*.28f;
   }
   if((cue.cues&1)!=0){bow+=14*beat;turnHead+=10*beat;reach-=.45f*beat;}
   if((cue.cues&2)!=0){bow-=7*beat;reach+=beat*.74f;action+=.43f*beat;}
   if((cue.cues&4)!=0){turnHead+=13*Sin(cycle)*beat;reach+=.46f*beat;}
   if((cue.cues&8)!=0){turnHead-=12*beat;aim+=.68f*beat;reach+=.57f*Sin(cycle)*beat;}
   if((cue.cues&16)!=0){bow+=14*beat;action+=.85f*beat;reach+=.8f*beat;}
   if((cue.cues&32)!=0){bow+=5*Sin(2*cycle);hop+=9*beat;reach+=.16f*beat;}
   if((cue.cues&64)!=0){aim+=.49f*beat;release+=.54f*Sin(2*cycle)*beat;}
   if((cue.cues&128)!=0){action+=.65f*beat;bow-=10*beat;turnHead+=8*Sin(2*cycle);}
   if((cue.cues&256)!=0){reach+=beat*.46f;bow+=8*Sin(cycle)*beat;}
   if((cue.cues&512)!=0){reach+=beat*.82f;turnHead+=beat*9;bow+=6*beat;}
   if((cue.cues&1024)!=0){aim+=beat*.76f;bow-=beat*8;turnHead-=beat*6;}
   if(!paintingPlayer)Direct(cue,t,score,clip,ref cycle,ref travel,ref aim,ref release,ref recoil,ref bow,ref turnHead,ref reach,ref action,ref hop);
   keys*=1-Smooth((t-.8f)*5);
   if((flags&2048)!=0){bow+=2.6f*beat;turnHead-=3*beat;}
  }else if(dead)fall=Smooth(fallTime*2.2f);
  else if(phase==null){
   if(dialogue){reach=Smooth(greeting*2)*(.72f+.25f*Sin(greeting*4));keys=.5f-.5f*Mathf.Cos(greeting*2.55f);turnHead=Sin(greeting*5)*4;}
  }else{
   float t=enemyTime/phase.wind,a=(enemyTime-phase.wind)/phase.active;
   personalTime=enemyTime<0?0:enemyTime/(phase.wind+phase.active+phase.rest);
   aim=Smooth(t)*(1-Smooth(a*4));
   release=Smooth((a+.15f)*4)*(1-Smooth((a-.6f)*1.6f));
   keys=(t<1?.49f*Smooth(t):.49f+.51f*Smooth(a))*(1-Smooth((enemyTime-phase.wind-phase.active)/.35f));
   recoil=Mathf.Clamp01(Mathf.Max(impact*5,stagger*1.4f));action=aim*.36f;
   for(int j=0;j<phase.sequence.Length;j++){
    float u=PulseTime(j,a);
    if(u<0||u>1)continue;
    float pulse=Sin(u*Mathf.PI);
    char c=phase.sequence[j];
    // Follow this strike's authored path. The lead and supporting hands alternate on overlaps.
    var here=PathPoint(c,u,j);
    var tangent=(PathPoint(c,Mathf.Min(1,u+.015f),j)-PathPoint(c,Mathf.Max(0,u-.015f),j)).normalized;
    float height=Mathf.Clamp((floor-here.y-114)/168,-1,1);
    float across=Mathf.Clamp((here.x-lockX)*Mathf.Sign(lockX-sourceX)/280,-1,1);
    Vector2 follow=pulse*new Vector2(10*across+6*tangent.x*Mathf.Sign(lockX-sourceX),13*height-9*tangent.y);
    if(j%2==0)leftCast+=follow;else rightCast+=follow;
    turnHead-=height*5*pulse;
    if("bgtmq".IndexOf(c)>=0){reach+=pulse*.78f;bow-=5*pulse;}
    else if("ipj".IndexOf(c)>=0){bow+=pulse*7;action+=pulse*.42f;}
    else if("suz".IndexOf(c)>=0)turnHead+=Sin(u*6.28f)*9;
    else if("hcry".IndexOf(c)>=0)reach+=pulse*.63f;
    else bow+=4*Sin(u*6.28f);
   }
   if(phaseNo>0)reach+=aim*.35f*phaseNo;
   switch(actor.number){
    case 8:turnHead+=Sin(12*enemyTime)*aim*8;reach+=release*.42f;break;
    case 10:bow-=aim*6;action+=release*.53f;break;
    case 30:hop+=aim*38;turnHead-=release*9;break;
    case 41:action+=aim*.5f;bow+=release*7;break;
    case 42:reach+=release*.67f;turnHead+=aim*8;break;
    case 43:hop+=release*58;bow-=release*10;break;
    case 54:hop+=aim*17;reach+=aim*.77f;break;
    case 60:bow+=Sin(enemyTime*8)*10;break;
    case 79:bow-=aim*11;action+=release*.47f;break;
    case 80:action+=aim*.6f;hop+=release*19;break;
    case 82:bow-=release*9;turnHead+=release*13;break;
    case 89:turnHead-=aim*11;action+=aim*.44f;break;
    case 92:bow-=aim*4;reach+=aim*.6f;break;
    case 300:hop+=release*22;turnHead+=aim*13;break;
   }
  }
  Phrase(seconds,speed,ref action,ref turnHead,ref bow);
  travel*=.82f+.15f*rig.stride;reach*=.78f+rig.span*.7f;action*=.82f+rig.sink*.72f;
  float effort=Mathf.Clamp01(aim+release+action+recoil+reach+travel*.52f);
  float anticipation=aim*(1-release),recoveryDrive=release*(1-aim);
  float personality=.42f+.66f*effort;
  float glance=Style(score,2,personalTime+.043f),lean=Style(score,3,personalTime),load=Style(score,4,personalTime-.038f);
  turnHead+=glance*1.65f*personality;
  float bend=(breath*1.48f-anticipation*9+recoveryDrive*15-recoil*11+bow+lean*1.45f*personality);
  float drop=action*.079f+breath*.004f+Mathf.Abs(Sin(cycle))*travel*.013f;
  drop+=.0032f*load*personality+.005f*travel*(1-Mathf.Cos(cycle*2))+.014f*anticipation;
  drop+=.009f*roll;channels[1]=bend+roll*2.7f;channels[2]=-bend*.47f+turnHead+headLead+neckDrive+breath*1.12f;
  for(int s=0;s<2;s++){
   float side=s==0?1:-1;int k=s*6;float swing=side*Sin(cycle)*travel;
   channels[k+3]=breath*1.36f+12*swing+(s==0?-23:14)*aim-(s==0?16:33)*release-13*reach+recoil*8;
   channels[k+4]=-2*breath+4*swing-(s==0?23:9)*reach-aim*17-release*7-recoil*12;
   channels[k+5]=breath*2+aim*10+release*8;
   var cast=s==0?leftCast:rightCast;
   channels[k+3]-=cast.y*.85f;
   channels[k+4]+=cast.x-.43f*cast.y;
   channels[k+5]+=cast.y*.68f+cast.x*.43f;
   channels[k+3]-=accent[s]*3.8f;channels[k+4]+=accent[s]*2.3f-accent[1-s]*.56f;channels[k+5]-=accent[s]*1.65f;
   float lead=Style(score,s,personalTime+.013f),lag=Style(score,s,personalTime-.075f);
   float ease=Sin(2*cycle-.25f)*travel;
   channels[k+3]+=lead*2.62f*personality+swing*5.4f+ease*1.17f+2.2f*Sin(2.83f*breathTime-.38f-s*.24f);
   channels[k+4]+=(lag*2.96f-lead*1.68f)*personality-2.8f*Sin(2.83f*breathTime-.67f);
   channels[k+5]+=(Style(score,s,personalTime-.112f)-lag)*2.1f*personality+ease*1.9f;
   channels[k+3]-=side*shoulder;channels[k+4]+=.53f*side*shoulder+side*handLag;
   channels[k+5]-=side*.73f*handLag;
   channels[k+6]=-swing*13-action*15;
   channels[k+7]=action*29+Mathf.Max(0,side*Mathf.Cos(cycle))*travel*12;
   channels[k+8]=-channels[k+6]-channels[k+7];
  }
  if(!paintingPlayer)PerformScore(score,travel,effort);
  reachMotion=reach;
  float blinkInterval=3.7f+rig.span+.19f*Style(score,2,.61f);
  blink=Mathf.Repeat(seconds+.24f*Style(score,2,.16f)+.67f,blinkInterval)<.124f||recoil>.69f;
  jawOpen=dialogue||reach>.1f||(clip>=0&&focus==1)?.5f+.5f*Sin(seconds*13):Mathf.Clamp01(release*.9f+breath*.08f);
  if(dialogue||answer>.1f){
   float syllable=Style(score,0,personalTime*1.72f)+.56f*Style(score,1,personalTime*2.9f);
   jawOpen=Mathf.Clamp01(.4f+.19f*syllable+.13f*Sin(seconds*18))*Mathf.Max(dialogue?1:0,answer);
  }else jawOpen=Mathf.Max(jawOpen,answer);faceLift=Mathf.Clamp01(aim+reach+recoil+answer*.6f);
  if(focus==1&&clip>=0){
   if(Held(KeyCode.B))blink=true;
   if(Held(KeyCode.M))jawOpen=1.6f;
   if(Held(KeyCode.N))faceLift=1.65f;
  }
  grip=Mathf.Clamp01(.11f+aim*.79f+release*.62f-reach*.29f+.044f*Style(score,0,personalTime-.081f));
  if(paintingPlayer)grip=Mathf.Lerp(grip,1,path.GripWeight);
  bool climbing=paintingPlayer&&path.Climbing;
  float lowerLink=0;
  for(int i=0;i<bind.Length;i++){
   Joint b=rig.bones[i];int q=b.parent;
   if(climbing&&q<0){posed[i]=bind[i]+new Vector2(-16,6)/path.Scale;angles[i]=0;unit[i]=Vector2.right;continue;}
   if(q<0){posed[i]=bind[i]+new Vector2(release*.066f-recoil*.049f-aim*.031f+stance*.018f+lean*.0028f*personality+Sin(2*cycle-.22f)*travel*.006f,drop-hop/260);angles[i]=0;unit[i]=Vector2.right;continue;}
   float local=b.kind>=22?Articulate(b,seconds,i):b.kind>=15?Sin(seconds*4-i*.64f)*(7+aim*8):channels[b.kind];
   if(b.kind==15&&rig.bones[0].name=="root")
    local=CoilMotion(i,seconds,personalTime,travel,aim,release);
   if(b.kind==15||b.kind==16)local+=accent[b.kind-15]*1.9f;
   if(b.kind==15||b.kind==16)local+=snakeDrive*9;
   if(wingBeat!=0&&(b.kind==3||b.kind==9))local+=wingBeat*15;
   float curve=PoseKey(b,keys)*(.44f+.06f*phaseNo);
   if(b.kind==0||b.kind==6||b.kind==7||b.kind==8||b.kind>=12)curve=0;
   if(b.kind==3||b.kind==9||b.kind==4||b.kind==10){local*=.61f;curve*=.55f;}
   float angle=angles[q]+(local+curve)*b.gain*Mathf.Deg2Rad;
   if(b.name=="foot"){
    float swing=cycle+(i==12?0:Mathf.PI);
    angle=Mathf.Deg2Rad*travel*(1-.57f*rig.drape)*Mathf.Max(0,Mathf.Cos(swing))*Sin(swing*2-.42f)*14;
   }
   if(climbing&&i<=20){
    switch(i){
     case 6:case 10:case 14:case 18:{
      var origin=posed[q]*path.Scale;
      var first=(bind[i]-bind[q])*path.Scale;
      var second=(bind[i+1]-bind[i])*path.Scale;
      PalacePath.ClimbAngles(i,path.GripCycle,path.Pitch,origin.x,origin.y,first.x,first.y,second.x,second.y,out angle,out lowerLink);
      break;
     }
     case 7:case 11:case 15:case 19:angle=lowerLink;break;
     case 8:case 16:angle=-1.53f;break;
     default:angle=0;break;
    }
   }
   angles[i]=angle;unit[i]=new Vector2(Mathf.Cos(angle),Sin(angle));
   posed[i]=posed[q]+Rotate(bind[i]-bind[q],unit[i]);
   if(b.name=="ankle"&&!(paintingPlayer&&path.Climbing))PlantLeg(i,cycle,travel,hop);
  }
  if(climbing)return;
  if(fall==0&&rig.contact!=null&&rig.contact.Length>0){
   float bottom=float.NegativeInfinity;
   foreach(var contact in rig.contact){
    int i=contact.joint;
    var d=new Vector2(contact.x,contact.y)-bind[i];
    var sole=posed[i]+Rotate(d,unit[i]);
    bottom=Mathf.Max(bottom,sole.y);
   }
   for(int i=0;i<posed.Length;i++)posed[i].y-=bottom+hop/260;
  }else if(fall==0&&rig.bones[0].name=="pelvis"&&hop<.001f){
   float bottom=-10;
   for(int j=0;j<rig.baseCount;j++)if(rig.bones[j].name=="foot")bottom=Mathf.Max(bottom,posed[j].y-bind[j].y);
   if(bottom>-.06f&&bottom<.09f)for(int j=0;j<posed.Length;j++)posed[j].y-=bottom;
  }
  if(paintingPlayer&&fall==0&&rig.baseCount>=21){
   if(path.GripWeight>0)TouchPull();
   else if((clip==0||clip==2)&&rig.contact!=null&&path.StairUnderfoot(out var stair))PlantStairs(stair);
  }
  if(fall>0){
   float a=-fall*1.39f;Vector2 u=new Vector2(Mathf.Cos(a),Sin(a));float bottom=-10;
   for(int i=0;i<posed.Length;i++){posed[i]=Rotate(posed[i],u);unit[i]=Rotate(unit[i],u);bottom=Mathf.Max(bottom,posed[i].y);}
   for(int i=0;i<posed.Length;i++)posed[i].y-=bottom+.028f;
  }
 }
 // Re-solve only the traveller's contacted chains. The enemy uses the same
 // pose code but has its own rest lengths and never receives these targets.
 bool FacingLeft=>path.DoorFacing!=0?path.DoorFacing<0:bx<px;
 static Vector2 Direction(float angle)=>new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
 void AimLink(int i,Vector2 direction,float weight){
  int parent=rig.bones[i].parent;
  Vector2 bone=bind[i]-bind[parent];
  Vector2 current=Rotate(bone,unit[i]);
  float turn=Mathf.Atan2(current.x*direction.y-current.y*direction.x,Vector2.Dot(current,direction));
  angles[i]+=turn*weight;
  unit[i]=Direction(angles[i]);
  posed[i]=posed[parent]+Rotate(bone,unit[i]);
 }
 void ContactChain(int start,Vector2 target,float weight,bool arm){
  int middle=start+1,end=start+2;
  Vector2 v=target-posed[start];
  float a=Vector2.Distance(bind[start],bind[middle]),b=Vector2.Distance(bind[middle],bind[end]);
  if(arm)b+=Vector2.Distance(bind[end],bind[end+1]);
  float d=Mathf.Clamp(v.magnitude,Mathf.Abs(a-b)+.0001f,a+b-.0001f);
  float axis=(a*a+d*d-b*b)/(2*d);
  float bend=Mathf.Sqrt(Mathf.Max(0,a*a-axis*axis))*(arm?1:-1);
  Vector2 along=v.normalized;
  Vector2 upper=along*axis+new Vector2(-along.y,along.x)*bend;
  Vector2 lower=along*d-upper;
  AimLink(middle,upper,weight);
  AimLink(end,lower,weight);
  AimLink(end+1,arm?lower:bind[end+1]-bind[end],weight);
 }
 void TouchPull(){
  float weight=path.GripWeight;
  if(weight<=0)return;
  Vector2 old=posed[8];
  float before=angles[8];
  ContactChain(5,new Vector2(path.GripForward,-path.GripHeight),weight,true);
  // The finger pivots are separate atlas pieces. Keep their curled pose.
  float change=angles[8]-before;
  Vector2 delta=Direction(change);
  for(int i=rig.baseCount;i<bind.Length;i++){
   int owner=rig.bones[i].parent;
   while(owner>=rig.baseCount)owner=rig.bones[owner].parent;
   if(owner!=8)continue;
   posed[i]=posed[8]+Rotate(posed[i]-old,delta);
   angles[i]+=change;unit[i]=Rotate(unit[i],delta);
  }
 }
 // Start from the rigid sole. The cuff is checked after the shin rotates.
 float AnkleHeight(PalacePath.SpanPiece s,int ankle,float x,float sign){
  float y=float.PositiveInfinity;
  foreach(var c in rig.contact){
   if(c.joint!=ankle+1)continue;
   float ground=s.Surface(x+sign*(c.x-bind[ankle].x)*path.Scale);
   y=Mathf.Min(y,ground-(c.y-bind[ankle].y)*path.Scale);
  }
  return y;
 }
 Vector2 BootGoal(PalacePath.SpanPiece s,int ankle,float sign,bool moving){
  float x=path.X+sign*bind[ankle].x*path.Scale;
  float y;
  if(moving){
   // A support stays on one world-space tread while its partner passes.
   // Traverse the same lattice backwards on reversal.
   float stride=s.StepSpan;
   float t=(path.X-s.left)/stride;
   int cell=Mathf.FloorToInt(t);
   float mid=s.left+(cell+.5f)*stride;
   float shift=sign*(ankle==11?-7:1);
   x=mid+shift;
   if((cell&1)==(ankle==11?0:1))y=AnkleHeight(s,ankle,x,sign);
   else{
    float f=t-cell;
    float blend=Smooth(f);
    float from=AnkleHeight(s,ankle,x-stride,sign),to=AnkleHeight(s,ankle,x+stride,sign);
    x+=(2*blend-1)*stride;
    y=Mathf.Lerp(from,to,blend)-Sin(f*Mathf.PI)*(12+Mathf.Abs(to-from)*.16f);
    y=Mathf.Min(y,AnkleHeight(s,ankle,x,sign));
   }
  }else y=AnkleHeight(s,ankle,x,sign);
  return new Vector2(sign*(x-path.X),y-path.Y)/path.Scale;
 }
 float HipDrop(int hip,Vector2 goal){
  float reach=Vector2.Distance(bind[hip],bind[hip+1])+Vector2.Distance(bind[hip+1],bind[hip+2])-.001f;
  Vector2 v=goal-posed[hip];
  return v.y-Mathf.Sqrt(Mathf.Max(.0001f,reach*reach-v.x*v.x));
 }
 // The cuff follows the shin while the sole keeps its own orientation.
 // On a steep riser a rotated cuff can reach the next step first.
 float SoleOffset(PalacePath.SpanPiece s,int ankle,float sign){
  float offset=float.NegativeInfinity;
  foreach(var c in rig.contact){
   if(c.joint!=ankle&&c.joint!=ankle+1)continue;
   int j=c.joint;
   Vector2 hit=posed[j]+Rotate(new Vector2(c.x,c.y)-bind[j],unit[j]);
   offset=Mathf.Max(offset,hit.y+(path.Y-s.Surface(path.X+sign*hit.x*path.Scale))/path.Scale);
  }
  return offset;
 }
 void ClearRiser(PalacePath.SpanPiece s,int ankle,float sign){
  for(int pass=0;pass<3;pass++){
   float lift=SoleOffset(s,ankle,sign);
   if(lift<.0001f)break;
   ContactChain(ankle-2,posed[ankle]-new Vector2(0,lift),1,false);
  }
 }
 void PlantStairs(PalacePath.SpanPiece s){
  float sign=FacingLeft?-1:1;
  bool moving=clip==2;
  var front=BootGoal(s,11,sign,moving);
  var rear=BootGoal(s,19,sign,moving);
  if(float.IsInfinity(front.y)||float.IsInfinity(rear.y))return;
  float fade=Smooth((Mathf.Min(path.X-s.left,s.right-path.X)+89)/60);
  float drop=Mathf.Max(0,Mathf.Max(HipDrop(9,front),HipDrop(17,rear)))*fade;
  for(int i=0;i<posed.Length;i++)posed[i].y+=drop;
  ContactChain(9,front,fade,false);ContactChain(17,rear,fade,false);
  if(fade>=1){ClearRiser(s,11,sign);ClearRiser(s,19,sign);}
  else {
   // Blending back to the running pose changes both ankle rotations.
   // Settle on the lower boot without pinning the swinging leg.
   float support=Mathf.Max(SoleOffset(s,11,sign),SoleOffset(s,19,sign));
   if(!float.IsInfinity(support))for(int i=0;i<posed.Length;i++)posed[i].y-=support;
  }
 }
 void SetPhase(int next){
  ResetActor(index);phaseNo=turn=next;phase=actor.phases[next];
  state.foe=Mathf.CeilToInt(actor.hp*phase.threshold*.01f);
  bx=oldBX=sourceX=entryX=1230;px=lockX=720;enemyTime=-.22f;
 }
 void RigPanel(){
  PartControls();Looks();
  int from=clip/8*8;
  Box(45,241,572,675,ink);
  Text(actor.display,59,256,544,28,gold);
  for(int j=from;j<Mathf.Min(from+8,rig.clips.Length);j++){
   if(Btn(65,321+(j-from)*61,530,55,(j+1)+"   "+rig.clips[j].title,clip==j)){
    clip=j;clipClock=0;playlist=false;
   }
  }
  if(Btn(65,835,118,55,"−")){clip=from>0?from-8:rig.clips.Length-1;clipClock=0;playlist=false;}
  if(Btn(196,835,257,55,T("بازگشت به میدان"))){clip=-1;playlist=false;return;}
  if(Btn(467,835,128,55,"+")){clip=from+8>=rig.clips.Length?0:from+8;clipClock=0;playlist=false;}
  if(phase==null)return;
  Box(1514,244,369,495,ink);
  Text(T("اجرای فاز در میدان"),1524,260,349,26,gold);
  for(int j=0;j<actor.phases.Length;j++){
   var plan=actor.phases[j];int y=319+j*136;
   if(Btn(1528,y,340,58,plan.skillDisplay,j==phaseNo)){SetPhase(j);return;}
   Text(plan.display,1527,y+65,342,17,jade);
   Text(plan.threshold+"%     "+plan.wind.ToString("0.00")+" s     "+plan.power+" HP",1529,y+96,340,17,Color.white);
  }
 }
 void RigHUD(){
  if(story)return;
  bool compactHints=clip<0; if(compactHints)Box(560,70,728,62,ink);else Box(375,177,1170,49,ink);
  Text("F2  "+T("مفصل‌ها")+"    F3 / F6  "+T("حرکت")+"    F4  "+T("فاز بعد")+"    F7  "+T("نمای نزدیک")+"   F10  "+T("همهٔ حرکت‌ها")+"    F11  "+T(tour?"قطع گردش":"گردش نقش‌ها"),compactHints?562:376,compactHints?78:180,compactHints?724:1168,compactHints?16:21,jade);
  if(clip>=0){
   if(designs.Length>0)Text((Screen.height==1080?"1080p    ":"")+rig.design+(designs.Length>1?"      [    ]      "+(choice+1)+" / "+designs.Length:""),243,64,395,24,jade);
   if(walkthrough)Text("SPACE   "+T("ورود به میدان")+"       F12   "+T("توقف گردش"),680,122,750,22,jade);
   Box(664,57,792,64,ink);Text((clip+1)+" / "+rig.clips.Length+"     "+rig.clips[clip].title+"      ESC",665,65,790,26,gold);
  }
 }
}
