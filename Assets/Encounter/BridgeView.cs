using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
public sealed partial class Bridge {
 GUIStyle face;Font font;Texture2D glow;bool menu;int page;string jumpTo="";
 void InitUI(){
  font=Font.CreateDynamicFontFromOSFont(new string[]{"Tahoma","Arial"},36);
  glow=new Texture2D(128,128,TextureFormat.RGBA32,false);
  for(int y=0;y<128;y++)for(int x=0;x<128;x++){
   float k=Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f))/63.5f);
   glow.SetPixel(x,y,new Color(1,1,1,k*k));
  }
  glow.Apply();
 }
 string T(string s)=>labels.TryGetValue(s,out var v)?v:s;
 void Box(float x,float y,float w,float h,Color c){
  GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
 }
 readonly GUIContent labelContent=new GUIContent();
 void Text(string s,float x,float y,float w,int size,Color col,TextAnchor align=TextAnchor.MiddleCenter){
  if(face==null)face=new GUIStyle(GUI.skin.label){font=font,clipping=TextClipping.Clip,wordWrap=false,padding=new RectOffset(0,0,0,0)};
  face.fontSize=size;face.alignment=align;
  var f=new Rect(x,y,w,size*1.6f);
  labelContent.text=s;
  while(face.fontSize>13&&face.CalcSize(labelContent).x>w-3)face.fontSize--;
  face.normal.textColor=new Color(0,0,0,.78f);GUI.Label(new Rect(x+1,y+2,w,f.height),labelContent,face);
  face.normal.textColor=col;GUI.Label(f,labelContent,face);
 }
 void Halo(float x,float y,float w,float h,Color c){
  GUI.color=c;GUI.DrawTexture(new Rect(x-w/2,y-h/2,w,h),glow);GUI.color=Color.white;
 }
 void Line(float ax,float ay,float bx,float by,float w,Color c){
  Vector2 v=new Vector2(bx-ax,by-ay);var mat=GUI.matrix;
  GUI.matrix=mat*Matrix4x4.TRS(new Vector3(ax,ay,0),Quaternion.Euler(0,0,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg),Vector3.one);
  Box(0,-w/2,v.magnitude,w,c);GUI.matrix=mat;
 }
 void Gem(float x,float y,float d,Color c){var mat=GUI.matrix;GUI.matrix=mat*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,45),Vector3.one);Box(-d/2,-d/2,d,d,c);GUI.matrix=mat;}
 void Seal(float x,float y,float r,Color c,int shape){
  Halo(x,y,r*3,r*3,new Color(c.r,c.g,c.b,.48f));
  int n=3+shape%8;float phase=clock*.5f;
  for(int z=0;z<n;z++){
   float a=phase+Mathf.PI*2*z/n,b=a+Mathf.PI*(shape%3==0?4:2)/n;
   Line(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r,x+Mathf.Cos(b)*r,y+Mathf.Sin(b)*r,2.5f,c);
   Gem(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r,5,c);
  }
  Gem(x,y,r*.48f,c);Gem(x,y,r*.25f,ink);
 }
 void Sprite(string key,int cell,float x,float y,float h,bool flip,Color tint){
  if(!sheets.TryGetValue(key,out var sheet)||!textures.TryGetValue(key,out var im))return;
  var a=sheet.cells[cell];float w=h*a.w/a.h;
  var uv=new Rect((a.x+.5f)/im.width,1-(a.y+a.h-.5f)/im.height,(a.w-1f)/im.width,(a.h-1f)/im.height);
  if(flip){uv.x+=uv.width;uv.width*=-1;}
  GUI.color=tint;GUI.DrawTextureWithTexCoords(new Rect(x-w/2,y-h,w,h),im,uv,true);GUI.color=Color.white;
 }
 int PlayerPose(){
   if(failed)return 19;if(hitTime>0)return 15;
   if(dodge>0)return dodge>.24f?11:dodge>.09f?13:14;
   if(py>0)return vy>250?12:vy>-330?13:14;
   if(cast>0)return Mathf.Clamp(9-(int)(cast*9),5,9);
   if(guard>0)return 6;
   if(DoorStep||Mathf.Abs(prevPos-px)>.1f)return ((int)(walk*2.2f))%5;
   return 10;
  }
 // Heights in the 1920x1080 gameplay space, relative to a 257-unit traveller.
 float EncounterHeight(){
  switch(actor.number){
   case 41:return 544;
   case 43:return 507;
   case 42:return 459;
   case 32:case 33:case 61:case 62:return 405+actor.number%5*12;
   case 45:case 53:return 372;
   case 149:return 355;
   case 159:return 436;
   case 46:case 47:case 65:case 67:case 74:return 510+actor.number%5*12;
   case 35:case 37:return 483;
   case 36:case 38:return 209;
   case 39:case 40:return 320;
   case 8:return 332;
  }
  if(actor.phases!=null&&actor.phases.Length>=3&&actor.level>0)
   return 304+Mathf.Min(47,actor.level)+actor.number%4*7;
  return actor.level>=25?284:249;
 }
 Color TravelerTint(){
  if(flash>0)return new Color(1,.65f,.48f);
  if(!path.Active||!path.Balanced)return Color.white;
  int rgb=path.BodyLight;
  return new Color((rgb>>16)/255f,(rgb>>8&255)/255f,(rgb&255)/255f);
 }
 void Body(bool hero){
  float x=hero?px:bx,y=floor-(hero?py:0);
  if(!hero){
   float height=EncounterHeight();
   float size=inspectRig?Mathf.Min(414,720/rig.ratio):Mathf.Min(height,(height>=370?1050:460)/rig.ratio);
   if(!story&&clip>=0){x=1060;size=Mathf.Min(inspectRig?443:365,765/rig.ratio);}
   if(phase!=null&&clip<0&&enemyTime>=phase.wind&&enemyTime<phase.wind+phase.active&&phase.sequence[0]=='i')y-=118*Mathf.Sin(Mathf.PI*(enemyTime-phase.wind)/phase.active);
   if(actor.number==510||actor.number==513||actor.number==517)y-=35+13*Mathf.Sin(clock*4);
   Halo(x,floor+1,size*1.1f,37,new Color(0,0,0,.94f));RigBody(x,y,size,px<bx);
   if(dialogue)Seal(x,y-size-58,26,gold,4);
   return;
  }
  int pose=PlayerPose();string key="traveler";
  var cells=sheets[key].cells;
  float h=257*Mathf.Clamp((float)cells[pose].h/cells[10].h,.24f,1.18f);
  if(!path.Active||!path.Balanced&&path.Grounded&&!path.StairUnderfoot(out _))Halo(x,floor+1,303,37,new Color(0,0,0,.94f));
  // Keep the selected painted cels for free movement. The matching contact
  // rig takes over wherever a hand or a planted boot has a world target.
  if(path.ClassicTraveler)hasPilgrim=path.Climbing||path.PortalSide!=0||path.StairUnderfoot(out _);
  if(hasPilgrim){h=257;DrawPilgrim(x,y,h);}else{
  if(hero&&dodge>0)for(int q=1;q<4;q++)Sprite(key,pose,x-lastDir*q*27,y,h,bx<x,new Color(.55f,.9f,1,.2f/q));
  Sprite(key,pose,x,y,h,bx<px,TravelerTint());
  }
  if(hero&&story&&!path.Climbing){
   if(journey.armor&&pose!=19)Mantle(x,y,h,pose);
   if(journey.shield){
    float offset=(guard>0?82:-57)*Mathf.Sign(bx-px);
    GUI.DrawTexture(new Rect(x+offset-51,y-h*.53f-59,102,118),Load("buckler"),ScaleMode.ScaleToFit,true);
   }
  }

  if(hero&&guard>0)Seal(px+Mathf.Sign(bx-px)*75,y-125,64,jade,6);
  if(path.Climbing)return;
  if(hero&&equip>=0&&armory)HeldWeapon(pose,x,y,h);
  if(hero&&equip>=0&&!armory){ColorUtility.TryParseHtmlString(data.relics[equip].color,out var c);float tx=px-Mathf.Sign(bx-px)*89,ty=y-197+8*Mathf.Sin(clock*4); Halo(tx,ty,118,118,c);Sprite("relic"+(equip/25),equip%25,tx,ty+28,56,false,Color.white);}
 }
 void Effects(){
  if(counterTime>0){
   float radius=240*(1-counterTime/.58f);
   for(int i=0;i<30;i++){
    float angle=i*Mathf.PI/15;
    Gem(bx+radius*Mathf.Cos(angle),floor-125+radius*.55f*Mathf.Sin(angle),counterTime*18,gold);
   }
  }
  if(phase==null||dead||failed)return;
  SignatureField();
  if(foeWard>0)Seal(bx,floor-130,86,jade,6);
  if(bindTime>0)Seal(px,floor-py-70,55,jade,4);
  if(scorchTime>0)Halo(px,floor-py-120,260,280,rust);
  if(cast>0&&mode==0&&(!armory||equip<0||Family==4)){
   float k=Mathf.Clamp01((.48f-cast)/.24f);float dest=px+Mathf.Sign(bx-px)*Mathf.Min(armory&&equip>=0?Reach[Family]:675,Mathf.Abs(bx-px));
   float x=Mathf.Lerp(px,dest,k);Halo(x,floor-164,185,88,jade);
   for(int q=0;q<9;q++){float a=x-q*14*Mathf.Sign(bx-px);Gem(a,floor-155+Mathf.Sin(q*.55f+clock*16)*10,15-q,jade);}
  }
  if(burst>0){
   var r=data.relics[slot];ColorUtility.TryParseHtmlString(r.color,out var c);
   float u=1-burst/.72f;Seal(bx,floor-157,45+u*125,c,r.shape);
   for(int q=0;q<23;q++){float a=6.283f*q/23;Gem(bx+Mathf.Cos(a)*u*216,floor-167+Mathf.Sin(a)*u*175,12*(1-u),c);}
  }
  if(impact>0)Halo(bx,floor-140,272,285,new Color(1,.82f,.62f,.83f));
  if(enemyTime<0||enemyTime>=phase.wind+phase.active)return;
  PaintSequence();
 }
 void Bar(float x,float y,float width,float h,float f,Color color){
  Box(x-2,y-2,width+4,h+4,new Color(.04f,.05f,.07f,.86f));
  Box(x,y,width,h,new Color(.23f,.23f,.25f));Box(x,y,width*Mathf.Clamp01(f),h,color);Gem(x,y+h/2,h*.75f,gold);
 }
 void HUD(){
  Box(42,40,500,133,ink);Box(42,40,5,133,gold);
  Text(T("ردپای نمک"),67,48,445,29,gold,TextAnchor.MiddleRight);
  Text(state.hp+" / "+state.maxHp,69,52,250,22,Color.white,TextAnchor.MiddleLeft);
  Bar(71,109,440,14,state.hp/(float)state.maxHp,new Color(.81f,.28f,.25f));Bar(71,139,440,8,state.energy*.01f,jade);
  if(state.ward>0)Bar(71,154,440,4,state.ward/50f,gold);
  Box(1307,40,570,133,ink);Box(1872,40,5,133,gold);
  Text(actor.display,1475,47,363,29,gold,TextAnchor.MiddleRight);Text(actor.id,1334,51,155,21,Color.white,TextAnchor.MiddleLeft);
  Text(actor.kind,1598,100,240,22,jade,TextAnchor.MiddleRight);
  Text(actor.level>0?actor.level+"   "+T("سطح"):T("دیدار"),1335,100,245,23,Color.white,TextAnchor.MiddleLeft);
  if(phase!=null){
   if(stagger>0||posture>0||counterTime>0){
    Box(720,238,480,88,ink);
    string status=counterTime>0?"ضربهٔ پاسخ":stagger>0?"تعادل شکست":"دفع موفق";
    Text(T(status)+(stagger>0?"    J":""),730,244,460,26,gold);
    Bar(754,303,412,7,stagger>0?stagger/1.85f:posture*.5f,jade);
   }
   Box(466,823,988,111,ink);
   Text(phase.display,716,830,458,phase.sequence.Length>=4?19:23,gold);
   Text((phaseNo+1)+" / "+actor.phases.Length+"   "+T("مرحله"),1173,832,240,20,Color.white,TextAnchor.MiddleRight);
   Text(state.foe+" / "+actor.hp,501,832,200,21,Color.white,TextAnchor.MiddleLeft);
   Bar(503,882,914,15,state.foe/(float)actor.hp,rust);
   foreach(var a in actor.phases)Gem(503+9.14f*a.threshold,889,12,gold);
   if(!dead)Bar(503,912,914,4,enemyTime/phase.wind,enemyTime<phase.wind?gold:jade);
   if(enemyTime>=0&&enemyTime<phase.wind+phase.active&&!dead){Box(672,68,576,65,ink);Text(phase.skillDisplay??T(phase.pattern),675,76,570,25,rust);}
  }else{Box(480,819,960,110,ink);Text(dialogue?DialogueLine():"F   /   "+T("گفت‌وگو"),498,845,924,29,gold);}
  Box(42,810,382,124,ink);
  if(equip<0)Text("X   /   "+T(armory?"انتخاب سلاح":"دریافت نشان"),54,846,355,24,gold);
  else{
   var r=data.relics[equip];ColorUtility.TryParseHtmlString(r.color,out var color);Halo(106,870,125,125,color);GearIcon(106,913,85);
   Text(data.relicNames[equip],157,820,244,25,color);
   Text(state.cd>0?state.cd.ToString("F1")+" s":data.skills[equip],157,863,244,20,Color.white);
   Bar(165,907,228,5,1-state.cd/r.cd,color);
  }
  Box(1498,810,380,124,ink);Text(demo?T("نمایش خودکار"):T("بازی آزاد"),1506,824,365,25,jade);
  Text("ENTER   /   "+(demo?T("بازی آزاد"):T("نمایش خودکار")),1508,870,361,20,gold);
  Box(0,969,1920,111,ink);
  string[] keys={"A D","SPACE","J","K","L","SHIFT","Z X","TAB","F8","ESC"};
  string[] ids={"حرکت","پرش","کنش","نیروی ویژه","دفاع","جا‌خالی","انتخاب سلاح","فهرست","ثبت قاب","مکث"};
  for(int i=0;i<keys.Length;i++){Text(keys[i],i*192,980,192,20,gold);Text(T(ids[i]),i*192,1013,192,20,Color.white);}
  if(notice>0){Box(650,230,620,66,ink);Text(T(message),650,238,620,26,jade);}
  if(paused)Text("F5    "+T("ذخیرهٔ مسیر")+"         F9    "+T("بازگشت به مسیر"),570,565,780,26,gold);
  if(dead||failed||paused||EncounterNotes.Frozen){Box(564,348,792,188,ink);Text(T(EncounterNotes.Frozen?"توقف ثبت تصویر":paused?"مکث":failed?"تلاش دوباره":"پایان رویارویی"),570,374,780,35,gold);
   Text(EncounterNotes.Frozen?"F8":paused?"ESC":"R   /   "+T("دوباره")+"       ·       TAB   /   "+T("فهرست"),586,452,748,25,Color.white);}
 }
 bool Btn(int x,int y,int w,int h,string s,bool selected=false){
  var r=new Rect(x,y,w,h);Box(x,y,w,h,selected?new Color(.29f,.25f,.18f):r.Contains(Event.current.mousePosition)?new Color(.18f,.27f,.32f):new Color(.09f,.14f,.18f));
  Text(s,x+4,y+h/2-18,w-8,22,selected?gold:Color.white);return GUI.Button(r,"",GUIStyle.none);
 }
 void Menu(){
  Box(0,0,1920,1080,new Color(.02f,.04f,.065f,.95f));
  Text(T("فهرست"),1440,39,330,35,gold,TextAnchor.MiddleRight);
  int pages=(data.actors.Length+19)/20;
  if(Btn(120,50,158,52,T("بستن"))){menu=false;return;}
  if(Btn(305,50,115,52,"−"))page=(page+pages-1)%pages;
  Text((page+1)+" / "+pages,425,52,145,25,gold);
  if(Btn(570,50,115,52,"+"))page=(page+1)%pages;
  int start=page*20;
  jumpTo=GUI.TextField(new Rect(790,52,155,51),jumpTo,12,new GUIStyle(GUI.skin.textField){fontSize=26,alignment=TextAnchor.MiddleCenter});
  Text("079-A   /   000-C",766,100,215,16,jade);
  if(Btn(963,51,150,52,T("ورود"))){
   if(OpenChoice(jumpTo))return;
   jumpTo="";
  }
  for(int j=0;j<20&&start+j<data.actors.Length;j++){
   int v=start+j;var a=data.actors[v];int x=124+(3-j%4)*426,y=142+j/4*115;
   if(Btn(x,y,408,96,(v+1)+"    "+a.display,v==index)&&sheets.ContainsKey(a.sheet)){ResetActor(v);menu=false;return;}
  }
  Text(T("انتخاب نقش"),1407,724,383,30,gold,TextAnchor.MiddleRight);
  if(Btn(127,724,126,53,"Z  −"))ChangeGear(-1);if(Btn(277,724,126,53,"X  +"))ChangeGear(1);
  if(equip>=0){
   Text((equip+1)+" / 50     "+data.relicNames[equip]+"    ·    "+data.skills[equip],436,726,966,26,jade);
   Text(data.effects[equip],124,816,1674,27,Color.white);GearIcon(1630,895,113);
  }else Text(T(armory?"بدون سلاح":"بدون نشان"),533,726,810,27,gold);
  if(Btn(126,935,260,64,T("خروج")))Application.Quit();
  if(Btn(1515,935,260,64,T("بازگشت")))menu=false;
 }
 Matrix4x4 worldView=Matrix4x4.identity;
 void OnGUI(){
  if(data==null||state==null)return;
  if(clip<0&&!menu&&panel==""&&Event.current.type!=EventType.Repaint)return;
  float k=Mathf.Min(Screen.width/1920f,Screen.height/1080f);
  GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*k)/2,(Screen.height-1080*k)/2),Quaternion.identity,new Vector3(k,k,1));
  if(Event.current.type==EventType.Repaint&&panel!="intro"&&panel!="ending"){
   float offset=-220-(px-960)*.054f;
   bool bridge=OnBridge;
   if(path.Active){
    path.ShadowPose=panel==""&&clip<0&&path.ClassicTraveler&&!path.Climbing&&path.PortalSide==0&&!path.StairUnderfoot(out _)?PlayerPose():-1;
    path.MirrorPose=bx<px;
    PaintPath();
   }else if(bridge&&Backdrop("terrace"))
    GUI.DrawTexture(new Rect(offset,0,2368,1332),textures["terrace"]);
   else if(story&&place==0&&phase==null&&panel==""&&clip<0)
    // Centre the open courtyard between the two portals without moving the floor.
    GUI.DrawTexture(new Rect(0,-135,2272,1278),Backdrop("palace"));
   else if(story||panel=="home"||panel=="tutorial"||panel=="options")
    GUI.DrawTexture(new Rect(0,0,1920,1080),Backdrop(story?backgrounds[place]:"palace"));
   else if(Load("alborz")&&Load("stone")){
    GUI.DrawTexture(new Rect(offset*.79f,0,2205,floor),textures["alborz"]);
    GUI.DrawTexture(new Rect(offset*.79f,floor,2205,735),textures["stone"]);
   }else GUI.DrawTexture(new Rect(offset,0,2368,1332),Backdrop("terrace"));
   if(!path.Active&&panel==""&&clip<0){
    PaintPath(bridge?4:story?place:5,px*.1f,story&&phase==null?place:-1);
   }
   if(panel==""){
    var screen=GUI.matrix;
    if(story&&clip<0){
     float zoom=(path.Active?path.Scale:phase==null&&!bridge?PalacePath.TravelHeight:bridge?194:travelHeights[place])/257f;
     // Keep both actors in frame and their feet on the same baseline.
     float pivot=path.Active||zoom>1||phase==null?px:960;
     float baseline=path.Active?path.Y-path.CameraY+py*zoom:floor;
     worldView=Matrix4x4.TRS(new Vector3(pivot*(1-zoom),baseline-floor*zoom,0),Quaternion.identity,new Vector3(zoom,zoom,1));
     GUI.matrix=screen*worldView;
    }
    try{
     if(!path.Active)Body(false);
     if(clip<0){
      if(crossing!=0){
       // Local depth affects the traveller and equipment only, never the NPC.
       float size=worldView.m00*path.Recede;
       float foot=path.Active?path.Y-path.CameraY:floor;
       worldView=Matrix4x4.TRS(new Vector3(path.PortalX(px)-px*size,foot-path.Rise-floor*size,0),Quaternion.identity,new Vector3(size,size,1));
       GUI.matrix=screen*worldView;
      }
      if(path.Active&&path.Balanced&&story){
       // Compose once, after local portal recession, for both mesh and GUI layers.
       float z=path.TravelZoom;
       worldView=Matrix4x4.TRS(new Vector3(path.TravelOffsetX,path.TravelOffsetY,0),Quaternion.identity,new Vector3(z,z,1))*worldView;
       GUI.matrix=screen*worldView;
      }
      Body(true);Effects();
      if(path.Depth>0)Halo(px,floor-126,446,526,new Color(.025f,.017f,.045f,.74f*path.Depth));
     }
    }finally{
     GUI.matrix=screen;
     worldView=Matrix4x4.identity;
    }
    if(!path.Active&&crossing==0){if(clip<0)HUD();RigHUD();}
   }
  }
  if(menu)Menu();else if(clip>=0&&panel=="")RigPanel();else JourneyUI();
  if(doorCover>0&&Event.current.type==EventType.Repaint)
   Box(0,0,1920,1080,new Color(.024f,.019f,.028f,PalacePath.DoorShade(doorCover)));
 }
}
