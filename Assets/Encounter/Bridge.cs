using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class Bridge : MonoBehaviour {
 [Serializable] public class Cell {public int x,y,w,h;}
 [Serializable] public class Sheet {public string key;public Cell[] cells;}
 [Serializable] public class Atlas {public Sheet[] sheets;}
 [Serializable] public class Phase {public string sequence,label,display,pattern,skill,skillDisplay,skillNote;public int trait;public int mode,threshold,power;public float wind,active,rest;}
 [Serializable] public class Actor {public int number,hp,level,cell;public string id,title,display,kind,role,sheet;public Phase[] phases;}
 [Serializable] public class Label {public string key,value;}
 [Serializable] public class GameData { public Actor[] actors;public RelicDef[] relics;public Label[] labels;public string[] relicNames,skills,effects;}
 GameData data; Actor actor; RelicState state; Phase phase;
 Dictionary<string,Sheet> sheets=new Dictionary<string,Sheet>();
 Dictionary<string,string> labels=new Dictionary<string,string>();
 Dictionary<string,Texture2D> textures=new Dictionary<string,Texture2D>();
 int index=40,equip=-1,phaseNo,turn,slot,mode;
 bool demo,paused,landed,enemyHit,dialogue,failed,dead;
 float px,py,vy,bx,walk,clock,enemyTime,dodge,cast,flash,impact,guard,hitTime,target,stepCooldown,burst,prevPos,lastDir=1;
 float greeting,notice;
 string message;
 float bindTime,scorchTime,foeWard;
 bool triggered;
 float parryWindow,guardLock,stagger,counterTime;
 bool holdingGuard;
 int posture;
 int hitDamage;string autoMode="";
 const float floor=735;
 string root; Color gold=new Color32(255,212,144,255),jade=new Color32(126,229,209,255),ink=new Color32(10,18,26,236),rust=new Color32(252,117,76,255);
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Enter(){new GameObject("Stone Gate").AddComponent<Bridge>();}
 static string Arg(string name,string fallback=""){var args=Environment.GetCommandLineArgs();int n=Array.IndexOf(args,name);return n>=0&&n<args.Length-1?args[n+1]:fallback;}
 static bool Has(string name){return Array.IndexOf(Environment.GetCommandLineArgs(),name)>=0;}
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
 // On a busy PC keep the foreground input/render thread responsive. Never
 // change process priority, worker threads or an existing custom priority.
 bool foregroundBoost;
 void OnApplicationFocus(bool focused){
  var main=System.Threading.Thread.CurrentThread;
  if(focused){
   if(main.Priority!=System.Threading.ThreadPriority.Normal)return;
   main.Priority=System.Threading.ThreadPriority.AboveNormal;
   foregroundBoost=true;
  }else if(foregroundBoost){
   if(main.Priority==System.Threading.ThreadPriority.AboveNormal)
    main.Priority=System.Threading.ThreadPriority.Normal;
   foregroundBoost=false;
  }
 }
 void OnDisable(){OnApplicationFocus(false);}
#endif
 void Awake(){
  // All controls use explicit rectangles. Skip Unity's unused automatic layout pass.
  useGUILayout=false;
  if(!Has("-screen-width")&&!Has("-screen-height")&&(Screen.width!=1920||Screen.height!=1080))
   Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
  Application.targetFrameRate=120;QualitySettings.vSyncCount=0;
  root=Application.streamingAssetsPath;data=JsonUtility.FromJson<GameData>(File.ReadAllText(Path.Combine(root,"encounters.json")));
  foreach(var e in data.labels)labels[e.key]=e.value;
  foreach(var sh in JsonUtility.FromJson<Atlas>(File.ReadAllText(Path.Combine(root,"geometry.json"))).sheets)sheets[sh.key]=sh;
  Load("traveler");Load("relic0");Load("relic1");
  armory=!Has("-classic");autoMode=Arg("-sequence");demo=Has("-demo")||autoMode!="";
  int start=int.Parse(Arg("-actor","41"))-1;equip=int.Parse(Arg("-relic",demo?"4":armory?"1":"0"))-1;
  InitRig();ResetActor(start);PreparePilgrim(); InitUI();SetupJourney();
  if(Has("-walkthrough")){panel="";BeginReview();}
  if(Has("-showcase")){panel="";clip=0;playlist=bonesOn=inspectRig=true;}
  if(Has("-steps")){panel="";clip=1;inspectRig=true;playlist=bonesOn=false;}
  if(Has("-tour")){panel="";tour=demo=true;}
  Debug.Log("BRIDGE ready "+data.actors.Length+" "+data.relics.Length+" sheets="+sheets.Count);
 }
 static void ShadeRows(string key,Color32[] pixels,int width,int height,int start,int end){
   for(int y=start;y<end;y++){
    int row=y*width,left=0,right=width-1;
    while(left<right&&pixels[row+left].a<90)left++;
    while(right>left&&pixels[row+right].a<90)right--;
    for(int x=0;x<width;x++){
     var c=pixels[row+x];
     if(c.a==0)continue;
     int rgb=key=="GateBull"?PalacePath.CarvedStone(x,height-1-y,c.r,c.g,c.b):PalacePath.Limestone(x,height-1-y,left,right,c.r,c.g,c.b);
     pixels[row+x]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,c.a);
    }
   }
 }
 Texture2D Load(string key){
  if(textures.TryGetValue(key,out var saved))return saved;
  var p=Path.Combine(root,key+(key.StartsWith("Court",StringComparison.Ordinal)?".jpg":".png"));if(!File.Exists(p))return null;
  bool mip=key=="Masonry"||key=="GateBull"||key=="FireAltar";
  var t=new Texture2D(2,2,TextureFormat.RGBA32,mip,false);
  if(!ImageConversion.LoadImage(t,File.ReadAllBytes(p)))throw new IOException(p);
  if(key=="BullColumn"||key=="GateBull"){
   int width=t.width,height=t.height;
   var pixels=t.GetPixels32();
   ShadeRows(key,pixels,width,height,0,height);
   t.SetPixels32(pixels);
  }
  if(key=="white"||key=="lead80"||key=="relic1"){
   var pxls=t.GetPixels32();
   for(int i=0;i<pxls.Length;i++)pxls[i].a=(byte)Mathf.RoundToInt(255*Mathf.SmoothStep(0,1,Mathf.InverseLerp(key=="relic1"?55:key=="lead80"?188:165,key=="relic1"?212:228,pxls[i].a)));
   t.SetPixels32(pxls);
  }
  if(key=="traveler"&&sheets.TryGetValue(key,out var traveler)){
   var cells=traveler.cells;
   for(int i=0;i<cells.Length;i++){
    var cell=cells[i];
    path.ReadSilhouette(i,cells.Length,cell.w,cell.h,cells[10].h,
     (x,y)=>t.GetPixel(cell.x+x,t.height-1-cell.y-y).a>.35f);
   }
  }
  t.wrapMode=TextureWrapMode.Clamp;t.filterMode=mip?FilterMode.Trilinear:FilterMode.Bilinear;t.Apply(mip,true);textures[key]=t;return t;
 }
 void ResetActor(int i){
  index=(i+data.actors.Length)%data.actors.Length;actor=data.actors[index];
  if(!sheets.ContainsKey(actor.sheet)){Debug.LogWarning("NO SPRITE "+actor.id);return;}
  Load(actor.sheet);
  state=RelicRuntime.state();state.foe=state.maxFoe=actor.hp;
  px=prevPos=470;bx=1420;py=vy=clock=cast=walk=flash=impact=guard=dodge=stepCooldown=hitTime=burst=0;lastDir=1;
  greeting=notice=bindTime=scorchTime=foeWard=0;triggered=false;
  parryWindow=guardLock=stagger=counterTime=0;
  posture=0;holdingGuard=false;
  phaseNo=turn=mode=hitDamage=0;dialogue=paused=failed=dead=false;
  phase=actor.level>0?actor.phases[0]:null;enemyTime=-.65f;target=px;enemyHit=landed=false;
  arcBias=veil=lean=delay=frost=echo=drift=0;sourceX=entryX=bx;lockX=px;lastPulse=-1;
  BindRig();
  if(autoMode!="gallery")Debug.Log("ACTOR "+actor.id+" level "+actor.level+" hp "+actor.hp);
 }
 void Next(int dir){for(int i=1;i<=data.actors.Length;i++){int j=(index+dir*i+data.actors.Length)%data.actors.Length;if(sheets.ContainsKey(data.actors[j].sheet)){ResetActor(j);return;}}}
 void ChangeGear(int d){equip=(equip+1+d+51)%51-1;}
 bool K(KeyCode k)=>Input.GetKeyDown(k);
 bool Held(KeyCode k)=>Input.GetKey(k);
 bool Busy=>cast>0||dodge>0||hitTime>0;
 float Cycle=>phase==null?0:phase.wind+phase.active+phase.rest;
 void Update(){
  if(EncounterNotes.Frozen||K(KeyCode.F8))return;
  if(autoMode=="artcheck"||autoMode=="audit"||autoMode=="reel"||autoMode=="choices"||autoMode=="palette")return;
  if(JourneyUpdate())return;
  if(!menu&&ControlRig())return;
  if(K(KeyCode.Escape)){if(menu)menu=false;else paused=!paused;}
  if(!story&&K(KeyCode.Tab)){menu=!menu;page=index/20;jumpTo="";}
  if(menu)return;
  if(!story&&K(KeyCode.Return)){demo=!demo;ResetActor(index);}
  if(K(KeyCode.R)){ResetActor(index);if(story)state.hp=state.maxHp=100+10*(journey.rank-1);}
  if(!story&&K(KeyCode.PageUp))Next(-1);if(!story&&K(KeyCode.PageDown))Next(1);
  if(K(KeyCode.Z))ChangeGear(-1);if(K(KeyCode.X))ChangeGear(1);
  if(paused||dead||failed||state==null)return;
  float dt=Mathf.Min(.064f,Time.deltaTime);
  if(autoMode=="visits")return;
  if(autoMode==""&&!demo&&!story){
   if(K(KeyCode.F5))SaveCheckpoint();
   if(K(KeyCode.F9))LoadCheckpoint();
  }
  if(autoMode=="deflect"||autoMode=="weaponfilms"||autoMode=="gallery"||autoMode=="seals")return;
  float dir=demo?0:((Held(KeyCode.RightArrow)||Held(KeyCode.D)?1:0)-(Held(KeyCode.LeftArrow)||Held(KeyCode.A)?1:0));
  bool jump=K(KeyCode.Space),roll=K(KeyCode.LeftShift)||K(KeyCode.E),basic=K(KeyCode.J)||Input.GetMouseButtonDown(0),ability=K(KeyCode.K)||Input.GetMouseButtonDown(1);
  if(demo){DemoStep(dt);return;}
  Run(dt,dir,jump,roll,basic,ability,Held(KeyCode.L));
 }
 void DemoStep(float dt){
  float dir=0;bool basic=false,ability=false,jump=false,roll=false;
  {
   dir=Mathf.Abs(px-(bx-(armory&&equip>=0?Reach[Family]*.70f:440)))>25?Mathf.Sign(bx-(armory&&equip>=0?Reach[Family]*.70f:440)-px):0;
   basic=clock>.86f&&stepCooldown<=0&&Mathf.Abs(bx-px)<650;
   ability=clock>2.2f&&equip>=0&&state.cd<=0&&state.energy>=data.relics[equip].cost;
   if(phase!=null&&turn==phaseNo&&enemyTime<phase.wind+phase.active){basic=false;ability=false;}
   if(phase!=null&&enemyTime>phase.wind-.15f&&enemyTime<phase.wind&&(state.hp<55||turn%3!=1)){
    jump="acfjpn".IndexOf(phase.sequence[0])>=0;roll=!jump;if(roll)dir=px<940?1:-1;
   }
  }
  Run(dt,dir,jump,roll,basic,ability,(state.hp<55||phaseNo==2)&&phase!=null&&enemyTime>phase.wind-.1f&&enemyTime<phase.wind+phase.active);
 }
 void Run(float dt,float dir,bool jump,bool roll,bool basic,bool ability,bool block){
  SignatureTick(dt,ref dir);bindTime-=dt;
  if(bindTime>0)dir*=.45f;
  if(scorchTime>0){
   int mark=Mathf.CeilToInt(scorchTime/.5f);
   scorchTime-=dt;
   if(Mathf.CeilToInt(scorchTime/.5f)<mark)RelicRuntime.hurt(state,2);
  }

  notice-=dt;
  if(dialogue){
   greeting+=dt;
   if(Mathf.Abs(px-bx)>520)dialogue=false;
  }
  clock+=dt;RelicRuntime.tick(state,dt);
  dodge-=dt;cast-=dt;flash-=dt;impact-=dt;hitTime-=dt;burst-=dt;stepCooldown-=dt;
  guardLock-=dt;parryWindow-=dt;stagger-=dt;counterTime-=dt;
  if(block&&!holdingGuard&&!Busy&&guardLock<=0&&state.energy>=9){
   parryWindow=.18f;
   guardLock=.48f;
  }
  holdingGuard=block;
  guard=block&&!Busy&&state.energy>0?1:0;
  if(!Busy&&guard==0){
   if(jump&&(path.Active?path.CanJump:py<=0))vy=865;
   if(roll&&py<=0&&state.energy>=14){lastDir=dir==0?Mathf.Sign(bx-px):dir;dodge=.34f;state.energy-=14;}
   else if(phase==null){
    if(!path.Active&&(K(KeyCode.F)||demo&&!dialogue&&clock>1.45f))Talk();
   }else if(ability&&equip>=0&&Mathf.Abs(px-bx)<1100&&RelicRuntime.cast(state,data.relics[equip])){
    cast=.55f;burst=.72f;impact=.17f;stepCooldown=.8f;slot=equip;landed=true;mode=1;
   }else if(basic&&stepCooldown<=0){cast=.48f;stepCooldown=armory&&equip>=0?Recovery[Family]:demo?.91f:.58f;landed=false;mode=0;}
  }
  prevPos=px;
  float delta=dt*(dodge>0?lastDir*1020:hitTime>0?-Mathf.Sign(bx-px)*160:dir*(guard>0?145:cast>0?72:430));
  if(path.Active){
   float oldX=path.X;
   path.Move(delta,dt,ref vy);
   px=path.X-path.CameraX;prevPos=px-(path.X-oldX);
   py=path.Grounded?0:1; // Pose flag. World height comes from the platform solver.
   walk+=Mathf.Abs(path.X-oldX)/92;
   return;
  }
  px=Mathf.Clamp(px+delta,90,1830);
  walk+=Mathf.Abs(prevPos-px)/92;
  if(py>0||vy>0){vy-=1990*dt;py=Mathf.Max(0,py+vy*dt);if(py==0)vy=0;}
  if(phase==null)return;
  if(!landed&&cast<=.24f&&cast>0){
   landed=true;Sound("wind");
   if(stagger>0&&Mathf.Abs(px-bx)<325){
    bool finish=phaseNo==actor.phases.Length-1 && state.foe<=actor.hp*.30f;
    hitDamage=RelicRuntime.hit(state,finish?state.foe+100:48);
    counterTime=.58f;
    impact=.38f;
    stagger=0;
    Debug.Log("COUNTER "+clock+" finish="+finish+" hp="+state.foe);
   }else if(Mathf.Abs(px-bx)<(armory&&equip>=0?Reach[Family]:675)){int strength=(armory&&equip>=0?Damage[Family]:13)+(story?journey.forge*3:0);
    if(foeWard>0){strength=Mathf.Max(1,strength-6);foeWard=0;}
    hitDamage=RelicRuntime.hit(state,strength);impact=.16f;}
  }
  if(state.hp<=0){failed=true;return;}
  if(state.foe<=0){dead=true;Debug.Log("WIN "+actor.id+" time="+clock);return;}
  if(phaseNo+1<actor.phases.Length&&100*state.foe<=actor.hp*actor.phases[phaseNo+1].threshold){
   phase=actor.phases[++phaseNo];enemyTime=-.45f;turn=phaseNo;triggered=false;foeWard=0;enemyHit=false;target=px;
   Debug.Log("PHASE "+actor.id+" "+(phaseNo+1)+" at "+clock);
  }
  if(stagger>0)return;
  enemyTime+=dt;
  if(!triggered&&enemyTime>=phase.wind){
   triggered=true;SignatureStart();Sound("wind");
   if(phase.trait==3)foeWard=1;
   Debug.Log("ABILITY "+actor.number+" phase="+phaseNo+" time="+clock+" trait="+phase.trait);
  }
  if(enemyTime<0||enemyTime>phase.wind+phase.active){
   float gap=Mathf.Abs(bx-px);if(!actor.sheet.StartsWith("cast")&&(gap>610||gap<265))bx=Mathf.Clamp(bx+Mathf.Sign(px-bx)*(gap<265?-1:1)*dt*(102+actor.level*2),170,1750);
  }
  if(enemyTime<=phase.wind*.38f){target=lockX=px;sourceX=entryX=bx;lastPulse=-1;arcBias=delay=0;}
  if(enemyTime>=phase.wind&&enemyTime<phase.wind+phase.active){
   float progress=Mathf.Clamp01((enemyTime-phase.wind)/phase.active);
   float lift=Mathf.Sin(progress*Mathf.PI);
   char intro=phase.sequence[0];
   if(lean!=0)bx=Mathf.Clamp(entryX+(lockX-entryX)*lean*lift,170,1750);
   else if("ijpu".IndexOf(intro)>=0)bx=Mathf.Lerp(entryX,lockX,.48f*lift);
   else if("dy".IndexOf(intro)>=0)bx=Mathf.Clamp(entryX+Mathf.Sign(entryX-lockX)*110*lift,180,1740);
  }
  if(EncounterHeight()>=370){
   float margin=Mathf.Clamp(EncounterHeight()*rig.ratio*.5f+28,170,553);
   bx=Mathf.Clamp(bx,margin,1920-margin);
  }
  if(enemyTime>=Cycle){enemyTime=0;turn++;enemyHit=false;triggered=false;target=px;}
  if(enemyTime>=phase.wind&&enemyTime<phase.wind+phase.active&&dodge<=0){
   float t=(enemyTime-phase.wind)/phase.active;
   for(int i=lastPulse+1;i<phase.sequence.Length;i++){
    if(!InPulse(i,t))continue;
    lastPulse=i;enemyHit=true;
    int d=i==0?phase.power:Mathf.Max(1,phase.power/3);
    if(story&&journey.armor)d=Mathf.Max(1,d-3);
    if(guard>0&&parryWindow>0&&state.energy>=9){
     state.energy-=9;
     Sound("metal");posture++;
     impact=.24f;
     enemyTime=phase.wind+phase.active;
     if(posture==2){
      posture=0;
      stagger=1.85f;
     }
     Debug.Log("PARRY "+clock+" stagger="+stagger);
     return;
    }
    if(guard>0&&state.energy>=9){state.energy-=9;d=Mathf.Max(1,d/(story&&journey.shield?8:4));}
    else{hitTime=.21f;cast=0;}
    if(guard<=0){
     PulseImpact(i);
     if(i==0)switch(phase.trait){
      case 1:bindTime=1.15f;break;
      case 2:scorchTime=1.5f;break;
      case 4:state.energy=Mathf.Max(0,state.energy-12);break;
      case 5:px=Mathf.Clamp(px+Mathf.Sign(px-bx)*105,90,1830);break;
      case 6:state.foe=Mathf.Min(actor.hp,state.foe+5);break;
     }
    }
    Sound("impact");RelicRuntime.hurt(state,d);flash=.2f;
    if(state.hp<=0){failed=true;Debug.Log("LOSS "+actor.id);return;}
   }
  }
 }
}
