using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections.Generic;
using System.IO;

public sealed partial class Bridge {
 [Serializable] class Journey {
  public int embers=60,rank=1,forge,chapter,seal,explored;
  public bool armor,shield,side,solved;
 }
 Journey journey=new Journey();
 string panel="",returnPanel="";
 bool story;
 readonly PalacePath path=new PalacePath{Balanced=true};
 // Only own environment textures here. Never evict character or interface atlases.
 static readonly string[] routeTextures={PalacePath.Weather[0],PalacePath.Weather[1],PalacePath.Weather[2],PalacePath.Weather[3],PalacePath.Weather[4],PalacePath.Plants[0],PalacePath.Plants[1],PalacePath.Plants[2],PalacePath.Plants[3],PalacePath.Plants[4],"TwinRidge","SnowCrown","MistVale","RedCliff","CloudIsles","Highland","Waystone","IranStone","Windfield","MoonFx","DepthStone","palace","alborz","road","firehall","forge","terrace","Masonry","path3","stone","BullColumn","FireAltar","LiveFx","Court1","Court2","Court3","Court4","Court5","Court6","Court7","Court8","Court9","Court10","GateBull","ForgeAnvil","Relief","Ledge","ContactShadow","CourtLeaf0","CourtLeaf1","CourtLeaf2","CourtLeaf3","CourtLeaf4","CourtLeaf5","CourtLeaf6","CourtLeaf7","CourtLeaf8","CourtLeaf9"};
 readonly Dictionary<string,double> lastVisible=new Dictionary<string,double>();
 PalacePath.Sprite paintRoute;
 string tileKey;
 Texture2D tile;
 float tileWidth,tileHeight;
 Color originalTint,paintTint;
 void DrawPiece(string key,float x,float y,float w,float h,float u,float v,float sw,float sh,float opacity){
  if(x+w<0||x>1920||y+h<0||y>1080)return;
  // Adjacent particles and stone courses share one atlas. This reference is
  // scoped to the draw pass and cannot outlive an eviction or scene change.
  if(tileKey!=key){
   tile=Load(key);
   if(!tile){tileKey=null;return;}
   // A sheet which the current camera actually drew is no longer
   // speculative, even if it was initially fetched for the next room.
   if(prepared!=0){
    int slot=Array.IndexOf(approach,key);
    if(slot>=0)prepared&=~(1<<slot);
   }
   lastVisible[key]=path.Seconds;
   tileKey=key;
   // Crops are in source pixels even when the 1080p exporter downsizes these 3:1 sheets.
   if(key=="alborz"||key=="stone"){tileWidth=2172;tileHeight=724;}
   else{tileWidth=tile.width;tileHeight=tile.height;}
  }
  Color next=opacity==1&&path.Red==1&&path.Green==1&&path.Blue==1
    ?originalTint:new Color(path.Red,path.Green,path.Blue,opacity);
  if(paintTint.r!=next.r||paintTint.g!=next.g||paintTint.b!=next.b||paintTint.a!=next.a)
   GUI.color=paintTint=next;
  var uv=sh==1?new Rect(0,0,1,1):new Rect(u/tileWidth,1-(v+sh)/tileHeight,sw/tileWidth,sh/tileHeight);
  GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),tile,uv,true);
 }
 double nextRouteSweep;
 void ReleaseRoute(bool leaving=false){
  // The eviction grace period is three seconds. A four-Hz sweep avoids
  // walking every atlas on every repaint, including while paused.
  if(!leaving&&path.Seconds<nextRouteSweep)return;
  nextRouteSweep=leaving?0:path.Seconds+.25;
  foreach(var key in routeTextures){
   // The closing animation and the ladder detour can outlast the grace period.
   // Keep only resident sheets needed again on this side of the first pass.
   if(!leaving&&path.Active){
    if(key==PalacePath.Weather[path.Section-1]||key==PalacePath.Plants[path.Section-1]||key==PalacePath.Ranges[path.Section-1]||key=="Waystone"||key=="Highland"&&path.Section==2)continue;
    if(key=="GateBull"&&path.Section<=2||key=="IranStone"&&path.Section==1)continue;
    if(key=="IranStone"&&path.Section==5)continue;
    // These small, already decoded sheets recur at ladders and both gates.
    // Retain the current door style only. Old regions still age out.
    if(key=="DepthStone"||key==PalacePath.LeafPages[9]||key==PalacePath.LeafPages[path.Section-1])continue;
    // Both materials disappear on the long ladder detours. Their next use
    // can be a single course of stone at the far edge of the viewport.
    if((key=="Masonry"||key=="Relief"||key=="palace")&&path.Section==1)continue;
    if(key=="road"&&path.Section==2)continue;
    // Garden masonry is temporarily below the camera on the high terrace.
    if(key=="Court10"&&path.Section==3)continue;
    // Both hall entrances already preload the lower stone courses. Long climbs
    // hide them for more than three seconds before the next landing.
    if(key=="road"&&path.Section==5)continue;
    // Both foundry entrances use this sheet. Keep it when the next hall's
    // preload supersedes FoundryTrim before the last lintel enters view.
    // The first anvil can appear before a slow drive finishes the workshop read.
    if((key=="stone"||key=="ForgeAnvil")&&path.Section==4)continue;
   }
   if(!leaving&&(key=="ContactShadow"||key=="FireAltar"||key=="Ledge"||key=="BullColumn"||
      (lastVisible.TryGetValue(key,out double seen)&&path.Seconds-seen<3)))continue;
   if(textures.TryGetValue(key,out var old)){
    if(approach!=null&&Array.IndexOf(approach,key)>=0)continue;
    textures.Remove(key);Destroy(old);
   }
  }
 }
 void PaintPath(int room=-1,float wind=0,int town=-1){
  if(paintRoute==null)paintRoute=DrawPiece;
  originalTint=paintTint=GUI.color;
  try{
   if(room<0)path.Paint(paintRoute);
   else{
    path.Room(paintRoute,room,wind);
    if(town>=0)path.TownDoors(paintRoute,town,735);
   }
  }finally{
   GUI.color=originalTint;
   tileKey=null;tile=null;
  }
  if(room<0)ReleaseRoute();
 }
 void LeavePath(bool intoTown=false){
  if(!intoTown)FinishApproach(false);
  path.Exit();lastVisible.Clear();ReleaseRoute(true);
  if(intoTown)FinishApproach(true);
 }
 // Arrival dependencies for the actual left/right cameras, including
 // the open doorway and first steps. See Phase1-Motion04/Check.ps1.
 static readonly string[] Portico={"Waystone",PalacePath.Ranges[0],PalacePath.Weather[0],PalacePath.Plants[0],"IranStone","CourtLeaf9","Masonry","terrace","forge","Windfield","DepthStone","Relief","CourtLeaf0","FireAltar","ContactShadow","palace","LiveFx","Ledge","BullColumn"};
 static readonly string[] RidgeEast={"Waystone",PalacePath.Ranges[1],PalacePath.Weather[1],PalacePath.Plants[1],"Highland","CourtLeaf9","alborz","Masonry","road","Windfield","forge","CourtLeaf1","DepthStone","ContactShadow","LiveFx","Ledge","BullColumn"};
 static readonly string[] RidgeWest={"Waystone",PalacePath.Ranges[1],PalacePath.Weather[1],PalacePath.Plants[1],"Highland","CourtLeaf9","alborz","road","Windfield","CourtLeaf1","DepthStone","FireAltar","ContactShadow","LiveFx","Ledge","BullColumn"};
 static readonly string[] Garden={"Waystone",PalacePath.Ranges[2],PalacePath.Weather[2],PalacePath.Plants[2],"CourtLeaf9","road","Masonry","Windfield","Court10","Court7","CourtLeaf2","DepthStone","ContactShadow","LiveFx","Ledge","BullColumn"};
 static readonly string[] FoundryEast={"Waystone",PalacePath.Ranges[3],PalacePath.Weather[3],PalacePath.Plants[3],"CourtLeaf9","forge","Masonry","stone","ForgeAnvil","CourtLeaf3","DepthStone","FireAltar","ContactShadow","LiveFx","Ledge","BullColumn"};
 static readonly string[] FoundryWest={"Waystone",PalacePath.Ranges[3],PalacePath.Weather[3],PalacePath.Plants[3],"CourtLeaf9","forge","Masonry","stone","ForgeAnvil","CourtLeaf3","DepthStone","ContactShadow","LiveFx","Ledge","BullColumn"};
 static readonly string[] HallEast={"Waystone",PalacePath.Ranges[4],PalacePath.Weather[4],PalacePath.Plants[4],"IranStone","CourtLeaf9","firehall","MoonFx","Masonry","road","forge","CourtLeaf4","DepthStone","FireAltar","ContactShadow","LiveFx","Ledge","BullColumn"};
 static readonly string[] HallWest={"Waystone",PalacePath.Ranges[4],PalacePath.Weather[4],PalacePath.Plants[4],"IranStone","CourtLeaf9","firehall","MoonFx","Masonry","road","CourtLeaf4","DepthStone","FireAltar","ContactShadow","LiveFx","Ledge","BullColumn"};
 static readonly string[][] TownSheets={
  new[]{"Waystone","CourtLeaf9","palace","CourtLeaf5","LiveFx","Ledge","BullColumn"},
  new[]{"Waystone","CourtLeaf9",PalacePath.Weather[3],"forge","CourtLeaf6","LiveFx","Ledge","BullColumn"},
  new[]{"Waystone","CourtLeaf9",PalacePath.Weather[4],"firehall","MoonFx","CourtLeaf7","LiveFx","Ledge","BullColumn"},
  new[]{"Waystone","CourtLeaf9",PalacePath.Weather[2],"road","Windfield","CourtLeaf8","LiveFx","Ledge","BullColumn"}
 };
 static string[] Target(int section,int room,int side){
  if(section==0){
   if(room==0&&side>0)return Portico;
   if(room==1&&side<0)return HallWest;
   return TownSheets[(room+side+4)%4];
  }
  switch(section+side){
   case 0:return TownSheets[0];
   case 1:return Portico;
   case 2:return side>0?RidgeEast:RidgeWest;
   case 3:return Garden;
   case 4:return side>0?FoundryEast:FoundryWest;
   case 5:return HallEast;
   default:return TownSheets[1];
  }
 }
 // Only one local texture is in flight. Never keep a partially shaded sheet in the renderer.
 UnityWebRequest incoming;
 Texture2D carving;
 Color32[] carvingPixels;
 int nextRow;
 static readonly string[] Guardians={"palace","GateBull","IranStone","CourtLeaf9"};
 static readonly string[] RidgeGuard={"GateBull"};
 static readonly string[] RidgeBeam={"forge","GateBull"},PlainBeam={"forge"};
 static readonly string[] FoundryTrim={"stone"};
 void CancelSheet(){
  if(incoming!=null){
   if(!incoming.isDone)incoming.Abort();
   else if(incoming.result==UnityWebRequest.Result.Success)Destroy(DownloadHandlerTexture.GetContent(incoming));
   incoming.Dispose();incoming=null;
  }
  if(carving)Destroy(carving);
  carving=null;carvingPixels=null;nextRow=0;
 }
 bool WarmSheet(string key){
  bool stone=key=="GateBull";
  bool court=key.StartsWith("Court",StringComparison.Ordinal);
  // Match Load's mip and colour policy. Even a small cold sheet can stall
  // a frame on a busy volume. Decode all route pages asynchronously.
  bool shade=stone||key=="BullColumn";
  bool mip=stone||key=="Masonry"||key=="FireAltar";
  if(!carving){
   if(incoming==null){
    var file=Path.Combine(root,key+(court?".jpg":".png"));
    // Let the local async request check availability. A failed request
    // still uses the existing Load fallback below.
    var options=DownloadedTextureParams.Default;
    options.mipmapChain=mip;options.readable=shade;
    incoming=UnityWebRequestTexture.GetTexture(new Uri(file),options);
    incoming.SendWebRequest();
    return false;
   }
   if(!incoming.isDone)return false;
   using(var request=incoming){
    incoming=null;
    if(request.result!=UnityWebRequest.Result.Success){Load(key);return true;}
    carving=DownloadHandlerTexture.GetContent(request);
   }
   if(!carving){Load(key);return true;}
   if(shade)carvingPixels=carving.GetPixels32();
  }
  if(shade){
   int end=Math.Min(carving.height,nextRow+32);
   ShadeRows(key,carvingPixels,carving.width,carving.height,nextRow,end);
   nextRow=end;
   if(end<carving.height)return false;
   carving.SetPixels32(carvingPixels);carving.Apply(mip,true);
  }
  carving.wrapMode=TextureWrapMode.Clamp;
  carving.filterMode=mip?FilterMode.Trilinear:FilterMode.Bilinear;
  textures.Add(key,carving);
  carving=null;carvingPixels=null;nextRow=0;
  return true;
 }
 string[] approach;
 int prepared,cursor;
 void FinishApproach(bool entering){
  if(approach==null)return;
  CancelSheet();
  for(int i=0;i<cursor;i++){
   var key=approach[i];
   if(entering){lastVisible[key]=path.Seconds;continue;}
   if((prepared&(1<<i))!=0&&textures.TryGetValue(key,out var old)){
    textures.Remove(key);Destroy(old);
   }
  }
  approach=null;prepared=cursor=0;
 }
 void Prime(string[] next){
  if(next!=approach){FinishApproach(false);approach=next;}
  if(next==null)return;
  while(cursor<next.Length){
   var key=next[cursor];
   if(textures.ContainsKey(key)){CancelSheet();cursor++;continue;}
   if(!WarmSheet(key))return;
   if(textures.ContainsKey(key)&&next!=Guardians&&next!=RidgeGuard)prepared|=1<<cursor;
   cursor++;
   break;
  }
 }
 void PrepareEntry(int room,float x,float movement){
  int side=x<960?-1:1;
  if(approach==null&&movement*side<=0)return;
  var next=Target(0,room,side);
  float range=side<0?x:1920-x;
  float threshold=next==Portico?880:650;
  Prime(range<=threshold+(approach==next?200:0)?next:null);
 }
 void PrepareRoute(float movement){
  float local=path.X-PalacePath.Start-(path.Section-1)*PalacePath.Span;
  int side=local<PalacePath.Span/2?-1:1;
  float range=side<0?local:PalacePath.Span-local;
  // Don't preload the room we just left while facing away from it.
  var next=Target(path.Section,0,side);
  // Give the one-in-flight reader a full viewport to reach the next
  // facade, including the MoonFx and masonry pages on a busy disk.
  float lead=next==FoundryEast||next==HallEast?1920:1120;
  bool near=range<=lead+(approach==next?250:0)&&(approach==next||side*movement>0);
  if(near&&(range<=1100||movement*side>=0)){Prime(next);return;}
  // At both foundry doors the stone lintel enters view long before the
  // interaction radius. Keep it through a short detour, stream it again
  // from either approach after visiting the interior.
  if(path.Section==4){
   if(range<1920+850){Prime(FoundryTrim);return;}
  }
  if(path.BeamApproaching()){Prime(path.Section==2?RidgeBeam:PlainBeam);return;}
  // A direct route start skips the town-side preload. Keep these pages
  // ready before the first cornice and the first door enter the frame.
  if(path.Section==1){Prime(Guardians);return;}
  Prime(path.Section==2&&!textures.ContainsKey("GateBull")?RidgeGuard:null);
 }

 void EnterPath(bool forward){
  FinishApproach(true);
  activeBackdrop=null;
  path.Arrive(forward);
  SetDoorArrival(forward?1:-1);
 }
 // Only a fresh F at a valid door starts a crossing. Keep the old scene
 // visible until the last closing frame. Swap once under full occlusion.
 int crossing;
 bool arriving;
 bool DoorStep=>path.Approaching || (path.Striding && (path.Depth>0 || (!arriving && path.Alignment>.37f)));
 float doorCover,passageClock;
 void StartCrossing(int side){
  crossing=side;arriving=false;doorCover=0;passageClock=-PalacePath.ReachTime;
  prevPos=px;path.OpenDoor(side,px,place,passageClock);
 }
 bool AdvanceCrossing(float dt){
  if(crossing==0)return false;
  dt=Mathf.Min(dt,.05f);
  clock+=dt;
  if(DoorStep)walk+=dt*4.6f;
  if(arriving){
   float was=passageClock;
   passageClock=Mathf.Max(0,passageClock-dt);
   doorCover=Mathf.Max(0,1-(PalacePath.PassageTime-passageClock)/.20f);
   if(was>.12f&&passageClock<=.12f)Sound("door");
   if(passageClock==0){crossing=0;arriving=false;prevPos=px;}
   path.Passage(-crossing,passageClock);
   return true;
  }
  // Even an immediate F has at least 16 updates before the covered cut.
  Prime(Target(path.Active?path.Section:0,place,crossing));
  if(passageClock<0&&passageClock+dt>=0)Sound("door");
  passageClock=Mathf.Min(PalacePath.PassageTime,passageClock+dt);
  doorCover=Mathf.Max(0,1-(PalacePath.PassageTime-passageClock)/.15f);
  path.OpenDoor(crossing,px,place,passageClock);
  if(passageClock<PalacePath.PassageTime)return true;
  // During an unusually slow read, finish preparing the new scene under
  // the existing cover. Never start a synchronous decode in its first draw.
  if(approach!=null){
   while(cursor<approach.Length&&textures.ContainsKey(approach[cursor]))cursor++;
   if(cursor<approach.Length)return true;
  }
  arriving=true;
  if(path.Active){
   if(!path.UseDoor(out int town)){FinishApproach(false);return true;}
   if(town>=0)Travel(town,true);
   else FinishApproach(true);
   SetDoorArrival(crossing);
  }else if(place==0&&crossing>0||place==1&&crossing<0){
   EnterPath(crossing>0);
  }else{
   Travel((place+crossing+4)%4,true);
   SetDoorArrival(crossing);
  }
  path.Passage(-crossing,passageClock);
  return true;
 }
 void SetDoorArrival(int direction){
  py=vy=dodge=0;dialogue=false;lastDir=direction;
  if(path.Active){px=path.X-path.CameraX;bx=px+direction*900;}
  else px=direction>0?PalacePath.DoorInset:1920-PalacePath.DoorInset;
  prevPos=px;
  sceneSound.Reset();
  if(soundReady)foreach(var a in oneShots)a.Stop();
 }
 int TownDoor=>py>0||vy>0||dodge>0?0:px<=PalacePath.DoorInset+170?-1:px>=1920-PalacePath.DoorInset-170?1:0;
 static readonly string[] routes={"تخت جمشید","ایوان سنگی","گردنهٔ البرز","باغ شاهی","کوره‌خانه","تالار آتش","کارگاه کاوه"};
 static readonly string[] ladderTargets={"مسیر بالا","مسیر پایین","پل بالایی","آب‌گذر پایین","ایوان بالا","تراس میانی","باغ پایین","پل شرقی","آب‌گذر","راه کوره‌خانه",
  "کارگاه غربی","سکوی بالا","پل کوره","راه میانی","کف آب‌انبار","راه تالار"};
 string LadderTarget(int dir){
  int id;
  int landing=path.LandingDeck(dir);
  if(path.Section==4)switch(landing){
   case 71:id=10;break;
   case 38:id=11;break;
   case 62:id=12;break;
   case 124:case 128:id=13;break;
   case 131:case 174:id=14;break;
   case 75:id=15;break;
   default:id=dir>0?0:1;break;
  }
  else switch(landing){
   case 36:id=4;break;
   case 86:case 99:id=5;break;
   case 160:id=6;break;
   case 62:case 110:id=7;break;
   case 158:id=8;break;
   case 58:id=9;break;
   default:id=dir>0?0:1;break;
  }
  return T(ladderTargets[id]);
 }
 readonly string[] sectionLabels=new string[6],entryLabels=new string[7];
 string PathLabel(){
  if(paused)return T("مکث")+"   ESC";
  int door=path.DoorSide;
  if(door!=0)return DoorLabel(door);
  if(path.AtLadder()){
   bool up=path.CanClimb(1),down=path.CanClimb(-1);
   if(path.Section==3||path.Section==4){
    if(up&&down)return "W ↑  "+LadderTarget(1)+"     ·     S ↓  "+LadderTarget(-1);
    return (up?"W  ↑    ":"S  ↓    ")+LadderTarget(up?1:-1);
   }
   if(up&&down)return "W  ↑     S  ↓";
   int index=(path.Section==2?2:0)+(up?0:1);
   return (up?"W  ↑    ":"S  ↓    ")+T(ladderTargets[index]);
  }
  int section=path.Section;
  return sectionLabels[section]??=("۰۱۲۳۴۵"[section]+" / ۵     "+T(routes[section]));
 }
 string DoorLabel(int side){
  string name;
  if(path.Active){
   int targetSection=path.Section+side;
   return entryLabels[targetSection]??=("F    "+T("ورود به "+routes[targetSection]));
  }
  else if(place==0&&side>0)name=routes[1];
  else if(place==1&&side<0)name=routes[5];
  else name=places[(place+side+4)%4];
  return "F    "+T("ورود به "+name);
 }
 void WalkPath(){
  if(K(KeyCode.Escape))paused=!paused;
  if(paused)return;
  if(K(KeyCode.M)){Command("map");return;}
  if(K(KeyCode.I)){Command("bag");return;}
  int side=path.DoorSide;
  if(side!=0&&dodge<=0&&K(KeyCode.F)){StartCrossing(side);return;}
  float dt=Mathf.Min(.064f,Time.deltaTime);
  PrepareRoute(px-prevPos);
  int climb=(Held(KeyCode.W)||Held(KeyCode.UpArrow)?1:0)-(Held(KeyCode.S)||Held(KeyCode.DownArrow)?1:0);
  int direction=(Held(KeyCode.D)||Held(KeyCode.RightArrow)?1:0)-(Held(KeyCode.A)||Held(KeyCode.LeftArrow)?1:0);
  // A held climb continues vertically. Steering onto a real side exit
  // at a shared landing takes priority over immediately grabbing again.
  if(climb!=0&&path.CanLeaveJunction(direction))climb=0;
  if(dodge<=0&&path.Climb(climb,dt)){
   prevPos=px=path.X-path.CameraX;py=vy=0;clock+=dt;bx=px+lastDir*900;return;
  }
  if(direction!=0&&dodge<=0)lastDir=direction;
  bx=px+lastDir*900;
  Run(dt,direction,K(KeyCode.Space),K(KeyCode.LeftShift)||K(KeyCode.E),false,false,false);
  bx=px+lastDir*900;

 }
 float cinema,frameMean;
 int place;
 readonly string[] backgrounds={"palace","forge","firehall","road"};
 // Standing traveller height in the 1080p frame, in travel order.
 readonly float[] travelHeights={270,324,281,216};
 bool OnBridge=>story&&place==3&&journey.chapter<trials.Length&&actor.number==trials[journey.chapter];
 string activeBackdrop;
 Texture2D Backdrop(string key){
  var next=Load(key);
  if(!next)return null;
  if(activeBackdrop!=null&&activeBackdrop!=key&&textures.TryGetValue(activeBackdrop,out var previous)){
   if((activeBackdrop=="road"||activeBackdrop=="terrace")&&key!="road"&&key!="terrace"&&textures.TryGetValue("Windfield",out var clouds)){
    textures.Remove("Windfield");Destroy(clouds);
   }
   if(activeBackdrop=="firehall"&&textures.TryGetValue("MoonFx",out var sky)){textures.Remove("MoonFx");Destroy(sky);}
   textures.Remove(activeBackdrop);
   Destroy(previous);
  }
  activeBackdrop=key;
  return next;
 }
 readonly string[] places={"تخت جمشید","کارگاه کاوه","آتشگاه","گذر دماوند"};
 readonly int[] hosts={1,9,77,88};
 readonly int[] trials={30,54,60};
 string SaveKey=>autoMode==""?"shn.journey.v1":"shn.journey.capture";
 Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
 AudioSource music,voice,fx;
 AudioClip SoundClip(string id){
  if(!clips.TryGetValue(id,out var clip)){
   var path=Path.Combine(root,id+".wav");
   if(!File.Exists(path))return null;
   var bytes=File.ReadAllBytes(path);
   int pos=12;
   while(pos+8<bytes.Length&&System.Text.Encoding.ASCII.GetString(bytes,pos,4)!="data"){
    int size=BitConverter.ToInt32(bytes,pos+4);pos+=8+size+(size&1);
   }
   if(pos+8>=bytes.Length)return null;
   int count=BitConverter.ToInt32(bytes,pos+4)/2;
   float[] samples=new float[count];
   for(int j=0;j<count;j++)samples[j]=BitConverter.ToInt16(bytes,pos+8+2*j)/32768f;
   clip=AudioClip.Create(id,count,1,BitConverter.ToInt32(bytes,24),false);
   clip.SetData(samples,0);clips[id]=clip;
  }
  return clip;
 }
 void Sound(string id,bool speech=false){
  var clip=SoundClip(id);
  if(!clip)return;
  if(id=="theme"){music.clip=clip;music.loop=true;music.Play();}
  else if(speech){voice.Stop();voice.PlayOneShot(clip);}
  else fx.PlayOneShot(clip);
 }
 // Native audio voices are bounded. The sampler never loads files during movement.
 readonly Soundscape sceneSound=new Soundscape();
 readonly AudioClip[] takes=new AudioClip[Soundscape.Count];
 readonly AudioSource[] bed=new AudioSource[Soundscape.Beds],oneShots=new AudioSource[8];
 bool soundReady,soundActive;
 int voiceIndex;
 void SetupSceneSound(){
  try{
   Soundscape.Read(File.OpenRead(Path.Combine(root,"RegionAudio.bytes")),(i,samples)=>{
    var c=AudioClip.Create("Region "+i,samples.Length,1,Soundscape.Rate,false);
    takes[i]=c;
    if(!c.SetData(samples,0))throw new IOException("Unable to load scene audio "+i);
   });
  }catch(Exception ex) when(ex is IOException||ex is InvalidDataException){Debug.LogWarning(ex.Message);return;}
  for(int i=0;i<bed.Length;i++){
   var a=bed[i]=gameObject.AddComponent<AudioSource>();
   a.playOnAwake=false;a.clip=takes[i];a.loop=true;a.volume=0;
  }
  for(int i=0;i<oneShots.Length;i++){
   oneShots[i]=gameObject.AddComponent<AudioSource>();oneShots[i].playOnAwake=false;
  }
  soundReady=true;
 }
 void LateUpdate(){
  if(!soundReady)return;
  bool live=panel==""&&!paused&&!menu&&!failed&&!dead&&clip<0;
  if(!live){
   if(soundActive){
    foreach(var a in bed)a.Pause();
    foreach(var a in oneShots)a.Stop();
    sceneSound.Reset();soundActive=false;
   }
   return;
  }
  int room=path.Active?-1:OnBridge?4:story?place:5;
  sceneSound.StartFrame();
  if(path.Active)path.Listen(sceneSound);
  else sceneSound.Room(room,px);
  sceneSound.Tick(Time.unscaledDeltaTime,room,path.Active?path.X:px,path.Active?path.Y:-py,
    path.Active?path.Grounded:py<=0,path.Active&&path.Climbing,dodge>0);
  float volume=fx.volume*(voice.isPlaying?.52f:1);
  for(int j=0;j<bed.Length;j++){
   var a=bed[j];var layer=sceneSound.loops[j];
   a.volume=layer.gain*volume;a.panStereo=layer.pan;
   if(!soundActive){a.UnPause();if(!a.isPlaying)a.Play();}
  }
  soundActive=true;
  for(int j=0;j<sceneSound.events;j++){
   var hit=sceneSound.hits[j];
   var a=oneShots[voiceIndex++%oneShots.Length];
   a.clip=takes[hit.id];a.volume=hit.gain*volume;a.panStereo=hit.pan;a.pitch=hit.pitch;a.Play();
  }
 }
 void OnDestroy(){
  CancelSheet();
  foreach(var c in takes)if(c)Destroy(c);
 }
 void SetupJourney(){
  music=gameObject.AddComponent<AudioSource>();voice=gameObject.AddComponent<AudioSource>();fx=gameObject.AddComponent<AudioSource>();
  SetupSceneSound();
  SoundClip("door"); // Decode once before play, without starting a voice.
  music.volume=PlayerPrefs.GetFloat("shn.music",.22f);
  fx.volume=PlayerPrefs.GetFloat("shn.fx",.45f);
  voice.volume=PlayerPrefs.GetFloat("shn.voice",1f);
  if(autoMode==""&&!Has("-actor")&&!demo&&!Has("-reviewDir"))panel="home";
  if(autoMode==""||autoMode=="journey")Sound("theme");
 }
 void StoreJourney(){
  PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(journey));PlayerPrefs.Save();
 }
 void Travel(int destination,bool throughDoor=false){
  if(path.Active)LeavePath(throughDoor);
  else FinishApproach(throughDoor);
  if(place!=destination && textures.TryGetValue(PalacePath.LeafPages[5+place],out var previousDoor)){
   textures.Remove(PalacePath.LeafPages[5+place]);Destroy(previousDoor);
  }
  story=true;place=destination;panel="";menu=paused=false;
  ResetActor(hosts[place]-1);px=prevPos=440;bx=1270;
  journey.explored|=1<<place;
  StoreJourney();
 }
 void Command(string action){
  if(action=="map"||action=="bag")FinishApproach(false);
  switch(action){
   case "begin":journey=new Journey();equip=0;demo=false;story=true;place=0;panel="intro";cinema=0;Sound("intro",true);break;
   case "resume":journey=JsonUtility.FromJson<Journey>(PlayerPrefs.GetString(SaveKey));Travel(0);break;
   case "tutorial":panel="tutorial";break;
   case "free":FinishApproach(false);story=false;panel="";demo=false;ResetActor(41);break;
   // Opening and closing read-only panels never changes progress.
   // Actual equipment changes still use the save path below.
   case "map":mapArea=path.Active?path.Section-1:place==0?0:place==1?3:place==2?4:2;panel="map";return;
   case "bag":panel="bag";return;
   case "options":returnPanel=panel;panel="options";return;
   case "hub":Travel(0);break;
   case "forge":Travel(1);Sound("forgeVoice",true);break;
   case "fire":Travel(2);break;
   case "pass":Travel(3);break;
   case "armor":journey.armor=!journey.armor;break;
   case "shield":journey.shield=!journey.shield;break;
   case "upgrade":if(place==1&&journey.embers>=20&&journey.forge<5){journey.embers-=20;journey.forge++;Sound("metal");}break;
   case "rank":if(place==2&&journey.embers>=20){journey.embers-=20;journey.rank++;state.hp=state.maxHp=100+10*(journey.rank-1);Sound("rest");}break;
   case "side":if(place==3&&!journey.side){journey.side=true;journey.embers+=30;Sound("rest");}break;
   case "trial":
    if(!journey.solved||journey.chapter>=3)return;
    ResetActor(trials[journey.chapter]-1);state.hp=state.maxHp=100+10*(journey.rank-1);panel="";place=3;break;
   case "victory":
    if(!dead||!story||journey.chapter>=3||actor.number!=trials[journey.chapter])return;
    journey.chapter++;journey.embers+=40;
    if(journey.chapter==3){panel="ending";cinema=0;Sound("closing",true);}else Travel(0);
    break;
   case "back":
    if(panel=="options"&&autoMode==""){
     PlayerPrefs.SetFloat("shn.music",music.volume);
     PlayerPrefs.SetFloat("shn.fx",fx.volume);
     PlayerPrefs.SetFloat("shn.voice",voice.volume);
     PlayerPrefs.Save();
    }
    panel=panel=="options"?returnPanel:"";return;
   case "title":FinishApproach(false);if(path.Active)LeavePath();panel="home";story=false;demo=false;paused=false;break;
  }
  if(story&&panel!="intro")StoreJourney();
 }
 void Rune(int value){
  if(journey.solved)return;
  int[] answer={2,0,1};
  journey.seal=value==answer[journey.seal]?journey.seal+1:0;
  journey.solved=journey.seal==3;
  Sound(journey.solved?"rest":"metal");StoreJourney();
 }
 int profileFrames;float profileElapsed,profileMax;
 bool JourneyUpdate(){
  if(!paused)path.Seconds+=Time.unscaledDeltaTime;
  frameMean=Mathf.Lerp(frameMean,Time.unscaledDeltaTime,.05f);
  if(AdvanceCrossing(Time.unscaledDeltaTime))return true;
  if(autoMode=="journey")return true;
  if(autoMode=="profile"){
   if(!story){Travel(3);journey.armor=true;journey.shield=true;}
   if(Time.frameCount>60){profileFrames++;profileElapsed+=Time.unscaledDeltaTime;profileMax=Mathf.Max(profileMax,Time.unscaledDeltaTime);}
   if(profileFrames==300){
    Debug.Log("PROFILE "+Screen.width+"x"+Screen.height+" frames="+profileFrames+" avgMs="+profileElapsed*1000/profileFrames+" maxMs="+profileMax*1000);
    Application.Quit();
   }
   Run(Time.deltaTime,Mathf.Sin(clock*2),false,false,false,false,false);
   return true;
  }
  if(panel!=""){
   cinema+=Time.unscaledDeltaTime;
   if((K(KeyCode.Escape)||panel=="map"&&K(KeyCode.M))&&panel!="home")Command(panel=="intro"||panel=="tutorial"||panel=="ending"?"hub":"back");
   return true;
  }
  if(path.Active){
   if(K(KeyCode.F1))Command("title");else WalkPath();
   return true;
  }
  if(menu||paused)return false;
  if(K(KeyCode.F1)){Command("title");return true;}
  if(!story)return false;
  if(dead&&K(KeyCode.F)){Command("victory");return true;}
  if(phase==null){
   if(K(KeyCode.M))Command("map");
   if(K(KeyCode.I))Command("bag");
   if(panel!="")return true;
   int side=TownDoor;
   if(side!=0&&K(KeyCode.F)){StartCrossing(side);return true;}
   if(K(KeyCode.F)&&Mathf.Abs(px-bx)<510){
    panel=new[]{"gate","smith","altar","trail"}[place];
    if(place==2){state.hp=state.maxHp;state.energy=100;Sound("rest");}
    if(place==3)Sound("manizheh",true);
   }
   if(panel!="")return true;
   PrepareEntry(place,px,px-prevPos);
   return panel!="";
  }
  return false;
 }
 void Choice(int row,string label,string command,int col=0){
  if(Btn(955-col*510,350+row*86,480,65,T(label)))Command(command);
 }
 int mapArea;
 // These five captions use the same pre-shaped Persian as encounters.json.
 static readonly string[] routeNames={"ﯽﻫﺎﺷ ﻕﺍﻭﺭ","ﺯﺮﺒﻟﺍ","ﻩﺍﺮﺑﺁ ﻭ ﻍﺎﺑ","ﯼﺮﮕﻨﻫﺁ","ﺶﺗﺁ ﺭﻻﺎﺗ"};
 void RouteMap(){
  for(int i=0;i<routeNames.Length;i++)
   if(Btn(452+i*205,440,196,54,routeNames[i],mapArea==i))mapArea=i;
  var map=path.Map(mapArea);
  Box(450,512,1020,252,new Color(.035f,.06f,.093f));
  foreach(var s in path.Pieces){
   if(!map.Includes(s))continue;
   Line(map.U(s.left),map.V(s.y0),map.U(s.right),map.V(s.y1),s.Ladder?3:6,s.Ladder?jade:gold);
  }
  if(path.Active&&path.Section==mapArea+1){
   float u=map.U(path.X),v=map.V(path.Y);
   if(u>=469&&u<=1451&&v>=517&&v<=758)Gem(u,v,15,Color.white);
  }
  Text("ﻦﮐ ﮏﯿﻠﮐ ﻩﺍﻮﺨﻟﺩ ﺮﯿﺴﻣ ﯼﻭﺭ",475,776,970,23,jade);
  var pointer=Event.current.mousePosition;
  if(!map.Pick(pointer.x,pointer.y,out float x,out float y))return;
  Gem(map.U(x),map.V(y),14,jade);
  if(Event.current.type!=EventType.MouseDown||Event.current.button!=0)return;
  Event.current.Use();
  FinishApproach(false);
  activeBackdrop=null;panel="";paused=false;dialogue=false;
  path.Visit(x,y);
  px=prevPos=path.X-path.CameraX;bx=px+900;lastDir=1;
  py=vy=dodge=cast=walk=0;
 }
 void JourneyUI(){
  if(crossing!=0)return;
  if(panel==""){
   if(path.Active){
    Box(760,32,400,62,ink);
    Text(PathLabel(),765,42,390,25,gold);
    return;
   }
   if(story&&phase==null){
    Box(385,184,1150,80,ink);Text(TownDoor!=0?DoorLabel(TownDoor):T(places[place])+"     M / "+T("نقشه")+"    I / "+T("کوله")+"     F / "+T("تعامل"),405,198,1110,26,gold);
   }
   if(story&&dead)Text("F   "+T("ادامهٔ داستان"),605,551,710,30,gold);
   return;
  }
  if(panel=="intro"||panel=="ending"){
   GUI.DrawTexture(new Rect(-cinema*3,0,1920+cinema*6,1080+cinema*3),Backdrop(panel=="intro"?"palace":"firehall"));
   Box(0,0,1920,114,ink);Box(0,840,1920,240,ink);
   Text(T(panel=="intro"?"سه آتش خاموش شد. از تخت جمشید به جست‌وجوی فرّ گمشده برو.":journey.side?"آتش دماوند روشن شد و بیژن به خانه بازگشت.":"آتش دماوند روشن شد. هنوز بانگی از چاه می‌آید."),140,863,1640,34,gold);
   if(Btn(769,960,382,60,T("ادامه")))Command(panel=="intro"?"tutorial":"hub");
   return;
  }
  Box(0,0,1920,1080,new Color(0,.03f,.06f,.66f));
  Box(396,128,1128,828,ink);Box(396,128,1128,4,gold);
  string title="";
  switch(panel){
   case "home":
    title="شاهنامه | سه آتش";Choice(0,"آغاز سفر","begin");Choice(0,"میدان آزاد","free",1);
    if(PlayerPrefs.HasKey(SaveKey))Choice(1,"ادامهٔ سفر","resume");
    Choice(1,"تنظیمات","options",1);Choice(2,"آموزش","tutorial");
    if(Btn(445,522,480,65,T("خروج")))Application.Quit();
    break;
   case "tutorial":
    title="آغاز راه";
    Text(T("حرکت")+"   A / D      "+T("پرش")+"   SPACE       "+T("جا‌خالی")+"   SHIFT",445,345,1020,28,jade);
    Text(T("کنش")+"   J      "+T("دفع و پاسخ")+"   L      "+T("نیروی ویژه")+"   K",445,430,1020,28,gold);
    Text(T("نزدیک شخصیت بایست و برای تعامل کلید را بزن")+"    F",445,520,1020,26,Color.white);
    Text("M / "+T("نقشه")+"     I / "+T("کوله")+"     F1 / "+T("منوی اصلی"),445,600,1020,26,Color.white);
    Choice(4,"ورود به تخت جمشید","hub");break;
   case "options":
    title="تنظیمات";
    string[] names={"موسیقی","گفتار","جلوه‌های صوتی"};AudioSource[] channels={music,voice,fx};
    for(int i=0;i<3;i++){
     GUI.enabled=i==2; // The public package includes regional effects only.
     Text(T(names[i]),1120,340+90*i,300,26,jade);
     channels[i].volume=GUI.HorizontalSlider(new Rect(505,367+90*i,570,35),channels[i].volume,0,1);
    }
    GUI.enabled=true;
    if(Btn(960,638,448,65,T("تمام‌صفحه")))Screen.fullScreen=!Screen.fullScreen;
    if(Btn(478,638,458,65,T("آزمون صدا"))&&soundReady)fx.PlayOneShot(takes[18]);
    Text(Screen.width+" × "+Screen.height+"    "+(1000*frameMean).ToString("F1")+" ms",445,733,1020,24,gold);break;
   case "map":
    title="نقشهٔ سفر";
    string[] commands={"hub","forge","fire","pass"};
    for(int i=0;i<4;i++){
     if(Btn(452+i*257,341,244,62,T(places[i]))){Command(commands[i]);return;}
     if((journey.explored&(1<<i))!=0)Gem(678+i*257,372,10,jade);
    }
    RouteMap();break;
   case "bag":
    title="کوله و تجهیزات";
    Choice(0,journey.armor?"برداشتن زره":"پوشیدن زره","armor");
    Choice(0,journey.shield?"برداشتن سپر":"بستن سپر","shield",1);
    GUI.DrawTexture(new Rect(575,430,200,100),Load("buckler"),ScaleMode.ScaleToFit,true);
    GUI.DrawTexture(new Rect(1100,430,200,100),Load("coat"),ScaleMode.ScaleToFit,true);
    if(equip>=0){GearIcon(960,669,200);Text(data.relicNames[equip],520,711,880,26,gold);}
    if(Btn(1200,530,190,67,"X +"))ChangeGear(1);
    if(Btn(523,530,190,67,"Z −"))ChangeGear(-1);break;
   case "gate":
    title="دروازهٔ سه آتش";
    Text(T("از روزگار اسطوره تا پادشاهی، سه نگهبان راه را بسته‌اند."),455,340,1010,27,Color.white);
    Text(T("ترتیب مهرها را به خاطر بسپار؛ سرو، خورشید، ماه."),455,431,1010,28,gold);
    Choice(2,"نقشه","map");Choice(2,"کوله","bag",1);break;
   case "smith":title="کارگاه کاوه";Choice(0,"ارتقای سلاح با بیست اخگر","upgrade");Choice(0,"کوله","bag",1);
    Text(T("توان افزودهٔ ضربه")+"   +"+journey.forge*3,475,555,970,30,gold);break;
   case "altar":title="آتشگاه";Choice(0,"ارتقای جان با بیست اخگر","rank");Choice(0,"نقشه","map",1);
    Text(T("جان و نیرو بازیابی شد."),475,550,970,30,jade);break;
   case "trail":
    title="گذر دماوند";
    if(!journey.solved){
     string[] runes={"خورشید","ماه","سرو"};
     for(int i=0;i<3;i++)if(Btn(500+i*310,350,287,100,T(runes[i])))Rune(i);
     for(int j=0;j<3;j++)Gem(848+j*111,516,28,j<journey.seal?jade:gold);
    }else if(journey.chapter<3)Choice(0,"نبرد با نگهبان","trial");
    if(!journey.side)Choice(3,"رساندن پیام منیژه به رستم","side");
    else Text(T("پیام منیژه به رستم رسید."),475,612,970,29,jade);break;
  }
  Text(T(title),436,171,1048,40,gold);
  if(story)Text(T("اخگر")+"  "+journey.embers+"       "+T("سطح")+"  "+journey.rank+"        "+journey.chapter+" / 3",472,262,976,24,jade);
  if(panel!="home"&&panel!="tutorial"&&Btn(758,839,404,65,T("بازگشت")))Command("back");
 }
}
