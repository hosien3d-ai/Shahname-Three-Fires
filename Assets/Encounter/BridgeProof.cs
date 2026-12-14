using System;
using System.IO;
using UnityEngine;
using System.Collections;

public sealed partial class Bridge {
 // This exporter only drives the same player update and post-HUD framebuffer used in a normal session.
 int proofFrame;
 IEnumerator Start(){
  if(autoMode==""||autoMode=="profile"||!Has("-proof"))yield break;
  string dest=Arg("-proof");Directory.CreateDirectory(dest);
  Time.captureFramerate=Has("-smooth")?60:25;var eof=new WaitForEndOfFrame();
  Debug.Log("VERSION "+Application.buildGUID+" "+autoMode);
  yield return eof;
  if(autoMode=="palette"){
   foreach(string item in Arg("-list","079-C,000-B,041-A,079-A").Split(',')){
    if(!OpenChoice(item))throw new Exception("Invalid review selection "+item);
    string expected=item=="000"?PilgrimTag(""):item;
    if((item.StartsWith("000")?playerBuffer.actor.design:rig.design)!=expected)throw new Exception("Wrong art "+item);
    if(Has("-comparison")){clip=-1;inspectRig=playlist=false;px=520;bx=1320;}
    yield return null;yield return eof;SaveFrame(Path.Combine(dest,item+".jpg"));
   }
   if(OpenChoice("999-A")||OpenChoice("042-../")||OpenChoice("000-K"))throw new Exception("Bad code accepted");
   Debug.Log("PALETTE PASS");
  }else if(autoMode=="audit"){
   int clips=0,passed=0,seen=0;
   var signatures=new System.Collections.Generic.HashSet<ulong>();
   int repeats=0,angleRepeats=0;
   var arcs=new System.Collections.Generic.HashSet<ulong>();
   for(int n=0;n<data.actors.Length;n++){
    ResetActor(n);int checks=0;
    if(phrases[actor.number]==null)throw new Exception("Missing score "+actor.number);
    if(Has("-allMasters")&&designs.Length==0)throw new Exception("Missing art "+actor.number);
    for(int v=1;v<designs.Length;v++){
     ApplyDesign(v);
     if(Has("-stills")){
      clip=0;clipClock=.3f;inspectRig=true;
      yield return null;yield return eof;SaveFrame(Path.Combine(dest,rig.design+".jpg"));
     }
     for(clip=0;clip<rig.clips.Length;clip++)for(int k=0;k<16;k++){clipClock=k*.149f;SolvePose();CheckLinks();}
    }
    if(designs.Length>1)ApplyDesign(0);
    BeginReview();
    int shown=0;float baseSec=palmSlot<0?7.5f:12.5f;
    for(float sample=0;sample<baseSec+3.65f*rig.clips.Length+1;sample+=.25f){
     ReviewStep(.25f,false);if(clip<0)break;
     if(sample+.25f>=baseSec && clip==shown)shown++;
     SolvePose();CheckLinks();
    }
    if(shown!=rig.clips.Length||clip>=0)throw new Exception("Tour mismatch "+n);
    walkthrough=tour=false;ResetActor(n);
    for(clip=0;clip<rig.clips.Length;clip++){
     ulong signature=14695981039346656037UL,arcHash=14695981039346656037UL;
     Vector2[] initial=new Vector2[unit.Length];
     for(int q=0;q<16;q++){
      clipClock=q*.123f;SolvePose();CheckLinks();
      // Compare only joint rotation changes, independent of limb length,
      // image scale, joint offsets, absolute opening pose and character ID.
      for(int ji=0;ji<unit.Length;ji++){
       if(q==0){initial[ji]=unit[ji];continue;}
       float delta=initial[ji].x*unit[ji].y-initial[ji].y*unit[ji].x;
       unchecked{arcHash=(arcHash^(uint)Mathf.RoundToInt(delta*1024))*1099511628211UL;}
      }
      foreach(Vector2 pt in posed){
       unchecked { signature=(signature^(uint)Mathf.RoundToInt(pt.x*4096))*1099511628211UL;
                   signature=(signature^(uint)Mathf.RoundToInt(pt.y*4096))*1099511628211UL; }
      }
      foreach(Vector2 pt in posed)if(float.IsNaN(pt.x)||float.IsNaN(pt.y)||float.IsInfinity(pt.x)||float.IsInfinity(pt.y))throw new Exception("Invalid pose "+actor.id);
     }
     if(!signatures.Add(signature)){repeats++;Debug.Log("DUPLICATE "+actor.number+" "+clip);}
     if(!arcs.Add(arcHash)){angleRepeats++;Debug.Log("REPEATED ARC "+actor.number+" "+clip);}
     clips++;
    }
    clip=-1;
    if(phase!=null){
     equip=n==40||n==7?3:(n+9)%50;
     for(int f=0;f<1400&&!dead&&!failed;f++){
      DemoStep(.04f);SolvePose();CheckLinks();
      if(triggered&&phaseNo==checks){checks++;seen++;}
     }
     if(dead&&checks==actor.phases.Length)passed++;
     else Debug.Log("REVIEW "+actor.id+" hp="+state.hp+" foe="+state.foe+" check="+checks);
    }else{
     for(int f=0;f<75;f++)DemoStep(.04f);
     if(!dialogue)Debug.Log("VISIT FAILED "+actor.id);
    }
    bonesOn=Has("-bones");clip=actor.level>0?10:4;clipClock=1.02f;inspectRig=true;
    yield return null;yield return eof;
    if(Has("-stills"))SaveFrame(Path.Combine(dest,actor.number.ToString("D3")+".jpg"));
   }
   Debug.Log("RIG LENGTH error="+boneError+" edge="+edgeError+" samples="+testedParts);
   if(boneError>.00001f||edgeError>.00001f)throw new Exception("Rigid transform check failed");
   Debug.Log("ANGLE SERIES "+arcs.Count+" repeats="+angleRepeats);
   Debug.Log("POSE SERIES "+signatures.Count+" repeats="+repeats);
   Debug.Log("RIG AUDIT "+clips+" victories="+passed+" phaseChecks="+seen);
  }else if(autoMode=="footprint"){
   // Capture the same rigid mesh, transparency and pose that are drawn over
   // the world. Remove the backdrop so even a blue boot can be classified.
   const int W=640,H=416;
   var target=RenderTexture.GetTemporary(1536,864,0,RenderTextureFormat.ARGB32);
   var pixels=new Texture2D(W,H,TextureFormat.RGBA32,false);
   var plane=new byte[W*H];
   int count=int.Parse(Arg("-samples","16"));
   var codes=File.ReadAllLines(Arg("-codes"));
   foreach(var code in codes){
    if(!OpenChoice(code)||rig.design!=code)throw new Exception("Unavailable stride "+code);
    if(rig.bones[0].name!="pelvis")continue;
    inspectRig=true;focus=0;playlist=separate=bonesOn=false;
    yield return null;yield return eof;
    string file=Path.Combine(dest,code+".alpha");
    using(var stream=File.Create(file+".tmp")){
     for(int gait=0;gait<2;gait++){
      clip=Array.FindIndex(rig.clips,g=>g.motion==(gait==0?3:2));
      if(clip<0)continue;
      float speed=Mathf.Clamp(1.14f-rig.ratio*.21f+actor.level*.003f+rig.span*.27f-rig.sink*.18f,.7f,1.35f)*Cadence();
      for(int q=0;q<count;q++){
       clipClock=(gait==0?.94f:.59f)*q/(count*speed);
       var before=RenderTexture.active;
       try{
        RenderTexture.active=target;GL.Clear(true,true,Color.clear);
        RigBody(960,1010,1030,false);
        pixels.ReadPixels(new Rect(448,24,W,H),0,0,false);
       }finally{RenderTexture.active=before;}
       var raw=pixels.GetRawTextureData<byte>();
       for(int a=0;a<plane.Length;a++)plane[a]=raw[4*a+3];
       stream.Write(plane,0,plane.Length);
       CheckLinks();
      }
     }
    }
    if(File.Exists(file))File.Delete(file);
    File.Move(file+".tmp",file);
   }
   RenderTexture.ReleaseTemporary(target);Destroy(pixels);
   Debug.Log("CONTACT CHECK "+codes.Length+" length="+boneError+" edge="+edgeError);
  }else if(autoMode=="strides"){
   foreach(string item in Arg("-list","081-A").Split(',')){
    if(!OpenChoice(item)||rig.design!=item)throw new Exception("Invalid stride selection "+item);
    playlist=bonesOn=false;inspectRig=true;focus=0;separate=false;
    for(int k=0;k<2;k++){
     clip=Array.FindIndex(rig.clips,g=>g.motion==(k==0?3:2));
     if(clip<0)continue;
     int count=int.Parse(Arg("-samples","12"));
     for(int q=0;q<count;q++){
      clipClock=(k==0?.94f:.59f)*q/count;
      yield return null;yield return eof;CheckLinks();
      var snap=ScreenCapture.CaptureScreenshotAsTexture();
      File.WriteAllBytes(Path.Combine(dest,item+"-"+k+"-"+q+".png"),snap.EncodeToPNG());Destroy(snap);
     }
    }
   }
  }else if(autoMode=="choices"){
   // Use the same native inspector frame, HUD, rig and animation controller as gameplay.
   int frameNumber=0;
   foreach(string item in Arg("-list","79,41,81").Split(',')){
    ResetActor(int.Parse(item)-1);inspectRig=true;
    for(int v=0;v<designs.Length;v++){
     ApplyDesign(v);
     for(int f=0;f<125;f++){
      clip=f<54?10:4;
      clipClock=f<54?f*.04f:(f-54)*.04f;
      focus=f<54?0:f<92?1:2;separate=bonesOn=false;
      yield return null;yield return eof;
      SaveFrame(Path.Combine(dest,"show-"+(frameNumber++).ToString("D5")+".jpg"));
     }
    }
   }
   Debug.Log("CHOICE FRAMES "+frameNumber);
  }else if(autoMode=="artcheck"||autoMode=="reel"){
   foreach(string item in Arg("-list","2,8,41,79,35,39,48,55,77,100").Split(',')){
    ResetActor(int.Parse(item)-1);inspectRig=autoMode=="artcheck";
    int total=autoMode=="artcheck"?9:int.Parse(Arg("-length","100"));
    for(int f=0;f<total;f++){
     if(autoMode=="artcheck"){
      bonesOn=f==1||f==3||f==5||f==7;clip=f<2?0:phase==null?4:10;clipClock=f<2?.1f:1.04f;if(Has("-grip")){clip=4;clipClock=f*.205f;}
      focus=Has("-grip")?2:f<4||f==8?0:f<=5?1:2;separate=f==8&&!Has("-grip");if(Has("-grip"))bonesOn=false;
     }else{
      bonesOn=Has("-bones");
      if(Has("-gestures")){inspectRig=true;clip=(f/50)%rig.clips.Length;clipClock=(f%50)*.04f;if(Has("-smooth")){clip=(f/146)%rig.clips.Length;clipClock=(f%146)/60f;}
       if(Has("-details")){focus=f<75?0:f<150?1:f<225?2:0;separate=f>=225;bonesOn=f%75<30;clip=4;clipClock=f*.04f;}}
      else if(!dead&&!failed)DemoStep(Has("-smooth")?1f/60:.04f);
      else fallTime+=.04f;
     }
     yield return null;yield return eof;
     string path=Path.Combine(dest,item+"-"+f.ToString("D4"));
     if(autoMode=="artcheck"){
      var tex=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(path+".png",tex.EncodeToPNG());Destroy(tex);
     }else SaveFrame(path+".jpg");
     if(fallTime>.65f)break;
    }
   }
  }else if(autoMode=="journey"){
   panel="home";
   foreach(string action in new[]{"home","options","back","begin","tutorial","hub","map","forge","smith","upgrade","bag","armor","shield","back","fire","altar","rank","pass","trail","solve","side","trial","victory","pass","trial","victory","pass","trial","victory"}){
    if(action=="home"||action=="smith"||action=="altar"||action=="trail")panel=action;
    else if(action=="solve"){Rune(2);Rune(0);Rune(1);}
    else Command(action);
    Debug.Log("SCENE "+action+" at "+proofFrame+" chapter="+journey.chapter+" panel="+panel);
    for(int tick=0;tick<(action=="trial"?750:action=="begin"||panel=="ending"?160:46);tick++){
     if(action=="trial"){
      float goal=bx-Reach[Family]*.7f;
      Run(.04f,Mathf.Abs(px-goal)>25?Mathf.Sign(goal-px):0,false,false,Mathf.Abs(px-bx)<Reach[Family],clock>1.3f,false);
     }else if(panel=="")Run(.04f,tick<34?1:0,false,false,false,false,false);
     else cinema+=.04f;
     yield return null;yield return eof;
     SaveFrame(Path.Combine(dest,proofFrame.ToString("D4")+".jpg"));proofFrame++;
     if(action=="trial"&&(failed||dead))break;
    }
    if(failed){Debug.LogError("JOURNEY failed");break;}
   }
   Debug.Log("JOURNEY result "+journey.chapter+" frames="+proofFrame+" ending="+panel);
  }else if(autoMode=="visits"&&Has("-list")){
   foreach(string item in Arg("-list").Split(',')){
    int number=int.Parse(item);
    ResetActor(number-1);equip=-1;
    string folder=Path.Combine(dest,number.ToString("D3"));Directory.CreateDirectory(folder);
    for(int f=0;f<80;f++){
     Run(.04f,f<40?1:0,false,false,false,false,false);
     yield return null;yield return eof;
     SaveFrame(Path.Combine(folder,f.ToString("D4")+".jpg"));
    }
    Debug.Log("VISIT "+number+" dialogue="+dialogue+" time="+greeting);
   }
  }else if(autoMode=="visits"){
   foreach(int number in new int[]{77,81,88}){
    ResetActor(number-1);equip=-1;
    string folder=Path.Combine(dest,number.ToString("D3"));Directory.CreateDirectory(folder);
    for(int f=0;f<145;f++){
     Run(.04f,f<40?1:0,false,false,false,false,false);
     yield return null;yield return eof;
     SaveFrame(Path.Combine(folder,f.ToString("D4")+".jpg"));
    }
    Debug.Log("VISIT "+number+" dialogue="+dialogue+" time="+greeting);
   }
   SaveCheckpoint();ResetActor(40);LoadCheckpoint();
   Debug.Log("RELOAD "+actor.number+" equip="+equip);
  }else if(autoMode=="deflect"){
   equip=10;ResetActor(41);px=910;bx=1110;
   int frame=0;
   while(frame<900&&!dead&&!failed){
    float gap=Mathf.Abs(bx-px);
    float dir=gap>204?Mathf.Sign(bx-px):0;
    float contact=phase.wind;
    if(phase.mode==0)contact+=phase.active*Mathf.Max(0,gap-95)/(gap+360);
    if(phase.mode==1)contact+=phase.active*.56f;
    if(phase.mode==3)contact+=phase.active*.80f;
    bool defend=stagger<=0&&enemyTime>=contact-.085f&&enemyTime<contact+.11f;
    bool strike=stagger>0&&stagger<1.38f;
    Run(.04f,dir,false,false,strike,false,defend);
    yield return null;yield return eof;
    SaveFrame(Path.Combine(dest,frame.ToString("D4")+".jpg"));frame++;
   }
   Debug.Log("DEFLECT frames="+frame+" hp="+state.hp+" won="+dead);
  }else if(autoMode=="weaponfilms"){
   foreach(string item in Arg("-list","1").Split(',')){
    int id=int.Parse(item);equip=id-1;ResetActor(40);px=980;bx=px+Reach[Family]*.46f;state.hp=68;
    string folder=Path.Combine(dest,id.ToString("D3"));Directory.CreateDirectory(folder);
    for(int f=0;f<66;f++){
     Run(.04f,0,false,false,f==8,f==38,false);yield return null;yield return eof;
     SaveFrame(Path.Combine(folder,f.ToString("D4")+".jpg"));
     if(f==38)Debug.Log("ARM "+id+" cd="+state.cd+" hit="+hitDamage);
    }
   }
  }else if(autoMode=="gallery"||autoMode=="seals"){
   bool seals=autoMode=="seals";
   for(int n=0;n<(seals?data.relics.Length:data.actors.Length);n++){
    int a=seals?40:n;
    if(!sheets.ContainsKey(data.actors[a].sheet)){Debug.LogError("Missing "+a);continue;}
    equip=seals?n:-1;ResetActor(a);px=seals?860:585;bx=seals?1300:1320;
    if(seals){
     state.hp=67;
     Run(.04f,0,false,false,false,true,false);
     for(int j=0;j<6;j++)Run(.04f,0,false,false,false,false,false);
     Debug.Log("CAST "+(n+1)+" "+state.cd+" "+state.energy);
    }
    yield return null;yield return eof;
    SaveFrame(Path.Combine(dest,(n+1).ToString("D3")+".jpg"));
   }
  }else{
   var ids=Arg("-list","41,8,30,54,60").Split(',');
   foreach(var s in ids){
    int n=int.Parse(s);
    string output=Path.Combine(dest,n.ToString("D3"));Directory.CreateDirectory(output);
    equip=n==41?3:n==8?16:(n+8)%50;ResetActor(n-1);int frame=0;
    do{
     yield return null;yield return eof;
     SaveFrame(Path.Combine(output,frame.ToString("D4")+".jpg"));
     frame++;
    }while(!dead&&!failed&&frame<1100);
    Debug.Log("FILM "+n+" "+frame+" won="+dead+" health="+state.hp+" remaining="+state.foe);
   }
  }
  Debug.Log("EXPORT OK "+autoMode);Application.Quit(0);
 }
 void SaveFrame(string p){
  var t=ScreenCapture.CaptureScreenshotAsTexture();
  File.WriteAllBytes(p,t.EncodeToJPG(96));Destroy(t);
 }
}

