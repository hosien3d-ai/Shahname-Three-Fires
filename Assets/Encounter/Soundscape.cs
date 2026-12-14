using System;
using System.IO;

// Mono location recordings. The same gains, pan and movement events drive the player and capture.
internal sealed class Soundscape {
 internal const int Rate=24000, Beds=5, Count=21;
 internal const int Wind=0,Birds=1,Rain=2,Water=3,Fire=4;
 internal struct Voice {
  internal int id;
  internal float gain,pan,pitch;
  internal Voice(int id,float gain,float pan,float pitch=1){
   this.id=id;this.gain=gain;this.pan=pan;this.pitch=pitch;
  }
 }
 internal static void Read(Stream input,Action<int,float[]> accept){
  using(var r=new BinaryReader(input)){
   var pcm=new short[8192];
   var bytes=new byte[pcm.Length*2];
   if(r.ReadInt32()!=Rate)throw new InvalidDataException("Soundscape sample rate");
   for(int i=0;i<Count;i++){
    int n=r.ReadInt32();
    if(n<100||n>Rate*20||input.Length-input.Position<n*2)throw new InvalidDataException("Soundscape clip "+i);
    var data=new float[n];
    for(int offset=0;offset<n;offset+=pcm.Length){
     int count=Math.Min(pcm.Length,n-offset);
     int used=0;
     while(used<count*2){
      int read=r.Read(bytes,used,count*2-used);
      if(read==0)throw new EndOfStreamException();
      used+=read;
     }
     Buffer.BlockCopy(bytes,0,pcm,0,count*2);
     for(int j=0;j<count;j++)data[offset+j]=pcm[j]/32768f;
    }
    accept(i,data);
   }
   if(input.Position!=input.Length)throw new InvalidDataException("Unexpected audio data");
  }
 }
 internal readonly Voice[] loops=new Voice[Beds],hits=new Voice[8];
 readonly Voice[] goal=new Voice[Beds];
 internal int events;
 float x,y,pace,windTime,hammerTime,leafTime,clothTime,leaves,banner,forge,leafPan,clothPan,forgePan,wet,dirt;
 int lastRoom=-99,step,wood;
 bool grounded,climbing,rolling;
 readonly Random variation=new Random(8161);
 float Vary(float min,float max)=>min+(max-min)*(float)variation.NextDouble();
 float stairOrigin,stairSpan;
 internal void Stair(float origin,float span){stairOrigin=origin;stairSpan=span;}
 internal void StartFrame(){
  stairSpan=0;
  events=0;leaves=banner=forge=wet=dirt=0;
  for(int i=0;i<Beds;i++)goal[i]=new Voice(i,0,0);
 }
 internal void Bed(int id,float gain,float pan=0){
  if(gain>goal[id].gain)goal[id]=new Voice(id,gain,pan);
 }
 // Distances are in world pixels, with additional attenuation between decks.
 internal void Source(int id,float dx,float dy,float reach,float strength,bool affectsFloor=true){
  float t=Math.Max(0,1-(float)Math.Sqrt(dx*dx+dy*dy*1.55f)/reach);
  float pan=Math.Max(-.86f,Math.Min(.86f,dx/835));
  float level=strength*t*t*(3-2*t);
  if(id==14){if(level>leaves){leaves=level;leafPan=pan;}if(affectsFloor)dirt=Math.Max(dirt,level);return;}
  if(id==16){if(level>banner){banner=level;clothPan=pan;}return;}
  if(id==18){if(level>forge){forge=level;forgePan=pan;}return;}
  if(id==Water&&affectsFloor)wet=Math.Max(wet,level);
  Bed(id,level,pan);
 }
 internal void Room(int room,float px){
  Bed(Wind,room==3||room==4?.31f:.095f);
  if(room==0)Bed(Birds,.103f);
  if(room==1){
   Source(Fire,1692-px,0,1440,.79f);Source(Fire,519-px,0,870,.35f);
   Source(18,1160-px,0,1750,.85f);
  }
  if(room==2){
   Source(Fire,1245-px,0,1580,.72f);Source(Fire,296-px,0,1010,.21f);
  }
  if(room==4)Bed(Rain,.57f);
 }
 void Hit(int id,float gain,float pan=0,float pitch=1){
  if(gain>.001f&&events<hits.Length)hits[events++]=new Voice(id,gain,pan,pitch);
 }
 internal void Reset(){lastRoom=-99;events=0;Array.Clear(loops,0,Beds);}
 internal void Tick(float dt,int room,float px,float py,bool onFloor,bool climb,bool roll){
  dt=Math.Min(dt,.1f);
  windTime+=dt;
  for(int i=0;i<Beds;i++){
   float ease=1-(float)Math.Exp(-dt*(i==Wind||i==Birds?2:7));
   float gain=goal[i].gain;
   if(i==Wind)gain*=.88f+.12f*(float)Math.Sin(windTime*1.2f);
   loops[i]=new Voice(i,loops[i].gain+(gain-loops[i].gain)*ease,loops[i].pan+(goal[i].pan-loops[i].pan)*ease);
  }
  float dx=Math.Abs(px-x),dy=Math.Abs(py-y);
  bool warp=room!=lastRoom||dx>110||dy>130;
  if(warp){pace=0;hammerTime=1.25f;leafTime=.52f;clothTime=.28f;}
  else{
   if((hammerTime-=dt)<=0&&forge>.06f){Hit(18,.17f*forge,forgePan,Vary(.75f,1.01f));hammerTime=Vary(.74f,2.64f);}
   if((leafTime-=dt)<=0&&leaves>.04f){Hit(14+variation.Next(2),.23f*leaves,leafPan,Vary(.64f,1.12f));leafTime=Vary(.53f,2.24f);}
   if((clothTime-=dt)<=0&&banner>.04f){Hit(16+variation.Next(2),.24f*banner,clothPan,Vary(.71f,.98f));clothTime=Vary(1.1f,3.5f);}
   if(roll&&!rolling)Hit(16,.36f,0,.81f);
   if(!climb&&!climbing&&grounded!=onFloor){
    pace=0;
    if(onFloor){Hit(5+variation.Next(6),.39f,0,.78f);Hit(20,.20f,0,.84f);}
    else Hit(17,.14f);
   }else if(climb){
    if(!climbing)pace=48;
    pace+=dy;
    if(pace>=90){pace-=90;Hit(11+(wood++%3),.393f,0,Vary(.84f,1.1f));}
   }else if(onFloor&&!roll&&dx>.01f){
    bool strike;
    int leg;
    if(stairSpan>0){
     int cell=(int)Math.Floor((px-stairOrigin)/stairSpan);
     strike=cell!=(int)Math.Floor((x-stairOrigin)/stairSpan);
     leg=cell&1;pace=0;
    }else{
     if(climbing||pace==0)pace=68;
     pace+=dx;
     const float stride=92*5/4.4f;
     strike=pace>=stride;
     if(strike)pace-=stride;
     leg=step%2;
    }
    if(strike){
     step++;
     float effort=Math.Min(1,dx/Math.Max(.01f,dt*430));
     float damp=Math.Min(1,wet+loops[Rain].gain);
     Hit(5+leg+2*((step/2+variation.Next(2))%3),(.18f+.136f*effort)*(1-.22f*damp),leg==1?.062f:-.062f,Vary(.83f,1.02f));
     if(damp>.10f)Hit(19,damp*.163f,0,Vary(.92f,1.14f));
     else if(dirt>.15f)Hit(20,.10f*dirt,0,Vary(.74f,.94f));
     if(step%3==0)Hit(16+variation.Next(2),.079f*effort,0,Vary(.92f,1.21f));
    }
   }else pace=0;
  }
  lastRoom=room;x=px;y=py;grounded=onFloor;climbing=climb;rolling=roll;
 }
}
