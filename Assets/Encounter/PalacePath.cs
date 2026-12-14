using System;
using System.Collections.Generic;

// All routes share one pixel space. Each pair is an authored x,y point in 10px units.
// Vertical links are ladders. A short horizontal break is a jump, not a floor.
internal sealed class PalacePath {
 internal const int Span=12840, Start=1920, End=Start+5*Span, Width=End+1920;
 internal readonly struct SpanPiece {
  public readonly int left,right,y0,y1,zone;
  internal SpanPiece(int x,int y,int u,int v,int z){
   left=Math.Min(x,u);right=Math.Max(x,u);zone=z;
   y0=x<u?y:x>u?v:Math.Min(y,v);y1=x<u?v:x>u?y:Math.Max(y,v);
  }
  public bool Ladder=>left==right;
  internal int Treads=>(int)Math.Ceiling(Math.Abs(y1-y0)/10f);
  // Share the planted-foot interval with the sound mixer. Limit the climb
  // per stride on steep flights, and skip multiple treads on shallow ones.
  internal float StepSpan {
   get{
    float tread=(right-left)/(float)Treads;
    return tread>75?tread/(float)Math.Ceiling(tread/66):tread*Math.Min(4,Math.Max(1,(int)Math.Round(57/tread)));
   }
  }
  internal float TreadY(int i)=>y0+(y1-y0)*(i+.5f)/Treads;
  internal float Surface(float x){
   if(y0==y1||x<=left)return y0;
   if(x>=right)return y1;
   return TreadY(Math.Min(Treads-1,(int)((x-left)*Treads/(right-left))));
  }
  public float At(float x)=>left==right?y0:y0+(y1-y0)*((x-left)/(right-left));
  public bool Contains(float x)=>left-.05f<=x&&x<=right+.05f;
 }
 internal readonly List<SpanPiece> Pieces=new List<SpanPiece>();
 internal readonly int[] Base=new int[6];
 public bool Active{get;private set;}
 public float X,Y,CameraX,CameraY;
 public int Section=>Math.Max(1,Math.Min(5,1+(int)(X-Start)/Span));
 public bool Grounded{get;private set;}
 int ladder=-1;
 // Give the player a short grace period to jump after leaving a lip.
 float grace;
 public bool CanJump=>Grounded||grace>0;
 public bool Climbing=>ladder>=0;
 float safeX,safeY;
 public int Recoveries{get;private set;}
 readonly bool[] bridges;
 readonly float[][] pierFeet;
 readonly RainStrip[] rainRoof;
 readonly byte[] openSides;
 readonly SpanPiece channel;
 readonly struct Spillway {
  internal readonly float x,top,depth;
  internal Spillway(PalacePath path,SpanPiece beam,float center){
   x=center;top=beam.y0+57;
   depth=path.Landing(x,beam.y0)-top;
   if(beam.zone==0||!beam.Contains(x)||float.IsInfinity(depth)||depth<=0)
    throw new InvalidOperationException("Spillway without catchment");
  }
 }
 readonly Spillway gardenSpill,cistern;
 public PalacePath(){
  int y=735;
  Pieces.Add(new SpanPiece(0,y,Start,y,1));
  // Portico and optional roof
  Base[0]=y;
  y=Route(1,Base[0]-1260,26,126, 142,126, 192,104, 231,104, 246,96, 314,96, 330,88, 375,88, 392,88, 502,88, 565,118, 630,118, 682,140, 792,140, 886,140, 886,92, 990,92, 1020,80, 1076,80, 1092,88, 1140,88, 1192,112, 1310,112);
  Route(1,Base[0]-1260,565,118, 565,62, 629,62, 644,54, 712,54, 726,62, 790,62, 790,140);
  // Aqueduct and low road
  Base[1]=y;
  y=Route(2,Base[1]-1020,26,102, 135,102, 208,76, 290,76, 308,64, 364,64, 382,54, 462,54, 480,62, 561,62, 580,54, 660,54, 680,60, 765,60, 785,68, 848,68, 919,105, 1012,105, 1098,132, 1180,132, 1220,110, 1310,110);
  Route(2,Base[1]-1020,135,102, 135,157, 321,157, 380,131, 500,131, 585,162, 714,162, 770,136, 919,136, 919,105);
  // Switchback terraces
  Base[2]=y;
  y=Route(3,Base[2]-1620,26,162, 169,162, 237,145, 433,145, 498,160, 637,160, 637,99, 550,99, 532,94, 457,94, 437,86, 349,86, 277,86, 277,36, 383,36, 399,28, 471,28, 488,36, 663,36, 738,62, 843,62, 920,110, 1026,110, 1026,58, 1104,58, 1120,47, 1170,47, 1230,73, 1310,73);
  Route(3,Base[2]-1620,738,62, 738,158, 951,158, 1026,158, 1026,110);
  // Cistern loops
  Base[3]=y;
  y=Route(4,Base[3]-980,26,98, 165,98, 222,71, 300,71, 368,38, 504,38, 521,29, 587,29, 601,37, 698,37, 742,62, 742,128, 607,128, 542,124, 433,124, 433,174, 802,174, 899,131, 1014,131, 1014,75, 1120,75, 1182,101, 1310,101);
  Route(4,Base[3]-980,300,71, 300,124, 433,124);
  Route(4,Base[3]-980,742,62, 836,62, 855,50, 922,50, 939,62, 1014,75);
  // Three forks to the forge
  Base[4]=y;
  y=Route(5,Base[4]-1300,26,130, 133,130, 215,91, 291,91, 291,39, 402,39, 422,32, 488,32, 558,74, 652,74, 652,145, 758,145, 775,154, 863,154, 928,101, 1019,101, 1019,46, 1106,46, 1124,54, 1191,54, 1254,98, 1310,98);
  Route(5,Base[4]-1300,215,91, 215,160, 369,160, 456,128, 558,128, 558,74);
  Route(5,Base[4]-1300,652,74, 735,74, 751,65, 810,65, 826,62,928,62,928,101);
  Route(5,Base[4]-1300,1019,101, 1019,163, 1164,163,1254,140,1254,98);
  Base[5]=y;
  Pieces.Add(new SpanPiece(End,y,Width,y,5));
  // Short service stair between the aqueduct outlet and the upper arcade.
  // Unlike the deliberately broken spans, both lips share a walkable flight.
  channel=LinkChannel(3,31170);
  gardenSpill=new Spillway(this,channel,channel.right-180);
  // Centre the bronze scupper in the first clear bay, away from the ladder.
  var beam=Pieces.Find(s=>s.zone==4&&s.left==46250&&s.right==47600&&s.y0==s.y1);
  int supports=Bays(beam);
  cistern=new Spillway(this,beam,(PierX(beam,0,supports)+PierX(beam,1,supports))*.5f);
  ConnectLevels();
  openSides=new byte[Pieces.Count];
  for(int i=0;i<Pieces.Count;i++)openSides[i]=OpenSides(Pieces[i]);
  bridges=new bool[Pieces.Count];
  // Static geometry is final after ConnectLevels. Resolve support and shelter
  // queries once, even when the camera repeatedly crosses a region boundary.
  pierFeet=new float[Pieces.Count][];
  rainRoof=RainRoof();
  for(int i=0;i<Pieces.Count;i++){
   var s=Pieces[i];
   if(s.Ladder)continue;
   bridges[i]=HasLowerRoute(s);
   if(!bridges[i]||s.y0!=s.y1)continue;
   int bays=Bays(s);
   pierFeet[i]=new float[bays+1];
   for(int j=0;j<=bays;j++)pierFeet[i][j]=Landing(PierX(s,j,bays),s.y0);
  }
 }
 // Resolve both ends from the authored deck lips. A shared left X alone is ambiguous
 // in stacked routes. Contact, navigation, water and the map all use the same spans.
 SpanPiece LinkChannel(int zone,int lip){
  var source=Pieces.Find(s=>s.zone==zone&&s.right==lip&&s.left<lip-260&&s.y0==s.y1);
  var next=Pieces.Find(s=>s.zone==zone&&!s.Ladder&&s.left>lip&&s.left<=lip+200&&Math.Abs(s.y0-source.y1)<=120);
  if(source.zone==0||next.zone==0)throw new InvalidOperationException("Unconnected aqueduct at "+lip);
  Pieces.Add(new SpanPiece(lip,source.y1,next.left,next.y0,zone));
  return source;
 }
 int Route(int zone,int origin,params int[] points){
  int offset=Start+(zone-1)*Span-260;
  for(int n=2;n<points.Length;n+=2){
   int x=offset+10*points[n-2],u=offset+10*points[n];
   if(x!=u&&Math.Abs(x-u)<=200)continue;
   Pieces.Add(new SpanPiece(x,origin+10*points[n-1],u,origin+10*points[n+1],zone));
  }
  return origin+10*points[points.Length-1];
 }
 // Mid-route crossings connect existing decks. Both ends are validated against
 // the same solids as the movement solver, including on map arrival.
 static readonly int[] crossings={8690,18840,33370,45020,55540};
 void ConnectLevels(){
  for(int i=0;i<crossings.Length;i++){
   int x=crossings[i];
   var landings=new List<int>();
   foreach(var floor in Pieces){
    if(floor.Ladder||floor.y0!=floor.y1||x-floor.left<60||floor.right-x<60)continue;
    landings.Add(floor.y0);
   }
   if(landings.Count<2)throw new InvalidOperationException("Missing landing at "+x);
   landings.Sort();
   int previous=int.MinValue;
   foreach(int level in landings){
    if(previous!=int.MinValue&&previous<level)Pieces.Add(new SpanPiece(x,previous,x,level,i+1));
    previous=level;
   }
  }
 }
 // Project the actual collision routes into the travel panel. The map is
 // schematic vertically, so picking happens in map pixels, not world pixels.
 internal readonly struct TravelMap {
  readonly int zone,origin,top;
  readonly float scaleY;
  readonly List<SpanPiece> pieces;
  internal TravelMap(List<SpanPiece> source,int area){
   zone=area+1;origin=Start+area*Span;pieces=source;
   int min=int.MaxValue,max=int.MinValue;
   foreach(var s in source)if(s.zone==area+1&&s.left>=Start&&s.right<=End){
    min=Math.Min(min,Math.Min(s.y0,s.y1));max=Math.Max(max,Math.Max(s.y0,s.y1));
   }
   top=min;scaleY=176f/Math.Max(1,max-min);
  }
  internal bool Includes(SpanPiece s)=>s.zone==zone&&s.left>=Start&&s.right<=End;
  internal float U(float x)=>469+(x-origin)*982/Span;
  internal float V(float y)=>549+(y-top)*scaleY;
  internal bool Pick(float u,float v,out float x,out float y){
   float best=18*18;
   x=y=0;
   foreach(var s in pieces){
    if(!Includes(s)||s.Ladder)continue;
    float dx=U(s.right)-U(s.left),dy=V(s.y1)-V(s.y0);
    float a=u-U(s.left),b=v-V(s.y0);
    float t=Limit((a*dx+b*dy)/(dx*dx+dy*dy));
    float dist=(a-t*dx)*(a-t*dx)+(b-t*dy)*(b-t*dy);
    if(dist>=best)continue;
    best=dist;
    x=Math.Max(s.left+42,Math.Min(s.right-42,s.left+t*(s.right-s.left)));
    y=s.At(x);
   }
   return best<18*18;
  }
 }
 internal TravelMap Map(int area)=>new TravelMap(Pieces,area);
 internal const int DoorInset=262;
 internal static float DoorShade(float t)=>t*t*(3-2*t);
 int Left=>Start+(Section-1)*Span;
 int Right=>Left+Span;
 float CameraLimit(float x)=>Math.Max(Left,Math.Min(Right-1920,x));
 public int DoorSide {
  get{
   if(!Active||!Grounded||Climbing)return 0;
   if(Math.Abs(X-Left-DoorInset)<=170&&Math.Abs(Y-Base[Section-1])<2)return -1;
   if(Math.Abs(X-Right+DoorInset)<=170&&Math.Abs(Y-Base[Section])<2)return 1;
   return 0;
  }
 }
 // Crossing is explicit. An arrival is also a safe, grounded respawn and a
 // hard camera cut. Never interpolate through the material of another zone.
 public void Arrive(bool forward){
  int edge=forward?0:5;
  Visit(Start+edge*Span+(forward?DoorInset:-DoorInset),Base[edge]);
 }
 public bool UseDoor(out int town){
  town=-1;
  int side=DoorSide;
  if(side==0)return false;
  int edge=side>0?Section:Section-1;
  if(edge==0||edge==5)town=edge==0?0:1;
  else Visit(Start+edge*Span+side*DoorInset,Base[edge]);
  return true;
 }
 internal void Visit(float x,float y){
  Enter(true,960,0);
  X=safeX=x;Y=level=safeY=y;
  CameraX=CameraLimit(X-960);CameraY=Y-735;
 }
 public void Enter(bool forward,float screenX,float height){
  look=climbLook=0;airborne=false;launch=0;
  Active=true;grace=0;Grounded=height<=0;ladder=-1;Recoveries=0;
  CameraX=forward?0:Width-1920;
  safeX=X=CameraX+screenX;
  safeY=forward?735:Base[5];
  level=safeY;CameraY=safeY-735;Y=safeY-height;
 }
 public void Exit(){Active=false;ladder=-1;}
 int Nearby(int direction){
  if(Climbing)return ladder;
  if(!Grounded)return -1;
  for(int i=0;i<Pieces.Count;i++){
   var s=Pieces[i];if(!s.Ladder||Math.Abs(s.left-X)>54)continue;
   if(direction>=0&&Math.Abs(s.y1-Y)<32||direction<=0&&Math.Abs(s.y0-Y)<32)return i;
  }
  return -1;
 }
 public bool AtLadder()=>Nearby(0)>=0;
 internal bool CanClimb(int direction)=>Nearby(direction)>=0;
 // Read the actual end of this flight, including the two exits of a
 // stacked ladder. Use the same authored heights as Route.
 internal int LandingDeck(int direction){
  int index=Nearby(direction);
  if((Section!=3&&Section!=4)||index<0)return -1;
  var flight=Pieces[index];
  int origin=Section==4?Base[3]-980:Base[2]-1620;
  return ((direction>0?flight.y0:flight.y1)-origin)/10;
 }
 internal bool CanLeaveJunction(int side){
  if(!Grounded||side==0||!CanClimb(1)||!CanClimb(-1))return false;
  // Continue past the grab radius only where a real landing extends.
  foreach(var s in Pieces){
   if(s.zone!=Section||s.Ladder||!s.Contains(X)||!s.Contains(X+side*60))continue;
   if(Math.Abs(s.At(X)-Y)<1)return true;
  }
  return false;
 }
 public bool Climb(int direction,float dt){
  if(!Climbing&&direction==0)return false;
  bool starting=!Climbing;
  ladder=Nearby(direction);
  if(!Climbing)return false;
  var s=Pieces[ladder];
  grace=0;
  if(starting)Y=direction>0?s.y1:s.y0;
  X=s.left;Y-=direction*310*dt;Grounded=false;
  if(Y<=s.y0||Y>=s.y1){
   Y=Math.Max(s.y0,Math.Min(s.y1,Y));ladder=-1;Grounded=true;
   safeX=X;safeY=Y;
  }
  Follow(dt,0,Climbing?-direction:0);return true;
 }
 public void Move(float delta,float dt,ref float velocity){
  // Substeps keep fast rolls from skipping narrow ledges.
  int count=Math.Max(1,(int)Math.Ceiling(dt*120));
  float tick=dt/count,origin=X;
  int min=Left+100,max=Right-100;
  if(velocity>0)grace=0;
  for(int n=0;n<count;n++){
   X=Math.Min(max,Math.Max(min,origin+delta*((n+1f)/count)));
   bool walking=Grounded&&velocity<=0;
   velocity-=1990*tick;
   float next=Y-velocity*tick;
   float hit=float.PositiveInfinity;
   foreach(var s in Pieces){
    if(s.Ladder||!s.Contains(X))continue;
    float floor=s.At(X);
    if((walking&&Math.Abs(Y-floor)<=12)||(velocity<=0&&Y<=floor&&next>=floor))hit=Math.Min(hit,floor);
   }
   Grounded=hit<float.PositiveInfinity;
   if(Grounded){Y=hit;velocity=0;safeX=X;safeY=Y;grace=.09f;}
   else{Y=next;grace-=tick;}
   if(Y>safeY+1280){
    X=safeX;Y=safeY;velocity=0;Grounded=true;CameraY=safeY-735;
    if(Balanced){
     CameraX=CameraLimit(X-960);look=climbLook=0;level=Y;launch=0;airborne=false;
    }
    Recoveries++;break;
   }
  }
  Follow(dt,X-origin,0,velocity);
 }
 // Filter changes of direction separately from the tracking spring. Ease
 // the lead out at thresholds so the entry camera still lands on the jamb.
 // The 270px travel framing scales the whole walkable plane. Physics,
 // step IK and door alignment keep using the original world coordinates.
 internal bool Balanced=false;
 internal const float TravelHeight=270;
 internal float TravelZoom=>Balanced?TravelHeight/Scale:1;
 internal float TravelOffsetX {
  get {
   // Retain the arrival jamb at its authored inset on either edge.
   const float band=600;
   float right=DoorShade(Limit(1-(Right-1920-CameraX)/band));
   float left=DoorShade(Limit(1-(CameraX-Left)/band));
   float pivot=960+(960-DoorInset)*(right-left);
   return pivot*(1-TravelZoom);
  }
 }
 internal float TravelOffsetY=>735*(1-TravelZoom);
 float departure,landing,level;
 int launch;
 bool airborne;
 void FollowBalanced(float dt,float travel,float velocity,float verticalIntent){
  if(dt<=0)return;
  float zoom=TravelZoom;
  bool supported=Grounded||Climbing;
  if(!supported&&!airborne){
   launch=Math.Sign(travel);departure=X;landing=level;
   float gap=480;
   if(launch!=0)foreach(var s in Pieces){
    if(s.Ladder||s.zone!=Section)continue;
    if(s.Contains(X)&&Math.Abs(s.At(X)-level)<12)departure=launch>0?s.right:s.left;
    float distance=launch>0?s.left-X:X-s.right;
    float h=launch>0?s.y0:s.y1;
    if(distance<=0||distance>=gap||Math.Abs(h-level)>205)continue;
    gap=distance;landing=h;
   }
  }
  airborne=!supported;
  if(supported)level=Y;
  if(Climbing)launch=0;
  float room=Limit((Math.Min(X-Left,Right-X)-530)/950f);
  float speed=Math.Max(-1,Math.Min(1,travel/(430*dt)));
  look+=(speed*260/zoom*room-look)*(1-(float)Math.Exp(-4.3f*dt));
  float center=X+look;
  if(launch!=0){
   float away=(X-departure)*launch*zoom;
   float overflow=(center-departure)*launch*zoom-782;
   float correction=overflow<=-70?0:overflow>=70?overflow:(overflow+70)*(overflow+70)/280;
   center-=launch*correction*(1-DoorShade(Limit((away-885)/490)))/zoom;
   // Takeoff can precede the lip by more than 96px. Only discard a
   // cancelled crossing after the traveller regains support.
   if(away>1380||(supported&&away< -96))launch=0;
  }
  float target=CameraLimit(center-960);
  CameraX=CameraLimit(CameraX+(target-CameraX)*(1-(float)Math.Exp(-10.5f*dt)));
  climbLook+=(verticalIntent*61-climbLook)*(1-(float)Math.Exp(-5.6f*dt));
  float height=supported?Y:level+(landing-level)*DoorShade(Limit((310-velocity)/670))+.095f*Math.Min(0,Y-level+66);
  CameraY+=(height-735+climbLook-CameraY)*(1-(float)Math.Exp(-(supported?5.6f:6)*dt));
  if(airborne)CameraY=Math.Max(CameraY,Y-735-281/zoom);
 }
 Sprite screenDraw,farDraw,nearDraw;
 float planeX,planeY,planeZ,distantX,distantY;
 internal const float DistantZoom=1.04f+.32f*(1.25f-.898f);
 void DrawDistant(string key,float x,float y,float w,float h,float u,float v,float sw,float sh,float alpha){
  screenDraw(key,960+(x-960)*DistantZoom+distantX,540+(y-540)*DistantZoom+distantY,w*DistantZoom,h*DistantZoom,u,v,sw,sh,alpha);
 }
 void DrawNear(string key,float x,float y,float w,float h,float u,float v,float sw,float sh,float alpha){
  x=planeX+x*planeZ;y=planeY+y*planeZ;w*=planeZ;h*=planeZ;
  if(x>=1920||y>=1080||x+w<=0||y+h<=0)return;
  screenDraw(key,x,y,w,h,u,v,sw,sh,alpha);
 }

 float look,climbLook;
 void Follow(float dt,float travel,float verticalIntent=0,float velocity=0){
  if(Balanced){FollowBalanced(dt,travel,velocity,verticalIntent);return;}
  float room=Limit((Math.Min(X-Left,Right-X)-530)/950f);
  float speed=dt>0?Math.Max(-1,Math.Min(1,travel/(dt*430))):0;
  look+=(speed*138*room-look)*(1-(float)Math.Exp(-4.1f*dt));
  climbLook+=(verticalIntent*61-climbLook)*(1-(float)Math.Exp(-5.6f*dt));
  float target=CameraLimit(X-960+look);
  CameraX=CameraLimit(CameraX+(target-CameraX)*(1-(float)Math.Exp(-10*dt)));
  float vertical=(Grounded||Climbing?Y:Math.Max(safeY,Y-140))-735+climbLook;
  CameraY+=(vertical-CameraY)*(1-(float)Math.Exp(-(Grounded||Climbing?8:2.5f)*dt));
 }
 // Emit the same visible pieces to Unity and the offline layout check.
 // Destination and source rectangles use top-left origins.
 internal delegate void Sprite(string key,float x,float y,float w,float h,float u,float v,float sw,float sh,float opacity);
 static float Limit(float x)=>Math.Max(0,Math.Min(1,x));
 public float Scale=>216;
 public double Seconds;
 float T=>(float)Seconds;
 static float Wave(float x)=>(float)Math.Sin(x);
 static float Wrap(float v,float w)=>v-w*(float)Math.Floor(v/w);
 static void Light(Sprite d,float x,float y,float w,float h,float a,bool cold=false){
  d("LiveFx",x-w/2,y-h/2,w,h,769,cold?257:1,254,254,a);
 }
 // Tint is scoped to a single synchronous sprite emission. No material clones.
 internal float Red=1,Green=1,Blue=1;
 void Lit(Sprite d,int rgb,string key,float x,float y,float w,float h,float a=1,float u=0,float v=0,float sw=1,float sh=1){
  if(a<=0||x+w<0||x>1920||y+h<0||y>1080)return;
  Red=(rgb>>16&255)/255f;Green=(rgb>>8&255)/255f;Blue=(rgb&255)/255f;
  d(key,x,y,w,h,u,v,sw,sh,Limit(a));
  Red=Green=Blue=1;
 }
 static int RGB(float r,float g,float b)=>(int)(Limit(r)*255)<<16|(int)(Limit(g)*255)<<8|(int)(Limit(b)*255);
 // Approximate cylindrical shading once when the column texture is decoded.
 // left/right are the actual opaque silhouette of this scanline, including the capital.
 internal static int Limestone(int x,int y,int left,int right,byte r,byte g,byte b){
  float u=(x-left)/(float)Math.Max(1,right-left);
  float edge=Limit(1-Math.Min(x-left,right-x)/9f);
  float occlusion=.58f+.42f*Limit((862-y)/62f);
  // A neutral, directional stone response. The gate supplies the local key colour.
  float light=occlusion*(.98f-.32f*u+.23f*edge*edge);
  float luma=(r+2*g+b)/1020f;
  float stone=light*(luma*1.35f-.095f);
  float sky=u*(.036f+.12f*edge);
  float rim=(1-u)*edge*.32f;
  return RGB(stone+rim,stone*.968f+sky*.52f+rim*.48f,stone*.92f+sky+rim*.12f);
 }
 // Neutralise the baked desert sunlight before the regional tint. Recesses
 // keep contrast. Sky fill catches the crown, the plinth sits in ground shade.
 internal static int CarvedStone(int x,int y,byte r,byte g,byte b){
  float u=x/393f,v=y/852f;
  float lum=(r+2*g+b)/1020f;
  float light=(lum*1.30f-.19f)*(.7f+.28f*u+.14f*(1-v));
  float foot=Limit((v-.88f)*8.33f);
  light*=1-.38f*foot*foot;
  float sky=(1-u)*(.13f-.09f*v);
  float sun=Limit((u-.65f)*2.86f)*(1-foot)*lum;
  return RGB(light+.12f*sun,light+.045f*sun+sky*.35f,light+sky);
 }
 void Shade(Sprite d,float cx,float cy,float w,float h,float a){
  Lit(d,0x0a0811,"LiveFx",cx-w/2,cy-h/2,w,h,a,769,257,254,254);
 }
 void Contact(Sprite d,float x,float y,float w,float direction,float weight=1){
  Shade(d,x+direction*w*.51f,y+6,w*3.2f,38,weight*.88f);
  Shade(d,x+direction*w*.77f,y+8,w*2.05f,23,weight*.64f);
  Shade(d,x,y+3,w*1.74f,21,weight);
  Shade(d,x,y,w*1.45f,10,weight);
  Lit(d,0x120b15,"LiveFx",x-w*.43f,y-1,w*.86f,4,.43f*weight,790,535,30,30);
 }
 static float Flicker(float t)=>.78f+.09f*Wave(t*7.3f)+.072f*Wave(t*13.7f)+.044f*Wave(t*22.2f);
 static readonly int[] Rock={0x928880,0x8996b1,0x7995af,0xb49287,0xe0915c,0x9487a3,0xd49262};
 // Both uprights receive the same skylight and fire, with falloff across the opening.
 static int Blend(int a,int b,float t){
  int r=(int)((a>>16)*(1-t)+(b>>16)*t);
  int g=(int)(((a>>8)&255)*(1-t)+((b>>8)&255)*t);
  return r<<16|g<<8|(int)((a&255)*(1-t)+(b&255)*t);
 }
 // Both sides of each lintel share the same incident key and coloured bounce.
 static readonly int[] GateKey={0x887e7a,0x787c89,0x978985,0x8e6a58,0xa67655,0xc59171};
 static readonly int[] GateFill={0x777686,0x5a6d82,0x9a7c70,0x996946,0x947165,0xd69e73};
 static int GateTone(int n,float side=0)=>Blend(GateKey[n],GateFill[n],.5f+side*.45f);
 void Post(Sprite d,float x,float y,float width,float height,int tone){
  Lit(d,tone,"BullColumn",x-width/2,y-height,width,height,1,0,0,232,858);
 }
 void Flame(Sprite d,float x,float y,float size,float seed=0,float wind=0){
  if(x< -size*2||x>1920+size*2||y<0||y>1080+size)return;
  float t=T+size*.713f+seed;
  float power=Flicker(t);
  float height=size*(.96f+.14f*power+.07f*Wave(t*4.2f));
  float drift=wind*(.74f+.26f*Wave(t*3));
  for(int j=0;j<3;j++){
   float p=Wrap(t*.41f+j/3f,1);
   float w=size*(.62f+1.16f*p);
   float sx=x+size*p*(drift*1.95f+.17f*Wave(t*1.7f+j*2.1f));
   Lit(d,0x31282a,"LiveFx",sx-w*.5f,y-size*(1.23f+1.56f*p),w,w*1.14f,.36f*Wave(p*3.14159f),1,513,766,254);
  }
  Light(d,x,y-height*.33f,size*3.9f,size*3.55f,power*.64f);
  Light(d,x,y-8,size*1.82f,size*.51f,power*.91f);
  int i=(int)(t*23)&31;
  // Additional rear tongues rise out of phase behind the white-hot core.
  int back=(int)(t*17+12)&31;
  d("LiveFx",x-size*.40f+drift*size*.41f,y-height*1.21f,size*.83f,height*1.22f,back%8*96,back/8*128,96,128,.42f);
  for(int j=0;j<8;j++){
   float lift=1-(j+.5f)*.125f;
   float lean=lift*lift*size*(drift+.054f*Wave(t*4.7f));
   d("LiveFx",x-size*.477f+lean,y-height+j*height*.125f,size*.954f,height*.125f+.35f,i%8*96,i/8*128+j*16,96,16,.98f);
  }
  for(int j=0;j<8;j++){
   float p=Wrap(t*(.48f+j*.077f)+j*.617f,1);
   float a=(1-p)*Limit(p*7);
   float sx=x+size*(p*drift*1.9f+.28f*Wave(j*13.4f)+.11f*Wave(7*p+j));
   float sy=y-size*(.18f+(1.35f+.09f*j)*p);
   Light(d,sx,sy,8,17,a);
   Lit(d,p<.5f?0xffe984:0xff6b21,"LiveFx",sx-1,sy-1,1.7f,2+p*2,a,930,540,8,8);
  }
 }
 // Clouds use the distant scenery transform. The mask restores the unmoving
 // tree, arch and tower over the two streams. Never displace the sky plate.
 void MoonWindow(Sprite d,float x,float y,float sx,float sy){
  float l=x+128*sx,top=y+72*sy;
  // Inset the base and the mask by different amounts. The outer texel
  // otherwise samples the black gutter while the camera crosses a pixel.
  d("MoonFx",l+3*sx,top+3*sy,274*sx,214*sy,5,703,274,214,1);
  CloudLayers(d,4,x,y,sx,sy);
  d("MoonFx",l+sx,top+sy,278*sx,218*sy,289,701,278,218,1);
  // Remove the painted orange flame underneath the existing live hall flame.
  d("MoonFx",x+989*sx,y+72*sy,186*sx,200*sy,880,700,186,200,1);
  // Occlude the warm base with the actual carved petals, in both the room and route.
  Flame(d,x+1083*sx,y+270*sy,158*sy);
  d("MoonFx",x+989*sx,y+256*sy,186*sx,28*sy,880,904,186,28,1);
  for(int i=0;i<SmallBowls.Length;i++){
   var b=SmallBowls[i];
   float h=b.size*sy,ax=x+b.x*sx,ay=y+b.y*sy;
   int f=(int)(T*(19+i)+i*11)&31;
   float pulse=Flicker(T+i*4);
   Light(d,ax,ay-h*.26f,h*2.8f,h*2.6f,.58f*pulse);
   float width=h*.92f;
   d("LiveFx",ax-width/2,ay-h,width,h+1,(f%8)*96,(f/8)*128,96,128,.95f);
  }
  for(int i=0;i<FarWater.Length;i++){
   var fall=FarWater[i];
   float ax=x+fall.x*sx,ay=y+fall.y*sy,h=fall.h*sy;
   float phase=Wrap(-T*(301+i*47)+136*i,512);
   Lit(d,0xa6c8fa,"LiveFx",ax,ay,fall.w*sx,h,.64f,1025,phase,94,462);
   Light(d,ax+fall.w*sx*.5f,ay+h,71,32,.34f+.09f*Wave(5*T+i),true);
  }
 }
 static readonly (int x,int y,int size)[] SmallBowls={
  (740,414,29),(952,399,39),(1195,398,25),(1337,403,35),(919,533,28),(947,501,17)
 };
 static readonly (int x,int y,int w,int h)[] FarWater={
  (364,410,15,46),(343,486,19,60),(1505,375,12,68),(1499,445,13,42)
 };

 void MoonFlame(Sprite d,float x,float rim,float seed){
  if(x< -196||x>2116||rim<0||rim>1290)return;
  float t=T+107*.713f+seed,power=Flicker(t);
  float h=169+8*Wave(t*3.6f)+11*Wave(t*2.1f);
  Light(d,x,rim-46,387,356,.59f*power,true);
  Light(d,x,rim+2,221,49,.92f*power,true);
  // A slower, fainter filament behind the body breaks up the cycle.
  for(int i=0;i<2;i++){
   int f=(int)(t*(i==0?17:24))&31;
   float w=i==0?127:151;
   d("MoonFx",x-w*.5f,rim-h+1,w,h,2+(f%8)*148,2+(f/8)*174,144,170,i==0?.34f:.98f);
  }
  for(int i=0;i<5;i++){
   float age=Wrap(t*(.48f+.062f*i)+i*.61f,1);
   float u=x+34*Wave(i*7.8f+age*3)+age*18*Wave(t*2.1f+i);
   Light(d,u,rim-19-164*age,7,14,.85f*Wave(age*3.14159f),true);
  }
 }
 // Sky texels come from each location's own plate. Work in physical pixels
 // until projection (the Alborz sheet is 1920 px in a 2172-unit crop).
 static readonly (int left,int width,int height,int cycle,int u,int v,int speed)[] Banks={
  (578,732,240,590,2,2,19),(418,1500,118,1278,2,490,32),(493,612,156,509,740,2,14)
 };
 // Atlas windows are in the same scene coordinates as the fixed stones.
 // Each independent density field has a clear horizontal guard and its own period.
 internal static readonly string[] Weather={"SkyRays","SkySquall","SkyEmber","SkyCopper","SkySilver"};
 static readonly (int l,int top,int w,int h,int cycle,int lines,int period,float frame,float far,float middle,float near)[] WeatherBoxes={
  (578,0,732,240,1472,350,1480,1012.479f,-11,-24,-19),
  (418,0,1500,118,1904,238,2310,3031.623f,9,34,23),
  (492,0,636,232,1280,270,1230,854.770f,-7,-18,-25),
  (419,53,285,112,554,154,554,383.034f,4.6f,12,16),
  (128,72,280,220,692,264,692,376.314f,5.6f,14,21)
 };
 void CloudLayers(Sprite draw,int region,float x,float y,float sx,float sy){
  var box=WeatherBoxes[region];
  float left=x+box.l*sx,top=y+box.top*sy;
  if(left>1920||left+box.w*sx<0)return;
  string key=Weather[region];
  float scale=box.w/box.frame;
  float cycle=box.period*scale;
  const float guard=4;
  for(int k=0;k<3;k++){
   float speed=k==0?box.far:k==1?box.middle:box.near;
   // Use double route time before wrapping so long runs keep subpixel motion.
   double travel=(box.frame-box.period)*.5+Seconds*speed;
   float p=(float)(travel-box.period*Math.Floor(travel/box.period))*scale-cycle;
   float drift=1.35f*Wave(T*(.31f+.097f*k)+k*2.7f+region);
   float v=4+k*(box.lines+8)+guard*box.lines/box.h+drift;
   for(;p<box.w-guard;p+=cycle){
    float start=Math.Max(guard,p),end=Math.Min(box.w-guard,p+cycle);
    if(end<=start)continue;
    float u=4+(start-p)*box.cycle/cycle;
    draw(key,left+start*sx,top+guard*sy,(end-start)*sx,(box.h-guard*2)*sy,
     u,v,(end-start)*box.cycle/cycle,box.lines*(box.h-guard*2)/box.h,1);
   }
  }
  // The garden sun and ridge, foundry chains and moon have separate fixed mattes.
  if(region>=2)draw(key,left+sx,top+sy,(box.w-2)*sx,(box.h-2)*sy,5,3*(box.lines+8)+5,box.w-2,box.h-2,1);
 }
 void SkyBanks(Sprite d,int zone,float x,float y,float sx,float sy){
  var b=Banks[zone];
  if(zone==1){sx*=2172f/1920;sy*=724f/640;}
  float left=x+b.left*sx,span=b.width*sx,height=b.height*sy;
  // Allow for GUI pixel snapping as well as bilinear filtering. The
  // still mask extends beyond all moving passes on all four edges.
  const float edge=2f,guard=4f;
  float usable=(b.cycle-1f)/b.cycle;
  // A thin veil from the original sky remains below the new banks.
  for(float pos=Wrap(T*b.speed,b.cycle)-b.cycle;pos<b.width;pos+=b.cycle){
   float from=Math.Max(guard,pos),to=Math.Min(b.width-guard,pos+b.cycle);
   if(to<=from)continue;
   d("Windfield",left+from*sx,y+sy*guard,(to-from)*sx,height-2*sy*guard,b.u+.5f+(from-pos)*usable,b.v+guard,(to-from)*usable,b.height-2*guard,1);
  }
  if(zone!=2)CloudLayers(d,zone,x,y,sx,sy);
  // Restore the original silhouette with a feathered, stationary edge.
  d("Windfield",left+sx*edge,y+sy*edge,span-2*sx*edge,height-2*sy*edge,b.u+edge,b.v+b.height+4+edge,b.width-2*edge,b.height-2*edge,1);
  if(zone==0){
   float intensity=.135f+.044f*Wave(T*.69f)+.029f*Wave(T*.38f);
   d("Windfield",x+(875+32*Wave(T*.35f))*sx,y,617*sx,396*sy,742,328,604,150,intensity);
   d("Windfield",x+(1015+17*Wave(T*.49f))*sx,y,431*sx,289*sy,742,328,604,150,.58f*intensity);
  }else if(zone==1){
   // Wind lifts fine snow off the two high saddles. Anchor each plume
   // to the ridge, never the player or the rain's screen coordinates.
   for(int i=0;i<5;i++){
    float f=Wrap(T*(.27f+i*.018f)+i*.399f,1);
    float px=(i%2==0?1002:1205)+186*f;
    float py=(i%2==0?114:164)-64*f+9*Wave(4*f+i);
    Lit(d,0xc9e2ff,"LiveFx",x+px*sx,y+py*sy,(134+159*f)*sx,(35+47*f)*sy,.36f*Wave(f*3.14159f),1,513,766,254);
   }
  }else{
   CloudLayers(d,zone,x,y,sx,sy);
   // Low sun stays on the ridge, while broken clouds modulate its halo.
   Light(d,x+838*sx,y+234*sy,532*sx,242*sy,.32f+.13f*Wave(.79f*T)+.064f*Wave(1.34f*T));
  }
 }
 static float Pressure(float t)=>DoorShade(.5f+.41f*Wave(t*2.32f)+.09f*Wave(t*4.64f+.75f));
 void Forge(Sprite d,float x,float y,float sx,float sy){
  // Only the pleated leather moves. The hinge, two uprights and the
  // rigid edge of the anvil are outside this continuous displacement.
  float intake=Pressure(T);
  float top=0;
  for(int i=0;i<10;i++){
   float edge=(i+1)*11;
   float v=edge/110f;
   float next=edge+4*v*(1-v)*((intake-.5f)*12+2*Wave(6.28f*v-2.32f*T));
   Lit(d,0xffffff,"forge",x+1031*sx,y+(295+top)*sy,149*sx,(next-top)*sy+.4f,1,1031,295+11*i,149,11);
   top=next;
  }
  // Use the same delayed air pulse for both furnaces and their bounce.
  float pulse=Pressure(T-.27f);
  for(int i=0;i<2;i++){
   float cx=x+(i==0?1481:1650)*sx,bed=y+(i==0?470:469)*sy;
   float h=sy*(82+29*pulse+7*Wave(T*5.6f+i*3));
   float w=(i==0?68:59)*sx;
   // Exhaust starts inside the aperture, expanding and cooling after
   // the delayed bellows pulse. No displacement of the furnace masonry.
   for(int j=0;j<3;j++){
    float age=Wrap(T*(i==0?.52f:.46f)+j/3f+i*.41f,1);
    float plume=sx*(41+96*age);
    float drift=age*sx*((i==0?-24:-41)+13*Wave(T*1.8f+j+i*2));
    float density=(.20f+.19f*Pressure(T-.27f-age*1.7f))*Wave(age*3.14159f);
    Lit(d,Blend(0xd18a50,0x514246,Limit(age*2)),"LiveFx",cx+drift-plume*.5f,
        bed-sy*(40+145*age)-plume,plume,plume*1.2f,density,1,513,766,254);
   }
   int f=(int)(T*(i==0?23:19)+i*17)&31;
   d("LiveFx",cx-w/2,bed-h,w,h,(f%8)*96,(f/8)*128,96,128,.87f);
   Light(d,cx,bed-16,231*sx,188*sy,.18f+.39f*pulse);
   for(int j=0;j<4;j++){
    float age=Wrap(T*(.83f+j*.17f)+.321f*j+.37f*i,1);
    float px=cx+sx*14*Wave(12*age+j*7);
    Light(d,px,bed-sy*(3+age*91),5,12,(1-age)*pulse);
   }
  }
  Light(d,x+1084*sx,y+460*sy,152*sx,39*sy,.085f+.33f*pulse);
  Light(d,x+803*sx,y+550*sy,202*sx,54*sy,.11f+.23f*pulse);
  Flame(d,x+452*sx,y+193*sy,38*sy,3,.025f);
 }

 public void Room(Sprite d,int room,float wind){
  float drift=Wave(T*.23f)*69;
  if(room==0||room==3){
   if(room==3)SkyBanks(d,2,0,0,1920f/1672,1080f/941);
   float sun=room==0?107:959, y=room==0?411:268;
   Light(d,sun,y,560,344,.43f+.14f*Wave(T*1.3f));
   d("LiveFx",sun-251+drift,y-192,615,179,1,513,766,254,.36f);
  }else if(room==1){
   CloudLayers(d,3,0,0,1920f/1672,1080f/941);
   Forge(d,0,0,1920f/1672,1080f/941);
   d("LiveFx",445+drift,236,348,264,1,513,766,254,.28f);
  }else if(room==2){
   MoonWindow(d,0,0,1920f/1672,1080f/941);
   Light(d,296,182,322,284,.59f+.26f*Wave(T),true);
   d("LiveFx",91+drift,135,354,90,1,513,766,254,.34f);
  }else{
   d("LiveFx",567+drift,12,944,426,1,513,766,254,.46f);
  }
  if(room==4)SkyBanks(d,0,-220-(wind*10-960)*.054f,0,2368f/1672,1332f/941);
  Air(d,room==4?.55f:0,room==1||room==2?1:0,wind);
 }
 public void Air(Sprite d,float storm,float heat,float wind){
  for(int j=0;j<3;j++){
   float x=Wrap(T*(32+13*j)+j*978-wind,2920)-1000;
   d("LiveFx",x,372+j*129,1000,248,1,513,766,254,.17f+storm*.16f);
  }
  for(int i=1;i<=18;i++){
   float p=Wrap(i*.38197f+T*(.08f+.019f*(i%6)),1);
   float x=Wrap(i*745+T*(26+i)+38*Wave(T+i)-wind,1960)-20;
   float y=1050*(1-p)+22*Wave(T*2+i);
   float r=4+i%4*2;
   Light(d,x,y,r,r*(.8f+heat),(.34f+.29f*Wave(i+T*2.2f))*Wave(p*3.14159f),heat<.25f&&i%3!=0);
  }
  if(storm<=0)return;
  if(Active){if(!Balanced)Showers(d,storm);return;}
  float drop=T*784;
  for(float y=Wrap(drop,480)-480;y<1080;y+=480)
   for(float x=Wrap(-drop*.32f-wind,2048)-2048;x<1920;x+=2048)
    d("LiveFx",x,y,2048,480,0,776,1024,240,storm*.68f);
 }
 // The two aqueduct paths overlap only in parts. Split at actual tread and
 // landing boundaries once, then stop rain at the uppermost receiving surface.
 readonly struct RainStrip{
  internal readonly float left,right,top;
  internal RainStrip(float x,float end,float height){left=x;right=end;top=height;}
 }
 RainStrip[] RainRoof(){
  var edges=new List<float>();
  foreach(var s in Pieces)if(s.zone==2&&!s.Ladder){
   int n=Math.Max(1,s.Treads);
   for(int j=0;j<=n;j++)edges.Add(s.left+(s.right-s.left)*j/(float)n);
  }
  edges.Sort();
  var strips=new List<RainStrip>();
  for(int i=1;i<edges.Count;i++){
   float l=edges[i-1],r=edges[i],mid=(l+r)/2;
   if(r<=l)continue;
   float h=float.PositiveInfinity;
   foreach(var s in Pieces)
    if(s.zone==2&&!s.Ladder&&s.Contains(mid))h=Math.Min(h,s.Surface(mid));
   if(strips.Count>0&&strips[strips.Count-1].top==h){
    l=strips[strips.Count-1].left;strips.RemoveAt(strips.Count-1);
   }
   strips.Add(new RainStrip(l,r,h));
  }
  return strips.ToArray();
 }
 // Clip precipitation to the upper landings, leaving the undercroft sheltered.
 void RainBand(Sprite d,float l,float r,float start,float h,float fall,float drift,float strength){
  for(float y=Wrap(fall-CameraY,360)-360;y<h;y+=360){
   float top=Math.Max(y,start),height=Math.Min(y+360,h)-top;
   if(height<=0)continue;
   for(float x=Wrap(-drift-CameraX,1536)-1536;x<r;x+=1536){
    float begin=Math.Max(l,x),width=Math.Min(x+1536,r)-begin;
    if(width>0)d("LiveFx",begin,top,width,height,(begin-x)/1.5f,776+(top-y)/1.5f,width/1.5f,height/1.5f,strength*.49f);
   }
  }
 }
 void Showers(Sprite d,float strength){
  if(strength<=0)return;
  float fall=T*893,drift=fall*.32f;
  if(Section!=2)return;
  // Draw the shared sky once. Only the band along the skyline needs
  // separate strips for individual treads.
  float open=1080;
  foreach(var s in rainRoof)
   if(s.left<CameraX+1920&&s.right>CameraX)open=Math.Min(open,s.top-CameraY);
  open=Math.Max(0,open);
  if(open>0)RainBand(d,0,1920,0,open,fall,drift,strength);
  foreach(var s in rainRoof){
   if(s.left>=CameraX+1920||s.right<=CameraX)continue;
   float l=Math.Max(0,s.left-CameraX),r=Math.Min(1920,s.right-CameraX);
   float h=Math.Min(1080,s.top-CameraY);
   if(h<=0)continue;
   // The falling layer stays in world space through vertical camera movement.
   if(h>open)RainBand(d,l,r,open,h,fall,drift,strength);
   if(float.IsInfinity(s.top))continue;
   int count=(int)((s.right-s.left)/88);
   for(int i=0;i<count;i++){
    float age=T*1.65f+i*.731f+s.left*.004f,life=Wrap(age,1)*2.7f;
    if(life>1)continue;
    float at=s.left+i*88+6+Wrap((float)Math.Floor(age)*53+i*37,76);
    float px=at-CameraX,py=s.top-CameraY;
    float a=strength*(1-life);
    Light(d,px,py-1,11+28*life,5,a,true);
    Light(d,px-7*life,py-2-26*life*(1-life),4,9,a,true);
   }
  }
 }
 void Cascade(Sprite d,Spillway spill,bool bronze){
  float x=spill.x-CameraX-22,y=spill.top-CameraY,depth=spill.depth;
  if(x< -172||x>2048||y>=1140||y+depth<= -105)return;
  // A continuous veil accelerates from the channel to the next landing.
  // A stone outlet and a dark wet channel under the coping.
  Lit(d,bronze?0xb78861:0x909eb2,"Masonry",x-26,y-38,96,58,1,1296,720,100,64);
  Shade(d,x+22,y+depth,301,58,.97f);
  Shade(d,x+22,y+depth,199,26,.89f);
  Lit(d,bronze?0x987456:0x9ba9ce,"Masonry",x-85,y-18,76,132,.94f,1188,535,108,176);
  Lit(d,bronze?0x84624b:0x8794b5,"Masonry",x+49,y-20,82,96,.96f,1296,535,108,176);
  Shade(d,x+22,y-4,127,61,.95f);
  Shade(d,x+22,y-1,94,36,.99f);
  for(int layer=0;layer<2;layer++){
   float width=(layer==0?64:82)*(bronze?.76f:1);
   float v=Wrap(-T*(layer==0?462:618),512);
   float sway=1.6f*Wave(3*T+layer);
   d("LiveFx",x+22-width*.5f+sway,y,width,depth,1025,v,94,462,layer==0?.86f:.48f);
  }
  for(int j=0;j<10;j++){
   float p=Wrap(T*(.95f+.062f*j)+.17f*j,1);
   Light(d,x+4+j*4,y+depth*p*p,5,54+p*77,.46f*Wave(p*3.14159f),true);
  }
  for(int j=0;j<12;j++){
   float p=Wrap(j*.39f+T*(.9f+j*.071f),1);
   Light(d,x+22+(j%2==0?-1:1)*(19+32*p),y+depth-4-86*p*(1-p),8,13,(1-p)*.93f,true);
  }
  Light(d,x+21,y+depth,164,39,.72f+.08f*Wave(T*8),true);
  d("LiveFx",x-62+7*Wave(T*2),y+depth-58,177,71,1,513,766,254,.56f);
  Light(d,x+21,y+7,85,22,.52f,true);
 }
 // The destination alone supplies the sky and distant effects.
 static readonly string[] Skies={"terrace","alborz","road","forge","firehall"};
 // Distant air moves more slowly than the rain, leaves and other nearby effects.
 // Clip at the masonry boundary so indoor smoke never crosses into a garden.
 void Veil(Sprite d,float l,float r,float x,float y,float width,float h,int tint,float alpha){
  float x0=Math.Max(l,x),x1=Math.Min(r,x+width);
  if(x0>=x1)return;
  Lit(d,tint,"LiveFx",x0,y,x1-x0,h,alpha,1+766*(x0-x)/width,513,766*(x1-x0)/width,254);
 }
 void Distance(Sprite d,int n,float l,float r,float panX,float panY){
  if(n==3){
   for(int i=0;i<3;i++){
    float p=Wrap(T*.085f+i*.33f,1);
    Veil(d,l,r,panX+1380+92*Wave(T*.42f+i),panY+398-470*p,390+252*p,235,0x927565,.31f*Wave(p*3.14159f));
   }
   return;
  }
  if(n==4){
   Veil(d,l,r,panX-62+Wave(T*.11f)*130,panY+132,628,123,0x87acdd,.46f);
   Veil(d,l,r,panX+1260+Wave(T*.14f)*112,panY+411,732,163,0x8292c0,.38f);
   return;
  }
  bool rain=n==1;
  float track=CameraX-Start-n*Span;
  for(int j=0;j<3;j++){
   float w=840+129*j;
   float x=Wrap(446+j*1093+T*(rain?47:13)*(j+1)-track*(.038f+.024f*j),1920+w)-w;
   float y=(rain?284:n==0?438:334)+j*77+17*Wave(T*.27f+j*4);
   Veil(d,l,r,x,y,w,rain?221:156,rain?0x99b6d8:j==0?0xf4c1ac:0x94bad1,rain?.51f:.36f);
  }
  if(rain){
   float x=Wrap(T*26-track*.04f,2530)-440;
   Veil(d,l,r,x,53,769,224,0x516286,.53f);
   return;
  }
  float fly=Wrap(1020+T*91-track*.034f+n*277,3350)-460;
  for(int i=0;i<(n==0?4:7);i++){
   float phase=T*(2.8f+.11f*i)+i*.331f;
   float x=fly-i*45+9*Wave(T+i);
   float y=139+49*Wave(.28f*T+.14f*i)+18*Wave(i*3.81f)+i*6;
   float w=(n==2?24:18)-i%3*4;
   if(x<l||x+w>r)continue;
   int frame=(int)Wrap(phase*12,12);
   Lit(d,0x352938,"Masonry",x,y,w,w*.63f,.79f*Limit(Math.Min(x-l,r-x)/114),1315,4+frame*32,48,30);
  }
 }
 // Coordinates are local to the original scenic plate. The fixed aperture
 // restores branches, stonework and chains after the independent ridges.
 internal static readonly string[] Ranges={"TwinRidge","SnowCrown","MistVale","RedCliff","CloudIsles"};
 static readonly (int x,int y,int w,int h,int u,int v,int travel)[] Vistas={
  (558,104,794,348,1248,500,56),(470,70,1580,310,1920,500,178),
  (525,183,881,268,1184,340,48),(379,77,327,236,480,320,19),(478,145,276,220,420,300,14)
 };
 void Mountains(Sprite d,int n,float x,float y,float sx,float sy){
  var box=Vistas[n];
  string key=Ranges[n];
  float l=x+box.x*sx,top=y+box.y*sy,w=box.w*sx,h=box.h*sy;
  // A fixed portal never slides with its contents. The overscan fades to
  // transparent before any crop edge. Pan and rise are absolute, reversible.
  float pan=Math.Max(-1,Math.Min(1,(CameraX+960-Left-Span*.5f)/(Span*.5f)));
  float lift=Math.Max(-1,Math.Min(1,(CameraY+735-Base[n])/1440));
  // Remove only transparent rows from the atlas. Project their exact
  // height back into the view so nothing moves with repacking.
  int line=2;
  for(int j=0;j<3;j++){
   float dx=pan*box.travel*(j==0?1:j==1?.57f:.12f)*sx;
   float dy=lift*(j==0?7:j==1?4:1)*sy;
   int skip=j==0?box.v*28/100:j==1?box.v*14/100:box.v/2;
   float u=Math.Max(0,-dx),v=skip*h/box.v;
   float uw=w-Math.Abs(dx),vh=h-v-Math.Max(0,dy);
   d(key,l+u+dx,top+v+dy,uw,vh,u*box.u/w,line,uw*box.u/w,vh*box.v/h,1);
   line+=box.v-skip+4;
   if(j==1){
    float breeze=Wave(T*(n==1?.29f:.16f)+n*2.7f);
    float mistX=l+w*(.035f+.084f*breeze)+dx;
    float mistY=top+h*(.47f+.047f*Wave(T*.31f+n))+dy;
    Veil(d,l,l+w,mistX,mistY,w*.89f,h*.39f,n==3?0xffd5b9:n==2?0xffcfb3:n==4?0x97baff:0xa8bddf,n==4?.64f:n==1?.46f:.34f);
   }
  }
  if(n>=2)d(key,l,top,w,h,0,line,box.u,box.v,1);
 }

 void Background(Sprite d,int n,float left,float right){
  float origin=Start+n*Span;
  float pan=Limit((CameraX+1920-origin)/(Span+1920));
  bool mountain=n==1;
  float scale=mountain?1.55f:n==0?1.20f:1.166f;
  float sx=((mountain?2172:1672)-1920/scale)*pan;
  float sy=Limit(.48f+(CameraY-Base[n]+735)*.00062f)*(mountain?26:14);
  float w=right-left;
  float h=1080;
  if(n==0){
   // Exclude the baked bridge, which has no collision. Crossfade the two
   // mountain layers over the valley so there is no horizontal cut.
   d("terrace",left,0,w,768,sx+left/scale,0,w/scale,508,1);
   SkyBanks(d,n,-sx*scale,0,scale,768f/508);
   Mountains(d,n,-sx*scale,0,scale,768f/508);
   const float band=112/23f;
   for(int j=0;j<23;j++)
    d("terrace",left,584+j*8,w,8,sx+left/scale,646+j*band,w/scale,band,(j+.5f)/23);
   d("terrace",left,768,w,312,sx+left/scale,758,w/scale,183,1);
   d("LiveFx",left,0,w,1080,790,530,90,90,Balanced?.33f:.21f);
   Distance(d,n,left,right,-sx*scale,0);
   return;
  }
  Lit(d,0xffffff,Skies[n],left,0,w,h,1,sx+left/scale,sy,w/scale,h/scale);

  if(n==3)CloudLayers(d,3,-sx*scale,-sy*scale,scale,scale);
  if(n==3||n==4)Mountains(d,n,-sx*scale,-sy*scale,scale,scale);
  if(n==3)Forge(d,-sx*scale,-sy*scale,scale,scale);
  if(n==4)MoonWindow(d,-sx*scale,-sy*scale,scale,scale);
  if(n==1||n==2){
   SkyBanks(d,n,-sx*scale,-sy*scale,scale,scale);
   Mountains(d,n,-sx*scale,-sy*scale,scale,scale);
  }
  float shade=1;
  d("LiveFx",left,0,w,1080,790,530,90,90,shade*(n==3?.35f:n==4&&Balanced?.39f:.28f));
  float x=-sx*scale,y=-sy*scale;
  if(n==2)d("LiveFx",left,0,w,1080,884,705,85,36,.16f);
  Distance(d,n,left,right,x,y);
  if(n==1)Light(d,x+2050*scale,y+238*scale,690,504,.35f+.09f*Wave(T));
  if(n==3){
   // Stay on the stone threshold outside the arch, behind the passing arcade.
   float size=1/DistantZoom;
   Plant(d,3,GroveAtlas.FloraPesteh,x+557.71f*scale-534*size,y+586.45f*scale-684*size,size);
  }
  if(n==4){
   // The column base is a landmark on the moon window, in plate pixels.
   float size=1/DistantZoom;
   Plant(d,4,GroveAtlas.FloraYas,x+445.69f*scale-487*size,y+560.59f*scale-735*size,size);
   float moon=x+259*scale;
   if(moon>left&&moon<right)Light(d,moon,y+158*scale,312,244,.46f+.08f*Wave(T),true);
  }
 }
 static bool GardenBed(SpanPiece s)=>s.left==27600||s.left==29710||s.left==30110||s.left==32220||s.left==34720||s.left==36540;
 float TreePosition(SpanPiece s)=>s.left==36540?36675:s.left+Math.Min(s.left==27600?640:452,(s.right-s.left)*.52f)-(s.left==channel.left&&s.right==channel.right?123:0);
 bool Workshop(SpanPiece s)=>s.zone==4&&(s.left==43860||s.left==44510&&s.y0==Base[3]+260);
 internal void Listen(Soundscape mix){
  if(StairUnderfoot(out var flight))mix.Stair(flight.left,flight.StepSpan);
  float local=X-Start;
  // Rear beds rustle in space without changing the walking surface.
  switch(Section){
   case 1:mix.Source(14,10740-X,395-Y,1630,.48f,false);break;
   case 2:mix.Source(14,21182-X,175-Y,1590,.84f,false);break;
   case 3:mix.Source(14,37398-X,155-Y,1420,.69f,false);break;
   case 4:mix.Source(14,48310-X,-695-Y,1940,.51f,false);break;
   case 5:mix.Source(14,56810-X,-1165-Y,1730,.37f,false);break;
  }
  float grove=Limit((local-2*Span)/900)*Limit((3*Span-local)/900);
  float indoors=Section>=4?1:0;
  float wind=Section==2?1:0;
  float shelter=Limit(1-Math.Abs(Math.Min(X-Left,Right-X)-DoorInset)/320);
  foreach(var s in Pieces){
   if(s.zone!=Section||s.Ladder||s.left>X+1680||s.right<X-1680)continue;
   if(s.Contains(X)&&s.At(X)<Y-165)
    shelter=Math.Max(shelter,Limit(Math.Min(s.right-X,X-s.left)/220));
   if(s.y0!=s.y1)continue;
   float dy=s.y0-Y;
   if(HasAltar(s.left))mix.Source(Soundscape.Fire,AltarX(s)-X,dy,1130,.46f+.40f*AltarPower(s.left));
   if(GardenBed(s))mix.Source(14,TreePosition(s)-X,dy,800,.81f);
   if(s.left==5580)mix.Source(16,s.left+480-X,dy,1290,.91f);
   if(Workshop(s))mix.Source(18,s.left+381-X,dy,1650,.82f);
  }
  if(Section==1||Section==5){
   bool hall=Section==5;
   float center=hall?60000:11260,dx=hall?589:861;
   for(int sign=-1;sign<=1;sign+=2)
    mix.Source(Soundscape.Fire,center+sign*dx-X,(hall?-745:395)-Y,1360,.33f);
  }
  if(Section==2)mix.Source(Soundscape.Fire,20717-X,175-Y,1190,.27f);
  if(Section==3)for(int i=0;i<2;i++)mix.Source(Soundscape.Water,(i==0?36061:37763)-X,155-Y,1370,.32f);
  if(Section==3||Section==4){
   var flow=Section==4?cistern:gardenSpill;
   float floor=flow.top+flow.depth;
   float vertical=Math.Max(0,Math.Max(flow.top-Y,Y-floor));
   // Sound travels through the opening. Wet steps stay on the receiving deck.
   mix.Source(Soundscape.Water,flow.x-X,vertical,Section==4?980:1250,
      Y<flow.top?.22f:.65f,Math.Abs(Y-floor)<36&&Math.Abs(flow.x-X)<310);
  }
  mix.Bed(Soundscape.Wind,(.25f+.26f*wind-.15f*indoors)*(.97f-.65f*shelter));
  mix.Bed(Soundscape.Birds,(.19f*grove+.057f*Limit(1-local/Span))*(1-.4f*shelter),.23f*Wave(T*.17f));
  mix.Bed(Soundscape.Rain,wind*(.61f-.46f*shelter));
  mix.Bed(Soundscape.Fire,Section==4?.21f+.071f*Pressure(T-.27f):.21f*indoors);
 }
 void Landscape(Sprite d){
  d("LiveFx",0,0,1920,1080,790,530,90,90,1);
  Background(d,Section-1,0,1920);
  float center=CameraX+960-Start;
  float grove=Limit((center-2*Span)/960)*Limit((3*Span-center)/960);
  if(grove>0)for(int i=0;i<19;i++){
   float t=T+i*29;
   float x=Wrap(i*741+T*(47+i)+28*Wave(t*2)-CameraX*.53f,1960)-20;
   float y=Wrap(i*419+T*(49+i)+17*Wave(t),860)-20;
   d("LiveFx",x,y,9+5*Wave(t*4),5+3*Wave(t*3),i%3==0?825:782,705,20,12,grove*Limit((840-y)/112)*.88f);
  }
  float rain=Section==2?1:0;
  float heat=Section==4?1:0;
  Air(d,rain*.72f,heat,CameraX*.29f);
 }
 // Each destination furnishes both its own doors. No part of a neighbouring
 // deck, wall or sky is composited into this view.
 static readonly int[] GateHeight={486,503,493,482,501};
 void Crown(Sprite d,int n,float x,float y,int tone){
  float top=y-GateHeight[n];
  int dark=Blend(tone,0x35333b,.44f);
  if(n==1){
   // A low wind-worn pass with staggered broken courses and a winged lintel.
   for(int i=0;i<3;i++){
    float half=224-i*44;
    Lit(d,Blend(tone,0xb7c1da,i*.16f),"Ledge",x-half,top-43-i*37,half*2,49,1,0,0,437,44);
   }
   Lit(d,tone,"Ledge",x-205,top-23,410,130);
   Shade(d,x,top+107,413,74,.92f);
   return;
  }
  if(n==2){
   // The garden arcade carries its planting bed over the two capitals.
   Lit(d,tone,"Masonry",x-234,top-10,468,181,1,452,380,440,180);
   Lit(d,0xc1abc2,"Ledge",x-250,top-45,500,56,1,0,0,437,44);
   for(int i=0;i<2;i++){
    float at=x-239+i*229;
    Lit(d,0xb595ac,"Masonry",at,top-112+i*8,252,87,1,1080,424,322,99);
    for(int j=0;j<2;j++){
     float sway=Wave(T*1.6f+i*4+j)*2;
     Lit(d,0x94a0a0,"Masonry",at+95*j+12+sway,top-35,107,122+(i==j?66:0),1,1080+108*((i+j)%3),535,108,176);
    }
   }
   return;
  }
  if(n==3){
   // Blackened voussoirs and a heavy copper-bound beam above the furnace.
   Lit(d,tone,"Masonry",x-234,top-22,468,187,1,4,568,440,180);
   for(int i=-1;i<=1;i+=2){
    float edge=x+182*i;
    Lit(d,dark,"Masonry",edge-48,top-92,96,108,1,900,568,80,180);
    Lit(d,tone,"Masonry",edge-59,top-103,118,34,1,1188,720,100,36);
   }
   Lit(d,tone,"stone",x-240,top-55,480,54,1,370,0,830,67);
   Lit(d,tone,"Masonry",x-45,top-47,90,80,1,1296,720,100,64);
   return;
  }
  if(n==4){
   // Two woven standards hang from the fire hall lintel. Narrow the cloth
   // along its real pointed hem to keep the source sky out of the cut.
   for(int side=-1;side<=1;side+=2){
    float cx=x+side*112;
    for(int j=0;j<18;j++){
     float v=j*17,half=Math.Min(27,Math.Max(2,(312-v)*.32f));
     float sway=Wave(T*1.2f+side*.5f+v*.004f)*v*.012f;
     Lit(d,0xe0a777,"firehall",cx-half+sway,top+v+34,half*2,18,1,444-half,v+6,half*2,18);
    }
   }
   Lit(d,tone,"Masonry",x-226,top-43,452,102,1,452,756,440,105);
   return;
  }
  Lit(d,tone,"Relief",x-176,top-120,352,146);
  Lit(d,tone,"Ledge",x-207,top-157,414,55,1,0,0,437,48);
 }
 // Local perspective, in pixel units. Project the free edge towards a
 // vanishing point behind the portal. Both hinge lines stay in world space.
 internal const float PassageTime=.80f;
 internal int PortalSide {get;private set;}
 internal float Swing {get;private set;}
 internal float Depth {get;private set;}
 internal float Alignment {get;private set;}
 internal bool Striding=>PortalSide!=0 && ((Alignment<1 && Alignment>0) || (Depth>0 && Depth<1));
 internal void Passage(int side,float seconds){
  PortalSide=side;DoorFacing=0;GripWeight=0;Approaching=false;
  float t=side==0?0:seconds;
  Swing=DoorShade(Limit(t/.49f));
  Alignment=DoorShade(Limit(t/.42f));
  Depth=DoorShade(Limit((t-.35f)/.43f));
 }
 // Latch coordinates belong to the 350 x 494 leaf, before its hinge projection.
 internal bool ClassicTraveler=false;
 internal const float ReachTime=.46f;
 internal float GripWeight,GripForward,GripHeight;
 internal int DoorFacing;
 internal bool Approaching;
 float handStand;
 internal void OpenDoor(int side,float screenX,int place,float seconds){
  Passage(side,Math.Max(0,seconds));
  float center=960+side*(960-DoorInset);
  DoorFacing=screenX==center?side:Math.Sign(center-screenX);
  int style=Active?Section-1:5+place;
  float height=Active?GateHeight[style]-8:428;
  float half=Active?174:175;
  float body=Active?Scale:TravelHeight;
  float latch=half*32/175;
  // The classic sprite reaches with the visible rear shoulder.
  float reach=ClassicTraveler?.17f:.247f;
  float stand=center-DoorFacing*(latch+body*reach);
  float phase=Limit((seconds+ReachTime)/.30f);
  handStand=screenX+(stand-screenX)*DoorShade(phase);
  Approaching=phase<1&&Math.Abs(stand-screenX)>5;
  // Reach the lower rim or the straight pull, hold, then let the moving leaf go.
  GripWeight=DoorShade(Limit((seconds+.34f)/.25f))*(1-DoorShade(Limit((seconds-.065f)/.145f)));
  float theta=Swing*1.495f;
  float inset=half-latch;
  float z=1/(1+inset*(float)Math.Sin(theta)/590);
  float offset=(half-inset*(float)Math.Cos(theta))*z;
  float row=style==3||style==6?(ClassicTraveler?287:270):293;
  GripHeight=height*(.5f+(.5f-(row-1)/494)*z)/body;
  GripForward=reach+(latch-offset)/body;
 }
 internal float PortalX(float screenX){
  float start=DoorFacing==0?screenX:handStand;
  float align=DoorFacing==0?Alignment:DoorShade(Limit((Alignment-.37f)/.63f));
  return start+align*(960+PortalSide*(960-DoorInset)-start);
 }
 internal float Recede=>1-.26f*Depth;
 internal float Rise=>Depth*73;
 // One small page per environment. The final one is the shared vestibule.
 internal static readonly string[] LeafPages={"CourtLeaf0","CourtLeaf1","CourtLeaf2","CourtLeaf3","CourtLeaf4","CourtLeaf5","CourtLeaf6","CourtLeaf7","CourtLeaf8","CourtLeaf9"};
 // Keep the solar disc circular and above the traveller. The same source
 // cuts must follow every strip through the entire opening and closing.
 void DoorPanel(Sprite d,int tint,string leaf,float x,float y,float w,float h,float u,float sw){
  if(leaf!=LeafPages[0]){
   Lit(d,tint,leaf,x,y,w,h,1,u,1,sw,494);
   return;
  }
  float top=h*63/494,bottom=h*318/494;
  Lit(d,tint,leaf,x,y,w,top+.5f,1,u,1,sw,121);
  Lit(d,tint,leaf,x,y+top,w,bottom-top+.5f,1,u,122,sw,255);
  Lit(d,tint,leaf,x,y+bottom,w,h-bottom,1,u,377,sw,118);
 }
 void Portal(Sprite d,int style,int side,float x,float y,float w,float h){
  int tone=LeafTone[style];
  string leaf=LeafPages[style];
  const float u=1;
  float a=side==PortalSide?Swing:0;
  float half=w*.5f;
  if(a<=0){
   DoorPanel(d,tone,leaf,x-half,y-h,w,h,u,350);
   return;
  }
  Lit(d,0xffffff,LeafPages[9],x-half,y-h,w,h,1,1,1,350,494);
  float angle=a*1.495f;
  float sin=(float)Math.Sin(angle),cos=(float)Math.Cos(angle);
  float far=1/(1+half*sin/590);
  float reach=half*(1-cos)*far;
  Light(d,x,y-7,reach*2+16,27,.24f*a,style==1||style==8);
  Light(d,x,y-h*.47f,reach*2,h*.77f,.13f*a,style==1||style==8||style==2);
  // Draw strips from the fixed hinge towards the latch. Adjacent projected
  // edges overlap by less than one pixel to cover fractional raster rounding.
  const int strips=44;
  for(int k=-1;k<=1;k+=2){
   float last=half;
   for(int i=1;i<=strips;i++){
    float t=i/(float)strips;
    float z=1/(1+half*t*sin/590);
    float inner=(half-half*t*cos)*z;
    float depth=(1-z)*.5f;
    float inset=h*depth;
    float src=u+(k<0?i-1:2*strips-i)*(175f/strips);
    int lit=Blend(tone,0x100f18,a*(.32f+.48f*t));
    DoorPanel(d,lit,leaf,x+(k<0?-last:inner),y-h+inset,last-inner+.95f,h-2*inset,src,175f/strips);
    last=inner;
   }
   float thickness=Math.Min(reach,11*sin*far);
   if(thickness>.05f){
    float edge=x+(k<0?-reach:reach-thickness);
    float top=y-h*(1+far)*.5f;
    DoorPanel(d,Blend(tone,0x23191b,.51f),leaf,edge,top,thickness,h*far,u+(k<0?162:177),11);
   }
  }
 }
 static readonly int[] LeafTone={0xa6a7b6,0x9eacce,0xbfa4a3,0xdda08a,0xd49a84,0xc59062,0xd6926d,0xd9af96,0xacb9ce};
 // The outer order overlaps the edge of the wall. Its shaft runs past the
 // lintel to the entablature, leaving the sky visible between buildings.
 static string WallSheet(int n,bool town)=>town&&n==0?"palace":n==4?"firehall":n==1||n==2?"road":"forge";
 void DoorWall(Sprite d,int n,bool town,int side,float x,float ground,float top,int tone){
  string sheet=WallSheet(n,town);
  float pier=x-side*191;
  float start=side<0?x-DoorInset:pier;
  const int span=DoorInset+191;
  int course=sheet=="palace"?619:sheet=="firehall"?633:sheet=="road"?623:604;
  int shade=Blend(tone,0x423c45,.21f);
  int rim=Blend(tone,0xffdfc2,.27f);
  Shade(d,pier-side*13,ground-312,291,1260,.92f);
  int u=side<0?63:1110;
  Lit(d,shade,sheet,start,top-1,span,ground-top+1,1,u,course+75,span,230);
  for(float bottom=top;bottom>0;bottom-=257){
   int face=n==4?589:sheet=="palace"?516:sheet=="forge"?side<0?180:962:side<0?107:1088;
   Lit(d,shade,sheet,start,bottom-258,span,259,1,face,course+34,span,246);
  }
  float head=town?top-42:n==0?top-148:n==1?top-105:n==3?top-61:top-41;
  if(n==4) Lit(d,rim,sheet,x-191,head-213,382,220,1,609,681,448,220);
  else if(town&&n==0) Lit(d,0xca986c,sheet,x-191,head-236,382,242,1,1269,199,402,300);
  else if(n==1||n==2) Lit(d,rim,sheet,x-190,head-216,380,229,1,620,691,434,228);
  Shade(d,x,head-14,689,122,.95f);
  Lit(d,rim,sheet,start,head-25,span,45,1,side<0?238:984,course,span,48);
  Shade(d,x,top+19,606,176,.96f);
  Shade(d,pier+side*43,ground-262,279,929,.96f);
 }
 void Colonnade(Sprite d,int n,bool town,int side,float x,float ground,int tone){
  // Seat both bearing columns on the same course and centre the exposed
  // masonry edge inside the flutes, even through the narrowest shaft.
  float h=town?667:GateHeight[n]+177;
  float y=ground-h;
  bool palace=town&&n==0;
  bool brazier=!town&&n==0&&side<0;
  float flicker=Flicker(T+side*116);
  string sheet=WallSheet(n,town);
  int band=palace?617:n==4?606:n==1||n==2?624:608;
  // The beam bears on both capitals. Its projecting edge steps back to
  // the carved face above it rather than ending in a rectangular patch.
  float front=side<0?x-262:x-254;
  for(float bottom=y;bottom>0;bottom-=160)
   Lit(d,tone,sheet,front,bottom-162,516,164,1,539,band+46,516,160);
  Lit(d,Blend(tone,0xffd5a8,.28f),sheet,side<0?x-262:x-287,y-46,549,57,1,468,band,549,58);
  Shade(d,x,y+32,800,116,.9f);
  for(int k=-1;k<=1;k+=2){
   float pier=x+k*191;
   bool outer=k==-side;
   int face=palace?0xe59a5d:GateTone(n,k);
   if(n==3||n==4)face=Blend(face,0xffb470,flicker*(outer?.26f:.20f));
   if(!outer)face=Blend(face,0x342b39,palace?.16f:.085f);
   Shade(d,pier-k*17,y+226,211,1024,.84f);
   if(town&&(n==3||n==1&&outer)){
    float wide=n==3?119:109;
    for(int tier=0;tier<2;tier++)
     Lit(d,Blend(face,0xffefdf,.38f),"Waystone",pier-wide/2,ground-h+tier*h/2,wide,h*.5f+1,1,4+384*n+(outer?190:0),515,178,360);
    Lit(d,face,"Ledge",pier-wide*.65f,ground-46,wide*1.3f,46,1,42,0,332,69);
   }else Post(d,pier,ground,town&&n==4?157:178,h,face);
   Lit(d,tone,"Ledge",pier-96,y-18,192,40,1,0,0,437,47);
   Shade(d,pier,y+19,298,57,.86f);
   if(outer&&(brazier||n==3||n==4))
    Light(d,pier-side*46,ground-130,307,409,(brazier?.68f:.32f)*flicker);
   else if(outer)Light(d,pier-side*30,y+140,269,488,palace?.39f:.20f,n==1||n==0&&!town);
  }
 }
 void Sill(Sprite d,float x,float y,int side){
  for(int k=-1;k<=1;k+=2)Contact(d,x+k*191,y,137,side*.44f);
  Shade(d,x,y+2,578,23,.97f);
  Contact(d,x,y,312,side*.55f);
 }
 public void TownDoors(Sprite d,int place,float ground){
  int n=place==0?0:place==1?3:place==2?4:1;
  // Town thresholds share the route's material, with the ground plane at foot height.
  var entry=new SpanPiece(70+place*290,735,1990+place*290,735,n+1);
  Pave(d,entry,0,ground,1920,false);
  Shade(d,960,ground+trim[n]+7,2340,55,.62f);
  for(int side=-1;side<=1;side+=2){
   float x=960+side*(960-DoorInset);
   int stone=place==0?0xc88a55:GateTone(n);
   DoorWall(d,n,true,side,x,ground,ground-439,stone);
   Shade(d,x,ground-213,650,950,.93f);
   Portal(d,5+place,side,x,ground,350,428);
   if(place==2||place==3){
    Lit(d,Blend(stone,0xffe4ba,.28f),"Waystone",x-213,ground-562,426,127,1,5+n*384,892,374,176);
    Lit(d,stone,"Ledge",x-224,ground-580,448,29,1,0,0,437,54);
   }
   Lit(d,stone,"Ledge",x-193,ground-485,386,86);
   Shade(d,x,ground-396,411,103,.84f);
   Colonnade(d,n,true,side,x,ground,stone);
   Sill(d,x,ground,side);
   if(place==0)Light(d,x-148,ground-239,380,792,.22f);
  }
 }
 void Gates(Sprite d){
  int n=Section-1;
  for(int side=-1;side<=1;side+=2){
   float x=(side<0?Left+DoorInset:Right-DoorInset)-CameraX;
   if(x< -330||x>2250)continue;
   float y=Base[n+(side<0?0:1)]-CameraY;
   float h=GateHeight[n];
   int stone=GateTone(n);
   bool fire=n==3||n==4;
   float glow=Flicker(T+116*side);
   DoorWall(d,n,false,side,x,y,y-h,stone);
   Shade(d,x,y-h*.45f,732,1092,.93f);
   Shade(d,x,y-32,794,244,.89f);
   Portal(d,n,side,x,y,348,h-8);
   Shade(d,x,y-h+47,555,190,.73f);
   Crown(d,n,x,y,stone);
   Colonnade(d,n,false,side,x,y,stone);
   Light(d,x,y-6,207,31,.34f+.11f*glow);
   if(fire)Light(d,x-155*side,y-211,375,625,.27f*glow);
  }
 }
 // A deck above a return path must leave the passage open. All other stonework
 // continues down through the visible frame, including when the player falls.
 bool HasLowerRoute(SpanPiece s){
  foreach(var b in Pieces){
   if(b.Ladder||b.left>=s.right||b.right<=s.left)continue;
   float x=(Math.Max(s.left,b.left)+Math.Min(s.right,b.right))*.5f;
   if(b.At(x)>s.At(x)+180)return true;
  }
  return false;
 }
 // Work at native texel density. The first row of each crop is the collision lip.
 // Coordinate-based offsets remain stable on a revisit in either direction.
 static readonly int[] trim={82,80,74,118,80};
 static int Pattern(SpanPiece s)=>((s.left/10)*137+(s.y0+3000)*47+s.zone*59);
 void Masonry(Sprite d,SpanPiece s,float x,float y,float w){
  int z=s.zone-1,seed=Pattern(s);
  // The lower return routes have their own stonework below the coping.
  string key=z==1?"road":z==2?"Court10":z==3?"forge":"firehall";
  int v=z==1?662:z==2?532:z==3?670:650;
  if(z==0){key="forge";v=673;}
  int height=z==2?124:254;
  int width=z==2?764:1470;
  for(int row=0;y+row*height<1080;row++){
   float top=y+row*height;
   if(top+height<=0)continue;
   if(row>0&&(z==2||z==4)){key="road";v=684;width=1450;}
   int offset=90+(seed+row*431)%width;
   for(float i=0;i<w;){
    float len=Math.Min(w-i,90+width-offset);
    if(x+i<1920&&x+i+len>0){
     d(key,x+i,top,len,height,offset,v,len,height,1);
     d("LiveFx",x+i,top,len,height,790,530,90,90,Math.Min(.81f,.18f+row*.21f));
    }
    i+=len;offset=90;
   }
  }
  if(z==0&&s.y0==s.y1&&w>790&&y<1080&&y> -210){
   float mid=x+w*.5f;
   if(s.left==8480||s.left==5580){
    d("palace",mid-193,y,386,202,74,675,386,202,1);
    d("LiveFx",mid-193,y,386,202,790,530,90,90,.14f);
   }else if(s.left==9580||s.left==1920)Lit(d,0x837874,"Relief",mid-146,y+7,292,228,.82f);
  }
 }
 // Each run visits all twelve cuts once. The low two bits group the
 // ornament, so neighbours differ even where a long course wraps around.
 static readonly int[] pavingOrder={0,9,6,3,10,5,8,7,4,11,2,1};
 static readonly int[] archOrder={0,1,0,2,1,2,0,1,2,1,0,2};
 static int ArchCut(int seed,int i)=>(archOrder[(seed/5+i)%12]+seed%3)%3;
 void Pave(Sprite d,SpanPiece s,float x,float y,float w,bool bridge,int advance=0){
  // Stable runs of cut flags in world units. Keep a whole final flag and
  // never let a camera crop reseed a course or modify the walkable edge.
  int z=s.zone-1,height=bridge?Math.Min(trim[z],73):trim[z];
  int seed=Pattern(s)+advance*29;
  int stride=(seed/31&1)==0?1:11;
  float at=0;
  for(int j=0;at<w-.01f;j++){
   float length=112+((seed/13+j*37+11*j*j)%82);
   if(w-at-length<81)length=w-at;
   int cut=pavingOrder[(seed/17+j*stride)%12]^(seed/7&3);
   int col=(cut+4*(j/12))%12;
   float drawX=x+at;
   if(drawX<1920&&drawX+length>0){
    int u=3+160*col;
    float sw=length>=81?154:length;
    Lit(d,0xffffff,"Waystone",drawX,y,length+(at+length<w?.53f:0),height,1,u,3+z*101,sw,94);
    if(z==1||z==2){
     float light=.11f+.042f*Wave(T*.91f+s.left+j*43);
     Light(d,drawX+length*.48f,y+5,length*1.13f,10,light,true);
    }
   }
   at+=length;
  }
 }
 // The solid beam behind the relief samples the forge sheet. Look beyond
 // the render margin on both sides so a reversal does not trigger a decode.
 internal bool BeamApproaching(){
  int zone=Section;
  if(zone!=2&&zone!=3&&zone!=5)return false;
  for(int i=0;i<Pieces.Count;i++){
   var s=Pieces[i];
   if(s.zone!=zone||s.Ladder||s.y0!=s.y1||!bridges[i]||Arch(s))continue;
   if(s.right>=CameraX-850&&s.left<=CameraX+1920+850)return true;
  }
  return false;
 }
 static bool Arch(SpanPiece s){
  if(s.zone==1)return s.left!=8100;
  if(s.zone==3)return s.left!=30110&&s.left!=34720;
  if(s.zone==2)return s.y0<240;
  if(s.zone==4)return s.left==43860||s.left==47600;
  return s.y0< -700;
 }
 // A support or watercourse ends on the nearest reachable layer below its source.
 float Landing(float at,float level){
  float foot=float.PositiveInfinity;
  foreach(var b in Pieces){
   if(b.Ladder||!b.Contains(at))continue;
   float y=b.At(at);
   if(y>level+180)foot=Math.Min(foot,y);
  }
  return foot;
 }
 static readonly int[] pierTint={0xb4a59f,0x889cb6,0x99a4ae,0xc79a7c,0xa596ae};
 static int Bays(SpanPiece s)=>Math.Max(1,(int)Math.Round((float)(s.right-s.left)/(Arch(s)?366:s.zone==4?545:475)));
 static float PierX(SpanPiece s,int index,int bays){
  float x=s.left+(index+Spacing(index,bays,Pattern(s)%61))*(s.right-s.left)/bays;
  int inset=Arch(s)?16:38;
  return index==0?x+inset:index==bays?x-inset:x;
 }
 void Pier(Sprite d,SpanPiece s,float at,float top,int bay,float foot){
  float x=at-CameraX;
  if(x< -175||x>2095)return;
  float bottom=foot-CameraY;
  int z=s.zone-1,seed=Pattern(s)/31+bay;
  int tint=pierTint[z];
  bool open=float.IsInfinity(foot);
  float width=74+6*(seed%3)+(open?12:0);
  if(bottom<=top)return;
  float baseH=Math.Min(42,(bottom-top)*.22f);
  float neck=top+Math.Min(39,(bottom-top)*.19f);
  float end=bottom-baseH;
  // Split tall shafts into whole courses rather than slicing off a carving.
  int courses=open?0:Math.Max(1,(int)Math.Ceiling((end-neck)/223));
  float height=open?198:(end-neck)/courses;
  for(int j=0;neck+j*height<1080&&(open||j<courses);j++){
   float y=neck+j*height;
   if(y+height<0)continue;
   bool inset=(j+seed)%3==0||j>0&&z==2||z==2&&bay%2==0;
   int panel=z==2?(seed+j+s.left/40)%3:z==1?1:z==4?2:0;
   if(inset&&(seed+j)%4!=1)
    Lit(d,Blend(tint,0xffffff,.39f),"Waystone",x-width/2,y,width,height+1,1,4+384*z+190*((seed/3+j)&1),515,178,360);
   else Lit(d,tint,"Masonry",x-width/2,y,width,height+1,1,inset?1080+102*panel:900,inset?794:4+188*z,inset?94:80,inset?138:180);
   if(j>0)Lit(d,tint,"Masonry",x-width/2-4,y-8,width+8,17,1,1188,720,100,26);
  }
  Lit(d,tint,"Masonry",x-width*.68f,top-12,width*1.36f,neck-top+14,1,seed%2==0?1080:1296,720,100,64);
  Shade(d,x,top+1,width*2.45f,114,.92f);
  if(!open){
   Shade(d,x+(z==1?-46:46),bottom-2,287,59,.9f);
   Lit(d,tint,"Masonry",x-width*.66f,end-1,width*1.32f,baseH+2,1,1188,720,100,64);
   Shade(d,x,bottom-6,width*2.1f,87,.88f);
  }
  if(z==2&&seed%3!=0){
   int k=seed%3;
   float sway=2.4f*Wave(1.43f*T+at);
   Lit(d,0x9da9bc,"Masonry",x-width*.57f+sway,top-9,width*.99f,Math.Min(177,bottom-top),.94f,1080+k*108,535,108,176);
  }
 }
 // Classify edges once, after the stairs and secondary routes have been joined.
 // Keep the collision lip intact. The opaque core ends inside the broken profile.
 byte OpenSides(SpanPiece s){
  if(s.Ladder)return 0;
  int mask=(s.left>0?1:0)|(s.right<Width?2:0);
  foreach(var b in Pieces){
   if(b.Ladder)continue;
   if(b.right==s.left&&b.y1==s.y0)mask&=~1;
   if(b.left==s.right&&b.y0==s.y1)mask&=~2;
  }
  return (byte)mask;
 }
 void BrokenEdge(Sprite d,SpanPiece s,int side,float x,float y,float depth){
  if(x< -40||x>1960||y>1080)return;
  int zone=s.zone-1,variant=(Pattern(s)/17+side)%2;
  int u=1578+34*(zone*2+side);
  float left=x-(side==1?32:0);
  // Use uncut courses below the cap for long cliff faces.
  for(float at=0;at<depth&&y+at<1080;){
   int v=at==0?0:148;
   float h=Math.Min(depth-at,460-v);
   if(y+at+h>0){
    int shade=at==0?0xffffff:at<500?0x7d8594:0x485269;
    Lit(d,shade,"Masonry",left,y+at,32,h,1,u,4+468*variant+v,32,h);
   }
   at+=h;variant^=1;
  }
 }
 void Structure(Sprite d,int index,bool supports){
  var s=Pieces[index];
  bool bridge=bridges[index];byte sides=openSides[index];
  float x=s.left-CameraX,y=s.y0-CameraY,w=s.right-s.left;
  if(Math.Min(s.y0,s.y1)-CameraY>1080)return;
  int z=s.zone-1;
  bool arch=bridge&&Arch(s);
  var feet=pierFeet[index];
  int bays=feet==null?0:feet.Length-1;
  float l=(sides&1)!=0?16:0,r=(sides&2)!=0?16:0;
  float inset=x+l,inner=w-l-r;
  if(supports){
   if(!bridge){
    Masonry(d,s,inset,Math.Max(s.y0,s.y1)-CameraY+(s.y0==s.y1?trim[z]:54),inner);
   }else if(s.y0==s.y1){
    Shade(d,x+w/2,y+111,w*1.8f,652,.75f);
    for(int i=0;i<=bays;i++)Pier(d,s,PierX(s,i,bays),y+(arch?246:104),i,feet[i]);
   }
   return;
  }
  if(s.y0!=s.y1){
   if(bridge&&w==160&&s.y0-s.y1==80&&z==2){
    // Both abutments meet the adjacent pier feet. Keep the eight
    // landing heights from the actual flight, even at sub-pixel camera X.
    Lit(d,0xc2b9ab,"Waystone",x-1,y+96,162,111,1,772,515,177,119);
    Lit(d,0xa79c82,"Masonry",x+4,y+111,152,86,1,4,380,135,43);
    Lit(d,0xae9f91,"Ledge",x-11,y+193,181,27,1,123,0,189,48);
    Lit(d,0xe9e4ee,"Masonry",x-.5f,y-80,161,188,1,1412,4,160,188);
    for(int j=0;j<s.Treads;j++){
     float dx=w*j/s.Treads,top=s.TreadY(j)-CameraY;
     Lit(d,0xe6e4df,"Waystone",x+dx,top-4.9f,w/s.Treads+.48f,15,1,3+(j+2)*160,205,25,21);
    }
    Shade(d,x+84,y+111,188,55,.69f);
    Lit(d,0xbdb7ab,"Masonry",x+11,y+85,107,116,.95f,1188,535,108,176);
    return;
   }
   int steps=s.Treads;
   float step=w/steps;
   for(int j=0;j<steps;j++){
    float left=x+j*step,sy=s.TreadY(j)-CameraY;
    float end=Math.Min(left+step+1,x+w-r);
    left=Math.Max(left,inset);
    float slice=end-left;
    if(slice<=0||end<0||left>1920||sy>1080)continue;
    float depth=bridge?109:Math.Max(s.y0,s.y1)-CameraY+56-sy;
    float cap=Math.Min(depth,109);
    int seed=Pattern(s);
    if(!bridge&&depth>90){
     string key=z==0||z==3?"forge":z==4?"firehall":"road";
     int u=120+(seed+(int)(j*step))%1280;
     Lit(d,0x8a8185,key,left,sy+89,slice,depth-89,1,u,706,slice,Math.Min(229,depth-89));
    }
    // Wide treads seen from the cistern keep the deck's texel density.
    // Advance along the atlas with each step instead of stretching a 26px strip.
    if(z==3&&step>52){
     Pave(d,s,left,sy,slice,false,(int)(j*step));
     continue;
    }
    int block=(seed+j)&3;
    Lit(d,Blend(pierTint[z],0xffeee5,.44f),"DepthStone",left,sy,slice,cap,1,112*z+28*block+1,s.y1<s.y0?252:380,26,cap);
    Lit(d,0xf8f2ef,"Waystone",left,sy,slice,13,1,3+160*((seed/17+j*7)%12),3+101*z,Math.Min(154,slice),18);
   }
   if(l>0)BrokenEdge(d,s,0,x,y,bridge?109:float.PositiveInfinity);
   if(r>0)BrokenEdge(d,s,1,x+w,s.y1-CameraY,bridge?109:float.PositiveInfinity);
   return;
  }
  if(y< -300&&bridge)return;
  if(bridge)for(int i=0;i<bays;i++){
   float start=i==0?inset:PierX(s,i,bays)-CameraX;
   float finish=i==bays-1?inset+inner:PierX(s,i+1,bays)-CameraX;
   float width=finish-start;
   if(arch){
    int profile=ArchCut(Pattern(s)/11,i);
    if(profile==2)Lit(d,Blend(pierTint[z],0xffffff,.63f),"Waystone",start,y+72,width+1,176,1,5+384*z,892,374,176);
    else Lit(d,z==2?0xd3cfd9:0xdadce7,"Masonry",start,y+72,width+1,176,1,4+448*profile,4+188*z,440,180);
   }
   else if(s.zone==4)d("forge",start,y+69,width+1,48,(Pattern(s)+i*219)%900,753,width,48,1);
   else{
    // The relief is pierced and has transparent endcaps. A solid beam behind
    // it must overlap the neck even where two bays meet over one support.
    Lit(d,pierTint[z],"forge",start,y+69,width+1,46,1,381,742,width+1,46);
    Lit(d,0xa8b4c6,"Ledge",start,y+55,width+1,59,1,3,41,430,90);
   }
   if(z==2&&(Pattern(s)+i)%3!=0){
    float vine=start+width*(.23f+.11f*((Pattern(s)+i)%5));
    Lit(d,0xadb6c4,"Masonry",vine,y+68,112,160,.93f,1080+108*((i+Pattern(s))%3),535,108,176);
   }
  }
  if(y>=-trim[z])Pave(d,s,inset,y,inner,bridge);
  float depthEnd=bridge?(arch?247:s.zone==4?117:115):float.PositiveInfinity;
  if(l>0)BrokenEdge(d,s,0,x,y,depthEnd);
  if(r>0)BrokenEdge(d,s,1,x+w,y,depthEnd);
 }
 void Fixtures(Sprite d,SpanPiece s){
  if(s.y0!=s.y1)return;
  float x=s.left-CameraX,y=s.y0-CameraY;
  if(y<0||y>1933)return;
  // Anchor each group to a specific landing with both jump lips clear.
  switch(s.left){
   case 19300:{
    float height=488;
    float width=height*394/853;
    float center=x+335+width/2;
    int tint=0x8899af;
    Shade(d,center-37,y-height*.32f,width*1.57f,height,.71f);
    Lit(d,tint,"GateBull",x+335,y-height,width,height,1,0,0,394,850);
    Shade(d,center,y-7,width*1.55f,80,.78f);
    Light(d,center+width*.31f,y-34,width*.93f,100,.09f,true);
    break;
   }
   case 43860:case 44510:
    if(Workshop(s))Lit(d,0xcaa694,"ForgeAnvil",x+302,y-179,158,179);
    break;
   default:if(GardenBed(s)){

    float tree=TreePosition(s)-CameraX;
    int seed=Pattern(s)/11;
    float room=550;
    foreach(var over in Pieces){
     if(over.Ladder||!over.Contains(tree+CameraX))continue;
     float gap=s.y0-over.At(tree+CameraX);
     if(gap>0)room=Math.Min(room,gap-210);
    }
    int tone=room<550?0x97a5ad:0xd7bdab;
    float h=Math.Min(room,290+(seed%4)*37);
    if(h>130){
     int which=seed%2;
     float w=h*.25f;
     // Leaves peel away from this crown, then slow and turn as they fall.
     for(int leaf=0;leaf<4;leaf++){
      float f=Wrap(T*(.21f+.023f*leaf)+.237f*leaf+seed*.37f,1);
      float turn=Wave(T*5.13f+leaf*2.73f);
      float px=tree+w*.16f+(77+leaf*29)*f+17*Wave(f*11+seed);
      float py=y-h*(.88f-leaf*.059f)*(1-f*f);
      Lit(d,leaf%2==0?0xf5c170:0xd98953,"LiveFx",px,py,4+9*Math.Abs(turn),6+2*turn,.94f*Wave(f*3.14159f),leaf%2==0?825:782,705,20,12);
     }
     // Wind is strongest at the crown. The rooted end never moves.
     for(int band=0;band<8;band++){
      float bend=(7-band)/7f;
      float shift=bend*bend*(4*Wave(T*1.57f+s.left)+1.2f*Wave(T*3.1f));
      Lit(d,tone,"Masonry",tree-w/2+shift,y-h+band*h/8,w,h/8+1,1,1080+104*which,4+band*51,96,51);
     }
    }
    float bed=room<550?123:151+(seed%4)*29;
    Lit(d,tone,"Masonry",tree-bed*.47f,y-bed*.27f,bed,bed*.27f,1,room<550?1196:1076,424,room<550?208:328,99);
    Shade(d,tree,y,bed*1.45f,49,.94f);
    break;
   }
   if(HasAltar(s.left)){
    float fire=AltarX(s)-CameraX;
    float wind=s.zone==2?.28f:s.zone==1?.12f:.02f;
    bool blue=s.zone==5;
    int bronze=Blend(blue?0x9db3e3:GateTone(s.zone-1),blue?0xaff5ff:0xd39357,(blue?.57f:.24f)*AltarPower(s.left));
    Lit(d,bronze,"FireAltar",fire-68,y-115,136,116,1,0,189,284,235);
    if(blue)MoonFlame(d,fire,y-112,s.left*.01f);
    else Flame(d,fire,y-112,107,s.left*.01f,wind);
   }
   break;
  }
 }
 void GroundLight(Sprite d){
  // Draw onto the receiving surfaces after the deck pass, before the player.
  if(Section==3)Cascade(d,gardenSpill,false);
  if(Section==4)Cascade(d,cistern,true);
  for(int side=-1;side<=1;side+=2){
   float x=(side<0?Left+DoorInset:Right-DoorInset)-CameraX;
   if(x< -380||x>2300)continue;
   float y=Base[Section-(side<0?1:0)]-CameraY;
   Sill(d,x,y,side);
  }
  foreach(var s in Pieces){
   if(s.zone!=Section||s.Ladder||s.y0!=s.y1||s.left>CameraX+2060||s.right<CameraX-140)continue;
   float x=s.left-CameraX,y=s.y0-CameraY;

   if(y< -95||y>1160)continue;
   if(s.left==5580){
    Contact(d,x+172,y,146,1);Contact(d,x+777,y,146,1);
   }
   if(s.left==5580||s.left==19300){
    float width=(s.zone==1?584:488)*394f/853;
    Contact(d,x+335+width/2,y,width,-.82f);
   }
   if(Workshop(s))Contact(d,x+381,y,160,-1);
   if(!HasAltar(s.left))continue;
   float fire=AltarX(s)-CameraX;
   float power=AltarPower(s.left);
   Light(d,fire,y,536,87,.56f*power,s.zone==5);
   Light(d,fire,y+21,326,104,.23f*power,s.zone==5);
   Contact(d,fire,y,112,-.5f,.98f);
  }
 }
 static bool HasAltar(int left){
  switch(left){
   case 1920:case 4120:case 8480:case 13580:case 16580:case 22200:case 25480:
   case 40440:case 42400:case 46190:case 49170:case 53280:case 55930:case 63210:case 64260:return true;
   default:return false;
  }
 }
 // Fit a whole number of pitches between the two landings. The actor
 // and the rendering pass use the same spacing, including partial modules.
 internal static int Rungs(SpanPiece s)=>Math.Max(1,(s.y1-s.y0+15)/30);
 internal float GripCycle=>Climbing?(Pieces[ladder].y1-Y)*Rungs(Pieces[ladder])/(Pieces[ladder].y1-Pieces[ladder].y0):0;
 // Solve the paired links in screen units before projecting the palm or
 // boot. Each support stays on its rung for half a cycle. Reverse travel
 // traverses the same arc, and a stationary character keeps the same grip.
 internal float Pitch=>Climbing?(Pieces[ladder].y1-Pieces[ladder].y0)/(float)Rungs(Pieces[ladder]):30;
 internal static void ClimbAngles(int joint,float phase,float pitch,float ax,float ay,
     float dx,float dy,float ex,float ey,out float upper,out float lower){
  bool arm=joint==6||joint==14;
  bool near=joint<13;
  float swing=Wrap(phase+((arm==near)?0:1),2);
  float lift=Limit(swing-1);
  float transfer=DoorShade(lift);
  float arc=4*lift*(1-lift);
  float up=(arm?6.5f:1.5f)+transfer*2-swing;
  float tx=arm?(near?23:18)-arc*9:(near?13:-4)+arc*7;
  float ty=-up*pitch+(arm?6:-18);
  float x=tx-ax,y=ty-ay;
  float a=(float)Math.Sqrt(dx*dx+dy*dy),b=(float)Math.Sqrt(ex*ex+ey*ey);
  float reach=Math.Min(a+b-.02f,Math.Max(Math.Abs(a-b)+.02f,(float)Math.Sqrt(x*x+y*y)));
  float direction=(float)Math.Atan2(y,x);
  float bend=(float)Math.Acos(Math.Min(1,Math.Max(-1,(a*a+reach*reach-b*b)/(2*a*reach))));
  float first=direction+(arm?bend:-bend);
  float second=(float)Math.Atan2(reach*Math.Sin(direction)-a*Math.Sin(first),reach*Math.Cos(direction)-a*Math.Cos(first));
  upper=first-(float)Math.Atan2(dy,dx);
  lower=second-(float)Math.Atan2(ey,ex);
 }
 void Ladder(Sprite d,SpanPiece s){
  float x=s.left-CameraX,top=s.y0-CameraY,bottom=s.y1-CameraY;
  if(x< -70||x>1990||bottom< -12||top>1284)return;
  int n=Rungs(s),z=s.zone-1;
  float pitch=(bottom-top)/n;
  int face=Blend(pierTint[z],0xffeedc,.38f);
  // Handholds extend above the sill without blocking the walk-off.
  bool continuation=false;
  if(top> -16)foreach(var above in Pieces)
   if(above.Ladder&&above.left==s.left&&above.y1==s.y0){continuation=true;break;}
  if(top> -16&&!continuation){
   for(int side=-1;side<=1;side+=2){
    float post=x+side*34,head=top-184;
    int u=z*112+(side<0?15:83);
    Lit(d,0x170f18,"DepthStone",post-5,head+4,17,187,.75f,u,4,14,180);
    Lit(d,face,"DepthStone",post-8,head,16,185,1,u,4,14,180);
    Lit(d,face,"DepthStone",post-12,head-5,24,23,1,z*112+11,194,24,24);
    Lit(d,face,"DepthStone",post-12,top-29,24,27,1,z*112+11,194,24,24);
   }
  }
  for(int end=0;end<2;end++){
   float y=end==0?top:bottom;
   Shade(d,x+6,y+9,194,45,.95f);
   Lit(d,face,"DepthStone",x-58,y-9,116,20,1,z*112+2,193,108,26);
  }
  for(int i=0;i<n;i+=6){
   int count=Math.Min(6,n-i);
   float y=top+i*pitch,h=count*pitch;
   if(y>1080||y+h< -12)continue;
   Lit(d,0x100d1a,"DepthStone",x-48,y+5,108,h+.45f,.78f,112*z+2,4,108,30*count);
   Lit(d,face,"DepthStone",x-54,y,108,h+.45f,1,112*z+2,4,108,30*count);
  }
  if(Climbing&&Pieces[ladder].left==s.left&&Y>=s.y0&&Y<=s.y1)
   Shade(d,x+3,Y-CameraY-88,187,336,.88f);
  if(z==3||z==4)Light(d,x-29,top+49,140,203,.14f*Flicker(T+s.left));
 }
 // A nearer arcade runs below selected landings. Project from fixed world
 // points around the optical centre. Its depth is independent of actor speed.
 // Screen-space projection for scenery on the far bank. All components of a
 // structure share an anchor, including the feet, coping and rooted plants.
 internal const float MiddleScale=.43f;
 internal float MiddleX(float station)=>960+(station-(CameraX+960-Left))*MiddleScale;
 internal float MiddleY(float level)=>level+(Base[Section-1]-CameraY-735)*.23f;
 static readonly int[] MistStone={0x59657c,0x596e92,0x83616a,0x774539,0x505377};
 void Arcade(Sprite d,int z,float station,float level,int spans,float width,int motif){
  ArcadeAt(d,z,MiddleX(station),MiddleY(level),spans,width,motif,0,station);
 }
 // Different distances between piers, without detaching the ends of a span.
 static float Spacing(int i,int count,int family){
  if(i<=0||i>=count)return 0;
  return (((i*19+family*7+i*i*3)%11)-5)*.03f;
 }
 void FoundryBay(Sprite d,float at,float top,int index,float stage){
  float h=(index*73+(int)stage)%4*39+117;
  int style=((int)stage/10+index*3)%5;
  float w=style==0?136:style==2?106:74;
  if(style==1){
   // Open furnace recess set back behind the landing.
   h=231;
   Lit(d,0x704d45,"forge",at-102,top-159,204,158,1,352,698,280,169);
   Shade(d,at,top-65,230,210,.96f);
   Lit(d,0x8b655a,"Waystone",at-116,top-166,232,101,1,1157,892,374,176);
   for(int sign=-1;sign<=1;sign+=2)
    Lit(d,0x936352,"Masonry",at+sign*96-23,top-74,46,72,1,900,568,80,180);
   Lit(d,0xb98562,"Ledge",at-124,top-184,248,26,1,98,0,261,52);
   Light(d,at,top-32,179,84,.58f*Flicker(T+stage));
  }else if(style==4){
   Lit(d,0x926351,"Waystone",at-138,top-169,276,103,1,1157,892,374,176);
   Lit(d,0x8a664b,"Ledge",at-150,top-187,300,31,1,45,2,338,58);
   for(int side=-1;side<=1;side+=2)
    Lit(d,0x83584a,"Masonry",at+side*117-22,top-74,44,76,1,900,568,80,180);
   return;
  }
  float mouth=top-h;
  if(style!=1)Lit(d,0xc18f7e,"Waystone",at-w/2,mouth,w,h-3,1,1156+(style%2)*190,515,178,360);
  else Lit(d,0xc18f7e,"Waystone",at-w/2,mouth,w,51,1,1346,515,178,150);
  Lit(d,0x9a7563,"Ledge",at-w*.66f,mouth-14,w*1.32f,24,1,131,0,167,43);
  Shade(d,at,mouth+16,w*1.23f,36,.91f);
  float puff=Wrap(.25f*T+index*.53f+stage,1);
  Veil(d,0,1920,at-109+46*puff,mouth-107-136*puff,219,156,0x998389,.41f*Wave(puff*3.14159f));
  Light(d,at,mouth,w*2.02f,81,.25f*Flicker(T+stage+index));
 }
 void ArcadeAt(Sprite d,int z,float x,float y,int spans,float width,int motif,int plain,float station=0){
  bool bare=plain!=0;
  if(x>2020||x+width*spans< -100||y>1460)return;
  float h=width*.40f,post=width*.156f;
  int tone=bare?plain:MistStone[z];
  int trim=Blend(tone,pierTint[z],.22f);
  float pitch=width;
  int offset=motif+z*13+spans;
  bool vary=!bare||z==1||z==2||(z==0&&pitch==188);
  for(int i=0;i<=spans;i++){
   float delta=vary?Spacing(i,spans,offset):0;
   float at=x+(i+delta)*pitch;
   width=pitch*(1+(vary?Spacing(i+1,spans,offset):0)-delta);
   if(at+width< -120||at>2040)continue;
   bool end=i==0||i==spans;
   if(end)Lit(d,tone,"Masonry",at-post*.5f,y,post,h,1,900,4+188*z,80,180);
   if(i<spans){
    int profile=ArchCut(offset,i);
    if(profile==2)Lit(d,trim,"Waystone",at,y,width+1,h+1,1,5+384*z,892,374,176);
    else Lit(d,tone,"Masonry",at,y,width+1,h+1,1,4+448*profile,4+188*z,440,180);
    Lit(d,trim,"Ledge",at,y-10,width+1,18,1,0,0,437,44);
   }
   for(float top=y+h-4;top<1080;top+=post*2.2f)
    Lit(d,tone,"Masonry",at-post/2,top,post,post*2.2f+1,1,900,4+188*z,80,180);
   Lit(d,trim,"Masonry",at-post*.68f,y+h-16,post*1.36f,23,1,1080+102*(motif%3),720,100,64);
   Shade(d,at,y+h+4,post*1.6f,33,.52f);
   if(bare)continue;
   if(end||z==0||z==4){
    float cap=z==0?91:post*1.47f;
    Lit(d,trim,"Ledge",at-cap/2,y-13,cap,24,1,131,0,167,43);
    Shade(d,at,y+12,cap*1.4f,12,.49f);
   }
   if(z==0||z==4){
    float col=z==0?(i==spans?166:290):pitch*(i%3==1?.8f:.54f);
    if(z==4&&i<spans&&(i+motif)%2==1){
     float height=col+62;
     Lit(d,0x95829c,"IranStone",at+3,y-height,width-5,height,1,932,4,352,704);
     Shade(d,at+.5f*width,y-height+20,width,71,.66f);
    }
    Post(d,at,y-9,col*.27f,col,trim);
    if(z==0&&i<spans-1){
     if(i==(spans-2)/2)Lit(d,trim,"Relief",at-2,y-col-98,width+5,91);
     else {
      Lit(d,tone,"Ledge",at-2,y-col-98,width+4,91,1,0,0,437,85);
      Lit(d,trim,"Ledge",at-2,y-col-34,width+4,26,1,0,0,437,44);
     }
     Lit(d,trim,"Ledge",at-26,y-col-108,width+52,21,1,0,0,437,44);
    }
    if(z==4){
     // A low balustrade in the hall, below the far altar.
     Lit(d,trim,"Ledge",at-18,y-col-16,36,12,1,131,0,167,43);
     if(i<spans&&(i+motif)%2==0)Lit(d,trim,"Ledge",at-3,y-pitch*.52f-16,width+6,10,1,0,0,437,44);
    }
   }else if(z==2&&i!=1){
    int count=(i+motif)%2+1;
    for(int k=0;k<count;k++){
     float high=121+(i*73+k*43+motif*61)%119;
     float cx=at+42*k-16,wide=high*.235f;
     for(int j=0;j<6;j++){
      float sway=(5-j)*.44f*Wave(T*1.3f+i+2*k);
      Lit(d,0x656578,"Masonry",cx-wide/2+sway,y-8-high+j*high/6,wide,high/6+1,1,1080+104*(i%2),4+68*j,96,68);
     }
    }
    Lit(d,trim,"Masonry",at-54,y-37,111,32,1,1080,424,322,99);
   }else if(z==3&&i>0&&i<spans){
    FoundryBay(d,at,y,i,station);
   }
  }
  if(bare)return;
  width=pitch;
  // A local veil lowers distant contrast without touching the playable deck.
  Veil(d,0,1920,x-210,y-345,spans*width+420,595,z==3?0x946151:z==2?0xd7968c:0x879bcf,z==3?.28f:.62f);
  if(z==1||z==4){
   // Haze follows the structure. Overlapping banks soften the end piers.
   for(int i=0;i<=spans;i+=2)
    Veil(d,0,1920,x+(i-1.8f)*width,y-165,width*3.6f,504,z==1?0x9bb6e1:0x837dac,.48f);
  }
 }
 // Each depth band has its own world anchor. Pan and height are relative to
 // the local landing, never to the traveller's pose or movement direction.
 // Page order follows the route. Draw only the transparent parts of a plant.
 // Hold each destination still on its supporting plane. Offsetting the source
 // within the four-pixel alpha guard gives subpixel wind even on rounded GUI rects.
 internal static readonly string[] Plants={"FloraTak","FloraUrs","FloraAnar","FloraPesteh","FloraYas"};
 void Plant(Sprite d,int region,(int x,int y,int u,int v,int w,int h,float pull)[] parts,float dx,float dy,float size=1){
  float t=T*(region==1?1.64f:region==4?.75f:1.13f);
  float gust=Wave(t+region)*.68f+.32f*Wave(t*2.39f+.64f);
  for(int i=0;i<parts.Length;i++){
   var q=parts[i];
   float x=dx+q.x*size,y=dy+q.y*size;
   if(x>1920||x+q.w*size<0||y>1080||y+q.h*size<0)continue;
   float shift=q.pull==0?0:q.pull*(gust+.32f*Wave(t*2.71f+i*2.38f+q.y*.013f));
   d(Plants[region],x,y,q.w*size,q.h*size,q.u-shift,q.v+shift*.18f,q.w,q.h,1);
  }
 }
 void StoneValley(Sprite d){
  float x=-210-(CameraX+960-3638)*.24f,y=788-(CameraY+220)*.15f;
  ArcadeAt(d,0,x,y,14,188,0,0x65617a);
  Veil(d,0,1920,x-120,y-215,2850,516,0x91a0b2,.81f);
  float pan=CameraX+960-11260, rise=CameraY+340;
  // Keep each roof, its columns and the deck below on the same parallax plane.
  x=-565-pan*.42f;y=574-rise*.25f;
  if(x<1980&&x+3400> -60){
   ArcadeAt(d,0,x,y,10,340,0,0x67647c);
   for(int j=0;j<=10;j++){
    float at=x+j*340;
    if(j==3||j==8){
     Lit(d,0x736979,"IranStone",at-105,y-356,210,349,1,932,4,352,704);
    }
    if(j!=3&&j!=8)Post(d,at,y-8,91,336,0x756f8b);
    Shade(d,at,y-9,129,18,.76f);
    if(j<10)Lit(d,0x736276,"Ledge",at-2,y-375,345,35,1,24,1,391,44);
    if(j==3||j==8)Lit(d,0x897384,"Ledge",at-118,y-357,236,29,1,81,0,271,53);
   }
   Veil(d,0,1920,x-140,y-419,3680,578,0x849ec3,.68f);
  }
  x=960-pan*.71f;y=695-rise*.52f;
  if(x-1270>1920||x+1270<0)return;
  ArcadeAt(d,0,x-1248,y+8,6,416,1,0x847685);
  for(int side=-1;side<=1;side+=2){
   for(int i=0;i<3;i++){
    float at=x+side*(i==0?418:i==1?(side>0?862:805):1194);
    Lit(d,0x9c8f94,"Masonry",at-87,y-35,174,40,1,1080,720,100,64);
    Shade(d,at,y-34,242,41,.87f);
    if(i==2){
     for(int j=0;j<2;j++)Lit(d,0xd2bbbc,"IranStone",at-100,y-612+j*289,200,292,1,1182,720,234,344);
    }else Post(d,at,y-34,i==1?145:164,578,i==1?0xb6a190:0xccb092);
    Shade(d,at,y-607,215,47,.63f);
   }
   float altar=x+side*611;
   Lit(d,0xa68479,"Ledge",altar-126,y-86,252,87);
   TempleFire(d,altar,y-86,1,side*5.3f);
  }
  for(int j=-3;j<3;j++){
   float at=x+416*j;
   Lit(d,0x887883,"Ledge",at,y-752,417,118,1,12,0,407,102);
   Lit(d,0xc4a081,"Ledge",at,y-647,417,44,1,20,1,397,43);
  }
  Plant(d,0,GroveAtlas.FloraTak,x-960,y-695);
  Veil(d,0,1920,x-1260,y-293,2540,357,0x8092b0,.31f);
 }
 void TempleFire(Sprite d,float x,float floor,float scale,float seed){
  if(x< -213||x>2133||floor<0||floor>1460)return;
  float h=111*scale;
  Shade(d,x,floor,193*scale,24,.94f);
  Lit(d,0xc6a98d,"FireAltar",x-h*.61f,floor-h,h*1.22f,h+1,1,0,189,284,235);
  Flame(d,x,floor-h+6*scale,81*scale,seed,.06f);
  Light(d,x,floor-6,220*scale,41,.18f*Flicker(T+seed));
 }
 void AqueductRows(Sprite d){
  float pan=CameraX+960-18410,rise=CameraY+620;
  float x=-205-pan*.20f,y=391-rise*.16f;
  ArcadeAt(d,1,x,y,15,202,1,0x566381);
  Veil(d,0,1920,x-160,y-242,3420,552,0xaabade,.84f);
  Veil(d,0,1920,x+352,y-130,1690,517,0x8b9fbd,.54f);
  x=-276-pan*.55f;y=653-rise*.34f;
  ArcadeAt(d,1,x,y,3,365,0,0x758099);
  ArcadeAt(d,1,x+1953,y-133,4,286,1,0x7c8396);
  Veil(d,0,1920,x-180,y-253,3620,520,0x98acd8,.41f);
 }
 void Cypress(Sprite d,float x,float baseY,float h,int seed,int tint,float a=1){
  float w=h*.234f;
  if(x+w<0||x-w>1920)return;
  for(int j=0;j<8;j++){
   float t=(7-j)/7f;
   float bend=t*t*h*(.009f*Wave(T*1.47f+seed)+.003f*Wave(T*3.32f+seed*3));
   Lit(d,tint,"Masonry",x-w/2+bend,baseY-h+j*h/8,w,h/8+1,a,1080+104*(seed&1),4+j*51,96,51);
  }
 }
 void Roses(Sprite d,float x,float y,float width,int tint){
  Lit(d,tint,"Masonry",x-width/2,y-width*.27f,width,width*.27f,1,1076,424,328,99);
 }
 void GardenEdge(Sprite d,float x,float y,int count,int seed,int tone){
  for(int j=0;j<count;j++){
   float cx=x+j*186;
   if((seed+j)%3!=1)Cypress(d,cx,y,186+(j*83+seed*57)%169,seed+2*j,tone);
   Roses(d,cx+11,y,165+(j%2)*49,tone);
  }
 }
 void CypressBanks(Sprite d){
  float pan=CameraX+960-30595,rise=CameraY+1320;
  float x=-118-pan*.32f,y=617-rise*.21f;
  if(x< -2430)return;
  ArcadeAt(d,2,x,y,9,256,0,0x796571);
  for(int j=0;j<17;j++){
   if(j>=5&&j<11||j==2||j==13)continue;
   Cypress(d,x+j*140,y-3,153+(j*167)%184,j,0x8f898e,.91f);
  }
  Veil(d,0,1920,x-250,y-394,2800,545,0xa999b4,.56f);
  x=-205-pan*.69f;y=704-rise*.47f;
  for(int j=0;j<2;j++){
   float start=x+1600*j;
   if(start>2050||start< -1550)continue;
   ArcadeAt(d,2,start,y,3+j,364,1,0x976968);
   float at=start+150+j*35;
   Cypress(d,at+60,y,531,14+j,0xb2a097);
   Cypress(d,at+301,y,393,7+j,0x98888a);
   if(j==1)Cypress(d,at+475,y,486,4+j,0x9a8c83);
   Roses(d,at+185,y,321,0xad8484);
   Roses(d,at+474,y,284,0x936c74);
  }
 }
 void WaterTerraces(Sprite d){
  float pan=CameraX+960-37000,rise=CameraY+580;
  float x=-515-pan*.38f,y=364-rise*.20f;
  if(x>2030||x+3250<0)return;
  ArcadeAt(d,2,x,y,13,245,1,0x826974);
  Veil(d,0,1920,x-130,y-213,3530,605,0xc6a1a7,.65f);
  x=960-pan*.59f;y=673-rise*.39f;
  if(x>3670||x< -1750)return;
  for(int side=0;side<2;side++){
   float a=x+(side==0?-1492:441),lip=y-(side==0?431:347);
   if(a>2020||a< -1180)continue;
   ArcadeAt(d,2,a,lip,3,316,side,0xad8278);
   for(int j=0;j<3;j++){
    float at=a+316*j;
    Lit(d,0xc69778,"Ledge",at,lip-37,317,39,1,11,0,414,57);
    Lit(d,0xb5937c,"Masonry",at-19,lip-57,38,50,1,1080,720,100,64);
   }
   float outlet=a+(side==0?938:9),w=side==0?57:46;
   Lit(d,0xa5857a,"Masonry",outlet-49,lip+11,98,y-lip,1,900,568,80,180);
   Lit(d,0x987161,"Masonry",outlet-62,lip-73,124,78,1,4,380,440,180);
   Lit(d,0xc0a176,"Ledge",outlet-71,lip-83,142,19,1,30,0,371,45);
   Lit(d,0x987161,"Masonry",outlet-54,lip-14,108,42,1,1296,720,100,64);
   Shade(d,outlet,lip+12,132,37,.93f);
   for(int k=0;k<2;k++){
    float v=Wrap(-T*(298+k*69)+side*91+k*162,512);
    Lit(d,0xcadcec,"LiveFx",outlet-w*.5f+k*2,lip+12,w+3*k,y-lip-6,k==0?.82f:.58f,1025,v,94,512);
   }
   Light(d,outlet,lip+16,86,9,.52f,true);
   Veil(d,0,1920,outlet-151,y-82,302,131,0xd0dbea,.84f);
   Light(d,outlet,y-1,187,24,.65f+.12f*Wave(T*7),true);
  }
  // A continuous stone basin follows both outflows when the player climbs.
  for(int i=-5;i<5;i++){
   float at=x+i*350;
   Lit(d,0x536683,"Ledge",at,y+4,351,76,1,20,6,397,57);
   Light(d,at+172+17*Wave(T*1.3f+i),y+4,452,16,.31f,true);
  }
  ArcadeAt(d,2,x-1750,y+41,10,350,1,0x977475);
  Veil(d,0,1920,x-1620,y-249,3280,392,0x94bbd4,.59f);
  Plant(d,2,GroveAtlas.FloraAnar,x-960,y-673);
 }
 // The halls occupy individual stretches of existing landings. Keep their
 // moving parts separate from the stone modules, on the same projected plane.
 void Guardians(Sprite d){
  float pan=CameraX+960-6050,rise=CameraY+380;
  float x=960-pan*.74f,y=700-rise*.53f;
  if(x< -1350||x>3270)return;
  float rear=960-pan*.48f,deck=632-rise*.32f;
  ArcadeAt(d,0,rear-792,deck,3,528,0,0x635d74);
  for(int side=-1;side<=1;side+=2)Post(d,rear+side*264,deck-9,97,352,0x77768b);
  Lit(d,0x817483,"Ledge",rear-324,deck-403,648,46,1,0,0,437,54);
  Veil(d,0,1920,rear-890,deck-420,1780,571,0x808eb4,.76f);
  ArcadeAt(d,0,x-1284,y+7,6,428,0,0x817888);
  for(int side=-1;side<=1;side+=2){
   float mid=x+side*484;
   for(int j=0;j<2;j++){
    float wing=x+side*(831+j*291);
    float top=y-523+j*92;
    Lit(d,0xbfabb0,"IranStone",wing-148,top,296,y-top+6,1,854,720,320,344);
    Lit(d,0xcab7b4,"IranStone",wing-150,top,300,176,1,1424,720,484,344);
   }
   Lit(d,0xc3b1b4,"IranStone",mid-210,y-668,420,349,1,4,720,412,344);
   Lit(d,0xc3b1b4,"IranStone",mid-210,y-324,420,330,1,4,720,412,344);
   float pier=mid+side*183;
   Lit(d,0xc8bcc4,"IranStone",pier-87,y-656,174,328,1,1182,720,234,344);
   Lit(d,0xb0a8b4,"IranStone",pier-87,y-329,174,333,1,1182,720,234,344);
   float at=mid-side*44;
   Lit(d,0xc2b6b0,"IranStone",at-151,y-126,302,128,1,854,720,320,344);
   Shade(d,at,y-332,514,620,.92f);
   Lit(d,0xb8a9a0,"GateBull",at-118,y-610,236,504,1,side<0?0:394,0,side<0?394:-394,850);
   Shade(d,at,y-109,360,36,.99f);
   Light(d,at-side*60,y-129,257,135,.17f);
   // The fastening stays on the lintel, only the cut fabric bends.
   for(int j=0;j<20;j++){
    float trim=Math.Max(0,j-13)*5.6f;
    float sway=Wave(T*1.88f+j*.26f+side)*j*.37f;
    Lit(d,0x988794,"palace",pier-41+sway+trim,y-610+j*13,83-2*trim,14,1,386+trim,84+j*13,83-2*trim,14);
   }
  }
  for(int j=-1;j<=1;j++)
   Lit(d,0xe5c9ad,"IranStone",x+j*488-245,y-774,490,162,1,1424,720,484,344);
  Lit(d,0xc5b197,"Ledge",x-190,y-732,380,118);
  Veil(d,0,1920,x-1020,y-274,2040,318,0x7b8eb9,.31f);
 }
 void RoyalVault(Sprite d){
  float x=960-(CameraX+960-60000)*.72f,y=698-(CameraY+1480)*.47f;
  if(x< -1270||x>3190)return;
  ArcadeAt(d,4,x-1200,y+8,6,400,1,0x675874);
  Shade(d,x,y-260,1020,1120,.86f);
  Veil(d,0,1920,x-431,y-567,862,607,0x8a88ad,.64f);
  Lit(d,0xc3b6cf,"IranStone",x-460,y-704,920,704,1,4,4,920,704);
  for(int side=-1;side<=1;side+=2){
   float pier=x+side*510;
   float niche=x+side*770;
   Lit(d,0x9b91ad,"IranStone",x+side*1040-161,y-520,322,527,1,854,720,320,344);
   Lit(d,0xb9aac0,"IranStone",niche-176,y-704,352,708,1,932,4,352,704);
   if(side>0)Lit(d,0xa69ab1,"IranStone",niche-145,y-365,290,239,1,1424,720,484,344);
   for(int j=0;j<2;j++)
    Lit(d,0xc2b0b9,"IranStone",pier-95,y-704+j*352,190,354,1,1182,720,234,344);
   float at=x+side*424;
   Shade(d,at,y-3,211,31,.91f);
   Lit(d,0x9e94b9,"FireAltar",at-68,y-114,136,116,1,0,189,284,235);
   MoonFlame(d,at,y-111,side*13);
  }
  for(int i=-2;i<2;i++)Lit(d,0x988999,"IranStone",x+473*i,y-985,475,295,1,1424,720,484,344);
  Veil(d,0,1920,x-881,y-341,1762,497,0x7d81bc,.48f);
 }
 // Offsets refer to independent silhouettes in Highland, one per landmark.
 static readonly int[] keepU={4,332,550,740,1026,1262,1538};
 static readonly int[] keepWidth={320,210,182,278,228,268,260};
 static readonly float[] lightU={0,.0f,.03f,0,-.18f,.23f,0};
 static readonly float[] lightV={.303f,.66f,.32f,.466f,.36f,.188f,.352f};
 void Rampart(Sprite d,float x,float y,int n,float pitch,float baseY,int tint){
  int phase=n==8?1:pitch>369?3:n%4;
  for(int j=0;j<n;j++){
   float start=x+pitch*j;
   if(start+pitch<0||start>1920)continue;
   int part=(phase+j+(j/4)*2)%4;
   float at=y+((j*3+phase)%5-2)*Math.Min(17,pitch*.052f);
   if(at>=baseY||at>1080)continue;
   float h=Math.Min(baseY-at,pitch*.94f);
   Lit(d,tint,"Highland",start,at,pitch+1,h,1,4+450*part,666,442,394);
   // The lower course contains no skyline. Keep it continuous below the camera.
   for(float row=at+h-1;row<baseY&&row<1080;row+=181)
    Lit(d,tint,"Highland",start,row,pitch+1,Math.Min(baseY-row+1,182),1,1354,846,442,211);
   if(n>1&&(j==0||j==n-1)){
    float edge=j==0?start:start+pitch;
    float cap=at+h*(part==2&&j==0?.28f:.12f);
    float wide=n==8?43:79;
    for(float row=cap;row<baseY&&row<1080;row+=211)
     Lit(d,tint,"Waystone",edge-wide*.5f,row,wide,Math.Min(baseY-row+1,212),1,388,515,178,360);
    Lit(d,tint,"Ledge",edge-wide*.66f,cap-19,wide*1.32f,32,1,31,1,256,54);
    Shade(d,edge,cap+14,wide*1.82f,41,.66f);
   }
  }
 }
 void Bastion(Sprite d,float x,float y,float width,float floor,int tint,int style){
  if(x+width<0||x-width>1920)return;
  float h=floor-y;
  float foot=width*(1-10f/keepWidth[style]);
  for(float row=floor-2;row<1080;row+=198)
   Lit(d,tint,"Highland",x-foot/2,row,foot,199,1,1354,846,442,211);
  Lit(d,tint,"Highland",x-width/2,y,width,h,1,keepU[style],4,keepWidth[style],650);
  if(style!=2&&style!=4)Light(d,x+lightU[style]*width,y+lightV[style]*h,width*.44f,h*.15f,.27f*Flicker(T+style*6.3f));
 }
 void Citadel(Sprite d){
  float pan=CameraX+960-21680,rise=CameraY+560;
  float x=960-pan*.41f,y=749-rise*.25f;
  if(x< -1910||x>3830)return;
  Rampart(d,x-1560,y-552,4,361,1110,0x918ca2);
  Rampart(d,x-120,y-334,4,374,1110,0x8d849f);
  Bastion(d,x-633,y-727,327,y+80,0xc6bfc8,0);
  Bastion(d,x-255,y-545,183,y+71,0xbeb5c7,1);
  Bastion(d,x-104,y-410,152,y+56,0x9f9eb4,2);
  Bastion(d,x+465,y-696,283,y+69,0xd6c9d0,3);
  Veil(d,0,1920,x-1980,y-607,3690,819,0xa5b7df,.81f);
  Veil(d,0,1920,x-1487,y-420,3282,589,0xa8b7e7,.86f);
  x=960-pan*.67f;y=706-rise*.44f;
  if(x< -1690||x>3610)return;
  for(int i=0;i<4;i++)Rampart(d,x-1436+i*218,y-463+i*73,1,222,y+84,0xa1a1af);
  Rampart(d,x+405,y-188,3,343,y+77,0xb0a7ac);
  Bastion(d,x-518,y-329,221,y+146,0xc2b6b9,4);
  Bastion(d,x+639,y-428,246,y+128,0xe2c6be,5);
  Bastion(d,x+922,y-613,254,y+69,0xbdb3c8,6);
  Rampart(d,x-1476,y-114,8,369,y+83,0x848299);
  Veil(d,0,1920,x-1705,y-370,3550,488,0x88a5ca,.76f);
  ArcadeAt(d,1,x-1496,y,8,374,1,0x85778b);
  TempleFire(d,x-645,y-4,.76f,31);
  Plant(d,1,GroveAtlas.FloraUrs,x-960,y-706);
 }
 void MiddleDistance(Sprite d,int z){
  switch(z){
   case 0:StoneValley(d);Guardians(d);break;
   case 1:AqueductRows(d);Citadel(d);break;
   case 2:CypressBanks(d);WaterTerraces(d);break;
   case 3:Arcade(d,z,1320,612,5,249,1);Arcade(d,z,5630,585,4,270,0);Arcade(d,z,10700,674,3,235,2);break;
   case 4:Arcade(d,z,1190,662,4,162,1);Arcade(d,z,9380,646,3,295,1);RoyalVault(d);break;
  }
 }
 internal const float NearScale=1.21f;
 internal static float ProjectNear(float world,float camera,float pivot)=>
  pivot+(world-camera-pivot)*NearScale;
 // Short foreground sections stay below the traversable shelf and fade
 // before a descent can put the railing in front of the lower landing.
 Sprite apronDraw;
 float apronAlpha;
 void DrawApron(string key,float x,float y,float w,float h,float u,float v,float sw,float sh,float opacity){
  screenDraw(key,x,y,w,h,u,v,sw,sh,opacity*apronAlpha);
 }
 void LowGarden(float station,float floor,bool west){
  float x=722-(CameraX+960-station)*(west?1.56f:1.43f);
  float y=(west?990:1054)-(CameraY+735-floor)*1.36f;
  if(x>1980||x< -610||y<834||y>1180)return;
  apronAlpha=DoorShade(Limit((y-834)/125));
  if(apronDraw==null)apronDraw=DrawApron;
  var d=apronDraw;
  ArcadeAt(d,2,x,y,2,274,0,0x815964);
  for(int j=0;j<=2;j++){
   float at=x+j*274;
   Lit(d,0x916762,"Masonry",at-41,y-34,82,53,1,1080+108*j,720,100,64);
   Lit(d,0xb48a70,"Ledge",at-53,y-42,106,22,1,131,0,167,43);
   Shade(d,at,y+11,128,35,.75f);
   if(j==2)continue;
   Roses(d,at+137,y-2,j==1?282:236,0x906677);
   Lit(d,0x77758a,"Masonry",at+50,y,116,155,.95f,1080+108*j,535,108,176);
  }
 }
 void Foreground(Sprite d){
  if(Balanced&&Section==3){LowGarden(30595,-585,true);LowGarden(36840,155,false);}
  foreach(var s in Pieces){
   if(s.zone!=Section||s.Ladder||s.y0!=s.y1||s.left>CameraX+1930||s.right<CameraX)continue;
   int bays;
   switch(s.left){
    case 5580:case 8480:case 15850:case 18300:case 23690:case 32320:
    case 34720:case 49170:case 55170:case 59540:case 60770:bays=2;break;
    case 4120:case 7310:case 11860:case 25480:case 36850:case 42400:
    case 43180:case 57580:case 63210:bays=1;break;
    case 22200:case 29710:case 44510:bays=3;break;
    default:continue;
   }
   // On tiered routes use only the lowest frontage at that world location.
   if(s.left==7310&&s.y0<500||s.left==34720&&s.y0<0||s.left==44510&&s.y0<500||
      s.left==55170&&s.y0<0||s.left==59540&&s.y0< -100||s.left==63210&&s.y0<0)continue;
   int z=s.zone-1,seed=Pattern(s)/23;
   float width=Math.Min(s.right-s.left-108,398*bays)*NearScale;
   float x=ProjectNear((s.left+s.right)*.5f,CameraX,960)-width/2;
   float y=ProjectNear(s.y0+106+seed%46,CameraY,540);
   if(y>1190||x>2070||x+width< -150)continue;
   float bay=width/bays;
   int tint=Blend(pierTint[z],0x100e21,.48f);
   Shade(d,x+width/2,y+71,width*1.48f,360,.76f);
   for(int i=0;i<bays;i++){
    float at=x+i*bay;
    if(at>1920||at+bay<0)continue;
    Lit(d,tint,"Masonry",at,y, bay+1,178,1,4+448*((seed+i)%2),4+188*z,440,180);
    Lit(d,Blend(tint,pierTint[z],.29f),"Ledge",at,y-19,bay+1,42,1,0,0,437,44);
    if(z==2){
     Lit(d,0x797f78,"Masonry",at+bay*.14f,y-78,bay*.74f,71,1,1080,424,322,99);
     Lit(d,0x676c73,"Masonry",at+bay*.25f,y-11,103,148,1,1080+108*(i%3),535,108,176);
    }
   }
   for(int i=0;i<=bays;i++){
    float cx=x+i*bay;
    if(cx< -100||cx>2020)continue;
    for(float at=y+18;at<1080;at+=204)
     Lit(d,tint,"Masonry",cx-43,at,86,205,1,900,4+188*z,80,180);
    Lit(d,tint,"Masonry",cx-53,y-29,106,68,1,1080+108*((seed+i)%3),720,100,64);
    Lit(d,Blend(tint,0xbba493,.21f),"Ledge",cx-64,y-47,128,31,1,131,0,167,43);
    Shade(d,cx,y+44,158,38,.94f);
    if(z==3||z==4)Light(d,cx+24,y-35,210,125,.22f*Flicker(T+seed+i));
   }
  }
 }
 // Keep camera and collisions smooth while the visual pose uses discrete treads.
 internal bool StairUnderfoot(out SpanPiece flight){
  flight=default;
  if(!Active||!Grounded||PortalSide!=0)return false;
  foreach(var s in Pieces){
   if(s.zone!=Section||s.Ladder||s.y0==s.y1||X<s.left-92||X>s.right+92)continue;
   float at=Math.Max(s.left,Math.Min(s.right,X));
   if(Math.Abs(s.At(at)-Y)>1)continue;
   flight=s;return true;
  }
  return false;
 }
 internal float SoleRise(SpanPiece s,float offset){
  return Y-s.At(Math.Max(s.left,Math.Min(s.right,X+offset)));
 }
 // The route, animated altar and both character renderers use the same clock.
 static readonly int[] Ambient={0xf0f4ff,0xcadffd,0xffe9d8,0xf4dfd5,0xd5def7};
 static readonly float[] KeyCast={-69,45,64,-42,51};
 internal int BodyLight{get;private set;}=0xffffff;
 internal float Bounce{get;private set;}
 internal float CastLength{get;private set;}
 internal static float AltarX(SpanPiece s)=>s.left+.52f*(s.right-s.left);
 float AltarPower(int left)=>Flicker(T+107*.713f+left*.01f);
 void LightTraveler(int zone){
  float x=PortalSide==0?X:CameraX+PortalX(X-CameraX),y=Y-Rise;
  float side=0;
  Bounce=0;
  foreach(var s in Pieces){
   if(s.zone!=Section||s.Ladder||s.y0!=s.y1||!HasAltar(s.left))continue;
   float dx=x-AltarX(s),dy=y-s.y0;
   if(Math.Abs(dx)>=415||Math.Abs(dy)>=236)continue;
   float fall=Limit(1-dx*dx/(415*415)-dy*dy/(236*236));
   float weight=fall*fall*AltarPower(s.left);
   if(weight>Bounce){Bounce=weight;side=dx/Math.Max(105,Math.Abs(dx));}
  }
  BodyLight=Blend(Ambient[zone],zone==4?0xf1f9ff:0xfff3d6,Bounce);
  CastLength=KeyCast[zone]*(1-Bounce)+side*147*Bounce;
 }
 // Cache the occupied intervals of the painted cel while its atlas is readable.
 // The lowest row keeps the two soles separate. No pixel reads during play.
 const int CastBands=10;
 struct InkBand {internal float centre,width,above;}
 InkBand[] ink;
 internal int ShadowPose=-1;
 internal bool MirrorPose=false;
 internal void ReadSilhouette(int pose,int count,int w,int h,int standing,Func<int,int,bool> opaque){
  if(ink==null||ink.Length!=count*(CastBands+1))ink=new InkBand[count*(CastBands+1)];
  float scale=Scale/standing;
  int stride=Math.Max(1,w/64),foot=h-1;
  bool Marked(int row){
   for(int i=0;i<w;i+=stride)if(opaque(i,row))return true;
   return false;
  }
  while(foot>0&&!Marked(foot))foot--;
  for(int j=0;j<=CastBands;j++){
   int y=j<2?Math.Max(0,foot-Math.Max(1,h/65)):Math.Max(0,foot-(j-1)*foot/CastBands);
   int a=w,b=0;
   for(int i=j==1?w/2:0;i<(j==0?w/2:w);i+=stride){
    if(!opaque(i,y))continue;
    a=Math.Min(a,i);b=i+stride;
   }
   ink[pose*(CastBands+1)+j]=new InkBand{centre=(a+b-w)*.5f*scale,width=Math.Max(0,b-a)*scale,above=(foot-y)*scale};
  }
 }
 // Crop the soft mask and its destination together at each receiving edge.
 void StoneShadow(Sprite draw,float left,float right,float centre,float y,float width,float height,float alpha){
  float origin=centre-width*.5f;
  float l=Math.Max(left,origin),r=Math.Min(right,origin+width);
  if(l>=r)return;
  // Positions near the far end of the route lose precision in world space.
  float u0=Limit((l-origin)/width),u1=Limit((r-origin)/width);
  if(u1>u0)draw("ContactShadow",l-CameraX,y-CameraY,r-l,height,u0*128,0,(u1-u0)*128,64,alpha);
 }
 void CastOnStone(Sprite draw,SpanPiece s){
  int at=ShadowPose*(CastBands+1);
  bool mask=ClassicTraveler&&ink!=null&&ShadowPose>=0&&at+CastBands<ink.Length;
  void Patch(float centre,float width,float y,float height,float alpha)=>
   StoneShadow(draw,s.left,s.right,centre,Y+y,width,height,alpha);
  if(!mask){Patch(X+CastLength*.23f,137,-6,24,.86f);return;}
  for(int j=0;j<=CastBands;j++){
   var band=ink[at+j];if(band.width<=0)continue;
   float t=band.above/Scale,centre=X+(MirrorPose?-band.centre:band.centre)+CastLength*t;
   if(j<2)Patch(centre,band.width*1.5f+9,-5,13,.97f);
   else Patch(centre,band.width+12+42*t,-5+5*t,13+9*t,(.35f-.23f*t)*(.72f+.28f*Bounce));
  }
 }
 void StepShadow(Sprite draw,SpanPiece s){
  int count=s.Treads;
  float stride=(s.right-s.left)/(float)count;
  // Intersect the whole footprint, even if a long tread's centre is outside it.
  const float half=76;
  // Continue the same contact patch over a real adjoining landing only.
  if(X-half<s.left||X+half>s.right){
   foreach(var flat in Pieces){
    if(flat.Ladder||flat.zone!=s.zone||flat.y0!=flat.y1)continue;
    if((flat.right==s.left&&flat.y0==s.y0)||(flat.left==s.right&&flat.y0==s.y1))
     StoneShadow(draw,flat.left,flat.right,X,flat.y0-5,2*half,17,.86f);
   }
  }
  int from=Math.Max(0,(int)((X-half-s.left)/stride));
  for(int j=from;j<count;j++){
   float left=s.left+j*stride;
   if(left>=X+half)break;
   StoneShadow(draw,left,left+stride,X,s.TreadY(j)-5,2*half,17,.86f);
  }
 }
 public void Paint(Sprite draw){
  int section=Section-1;
  if(Balanced){
   LightTraveler(section);
   screenDraw=draw;
   if(nearDraw==null){nearDraw=DrawNear;farDraw=DrawDistant;}
   planeX=TravelOffsetX;planeY=TravelOffsetY;planeZ=TravelZoom;
   distantX=(Span*.5f-(CameraX+960-Left))*.019f;
   distantY=Math.Max(-64,Math.Min(64,(Base[Section-1]-735-CameraY)*.066f));
   Landscape(farDraw);
   MiddleDistance(draw,section);
   draw=nearDraw;
   if(section==1)Showers(draw,.72f);
  }else{
   Landscape(draw);
  }
  Gates(draw);
  for(int pass=0;pass<3;pass++)for(int i=0;i<Pieces.Count;i++){
   var s=Pieces[i];
   if(s.zone!=Section||s.right<=Start||s.left>=End||s.Ladder||s.right<CameraX-175||s.left>CameraX+2095)continue;
   if(pass==1)Fixtures(draw,s);
   else Structure(draw,i,pass==0);
  }
  foreach(var s in Pieces){
   if(s.zone==Section&&s.Ladder)Ladder(draw,s);
  }
  GroundLight(draw);
  Foreground(draw);
  if(Grounded&&PortalSide==0){
   if(StairUnderfoot(out var flight)){
    StepShadow(draw,flight);
    return;
   }
   foreach(var s in Pieces){
    if(s.Ladder||!s.Contains(X)||s.y0!=s.y1||Math.Abs(s.y0-Y)>2)continue;
    if(Balanced){CastOnStone(draw,s);break;}
    float length=110+17*Wave(T*4)+9*Wave(T*9);
    float start=Math.Max(s.left,X-(section==0||section==3?length:21));
    float end=Math.Min(s.right,X+(section==0||section==3?21:length));
    draw("ContactShadow",start-CameraX,Y-CameraY-6,end-start,26,0,0,1,1,.85f);
    break;
   }
  }
 }
}
