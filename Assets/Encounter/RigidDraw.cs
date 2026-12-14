using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;
public sealed partial class Bridge {
 Texture2D cutAtlas;
 Vector2[] corners;
 int[] owner;
 int focus,headSlot,palmSlot,otherSlot;
 bool separate,blink;
 float[] fingerBends=new float[5];
 float grip,jawOpen,faceLift,reachMotion;
 float edgeError,boneError;int testedParts;
 void ReadPieces(){
  focus=0;headSlot=palmSlot=otherSlot=-1;
  for(int j=0;j<rig.bones.Length;j++){
   var name=rig.bones[j].name;
   if(name=="neck"||name=="head1"||name=="beak1"||name=="coil10")headSlot=j;
   if(name=="hand"){if(otherSlot<0)otherSlot=j;palmSlot=j;}
  }
  using(var f=new BinaryReader(new GZipStream(File.OpenRead((string.IsNullOrEmpty(rig.design)?Path.Combine(root,"Pieces",actor.number+".bytes"):Path.Combine(root,"Masters",rig.design+".bytes"))),CompressionMode.Decompress))){
   int w=f.ReadInt32(),h=f.ReadInt32(),tw=f.ReadInt32(),th=f.ReadInt32(),total=f.ReadInt32();
   if(total!=rig.parts)throw new InvalidDataException(actor.id);
   bool compactMaster=!string.IsNullOrEmpty(rig.design)&&h==1080&&tw>=1280;
   int added=rig.bones.Length>=21&&rig.bones[0].name=="pelvis"&&rig.bones[20].name=="foot"&&(tw>=3000||compactMaster)?6:0;
   int[,] pieces=new int[total+added,7];
   for(int i=added;i<total+added;i++)for(int k=0;k<7;k++)pieces[i,k]=f.ReadInt32();
   int originalHeight=th;
   int lining=th+Mathf.CeilToInt(.44f*h)+24;
   if(added>0)th=lining+Mathf.CeilToInt(.55f*h)+12;
   var rgba=new byte[checked(tw*th*4)];
   int remaining=tw*originalHeight*4;
   for(int pos=0;pos<remaining;){
    int read=f.Read(rgba,pos,remaining-pos);
    if(read<1)throw new EndOfStreamException(rig.design);
    pos+=read;
   }
   if(added>0){
    rig.drape=0;
    pieces=DrapeBorder(pieces,rgba,w,h,tw,added,lining);
    TrimCuffs(pieces,rgba,tw,h,added);
    FitLining(rgba,pieces,w,h,tw,originalHeight,added,lining);
   }
   total=pieces.GetLength(0);
   verts=new Vector3[4*total];corners=new Vector2[verts.Length];owner=new int[total];
   Vector2[] uv=new Vector2[verts.Length];int[] tris=new int[total*6];
   for(int i=0;i<total;i++){
    owner[i]=pieces[i,0];
    int x=pieces[i,1],y=pieces[i,2],cw=pieces[i,3],ch=pieces[i,4],u=pieces[i,5],v=pieces[i,6];
    for(int q=0;q<4;q++){
     float du=q==0||q==3?0:cw,dv=q<2?0:ch;
     float density=string.IsNullOrEmpty(rig.design)&&(rig.bones[owner[i]].kind>=30||rig.bones[owner[i]].name=="palmSkin")?8f:1f;
     corners[i*4+q]=new Vector2((x+du/density-w*.5f)/h,(y+dv/density)/h-1);
     uv[i*4+q]=new Vector2((u+du)/tw,(v+dv)/th);
    }
    int t=i*6,a=i*4;
    tris[t]=a;tris[t+1]=a+1;tris[t+2]=a+2;tris[t+3]=a;tris[t+4]=a+2;tris[t+5]=a+3;
   }
   if(cutAtlas)Destroy(cutAtlas);
   cutAtlas=new Texture2D(tw,th,TextureFormat.RGBA32,false);
   cutAtlas.wrapMode=TextureWrapMode.Clamp;cutAtlas.filterMode=FilterMode.Bilinear;
   AtlasEdges.Restore(rgba,tw,th);
   cutAtlas.LoadRawTextureData(rgba);cutAtlas.Apply(false,true);
   mesh.Clear();mesh.vertices=verts;mesh.uv=uv;mesh.triangles=tris;
   mesh.bounds=new Bounds(Vector3.zero,new Vector3(10000,10000,1));
   skin.mainTexture=cutAtlas;
  }
 }
 // The ankle target is projected onto the reachable annulus; both links keep their rest length.
 void PlantLeg(int j,float cycle,float travel,float hop){
  int knee=j-1,hip=j-2;Vector2 p=posed[hip];
  float a=Vector2.Distance(bind[hip],bind[knee]),b=Vector2.Distance(bind[j],bind[knee]);
  if(a<.003f||b<.003f)return;
  float side=rig.bones[j].kind==7?1:-1;
  // Slow the support foot through contact, let the other foot pass in an arc.
  float step=cycle+(side>0?0:Mathf.PI);
  float cover=rig.drape;
  string phrasing=phrases[paintingPlayer?2:rig.id];
  float weight=Style(phrasing,4,personalTime);
  float heelTurn=Style(phrasing,side>0?0:1,personalTime);
  float reach=Mathf.Clamp((a+b)*(.195f+.006f*heelTurn),.068f,.105f);
  step+=.062f*weight*Mathf.Sin(step)+.086f*side*Mathf.Sin(2*step);
  float air=Mathf.Max(0,Mathf.Cos(step)-.045f);
  float lift=air*air*(.048f-.014f*Mathf.Sin(step))*(1-.63f*cover);
  float stride=Mathf.Min(travel,1.56f)*reach*(1-.68f*cover);
  float offset=(Mathf.Sin(step)+.066f*Mathf.Sin(2*step))*stride;
  var goal=bind[j]+new Vector2(offset,-hop/260-travel*lift);
  if(cover>0){
   // Track the actual tilted skirt. Its pivot is not the ground origin.
   var under=posed[1]+Rotate(bind[j]-bind[1],unit[1]);
   float window=Mathf.Lerp(.13f,.024f,cover);
   goal.x=Mathf.Clamp(goal.x,under.x-window,under.x+window);
   // Limit the heel lead to what the skirt can expose in this pose.
   goal.x=Mathf.Lerp(goal.x,under.x+.66f*offset,cover*.57f);
  }
  var v=goal-p;float d=Mathf.Clamp(v.magnitude,Mathf.Abs(a-b)+.0001f,a+b-.0001f);
  if(v.sqrMagnitude<.000001f)return;
  var axis=v.normalized;float axial=(a*a+d*d-b*b)/(2*d);
  float sideStep=Mathf.Sqrt(Mathf.Max(0,a*a-axial*axial));
  posed[knee]=p+axis*axial+new Vector2(axis.y,-axis.x)*sideStep;posed[j]=p+axis*d;
  // Stop a deeply bent knee from leaving the mouth of a long coat.
  // Project both links back onto their circles, so neither segment stretches.
  if(cover>.3f && travel>0){
   Vector2 rest=posed[1]+Rotate(bind[knee]-bind[1],unit[1]);
   float extent=Mathf.Lerp(.106f,.027f,cover);
   float goalX=Mathf.Clamp(posed[knee].x,rest.x-extent,rest.x+extent);
   if(Mathf.Abs(goalX-posed[knee].x)>.00001f){
    float tx=Mathf.Clamp(goalX-p.x,-.94f*a,.94f*a);
    Vector2 next=p+new Vector2(tx,Mathf.Sqrt(a*a-tx*tx));
    var shin=posed[j]-next;
    if(shin.sqrMagnitude>.000001f){posed[knee]=next;posed[j]=next+b*shin.normalized;}
   }
  }
  for(int k=knee;k<=j;k++){
   float theta=Vector2.SignedAngle(bind[k]-bind[k-1],posed[k]-posed[k-1])*Mathf.Deg2Rad;
   angles[k]=theta;unit[k]=new Vector2(Mathf.Cos(theta),Mathf.Sin(theta));
  }
 }
 float Articulate(Joint b,float time,int j){
  switch(b.kind){
   case 22:return -9*faceLift+3*Sin(time*3);
   case 23:return 0;
   case 24:return 10*jawOpen;
   case 25:return 8*Sin(time*1.83f)+4*Sin(time*4.2f);
   case 26:return -6*faceLift-3*jawOpen;
   case 27:return -4*jawOpen-6*faceLift;
   case 28:return 15*jawOpen+2*Sin(time*7.8f);
  }
  int finger=b.kind-30;
  if(finger<0)return 0;
  float curl=Mathf.Clamp01(grip+Sin(time*4-finger*.45f)*.075f);
  if(clip>=0&&focus>=2)curl=.47f-.42f*Mathf.Cos(time*2.64f-finger*.16f);
  if(clip>=0&&focus>=2){
   float manual=0;for(int k=0;k<5;k++)manual=Mathf.Max(manual,fingerBends[k]);
   curl=Mathf.Lerp(curl,fingerBends[finger],manual);
  }
  if(finger==1&&reachMotion>.38f&&focus==0)curl*=.14f;
  return (finger==0?-16:13+finger*1.8f)*curl*(string.IsNullOrEmpty(rig.design)?1f:.42f);
 }
 void CheckLinks(){
  for(int j=0;j<bind.Length;j++){
   int parent=rig.bones[j].parent;if(parent<0)continue;
   float error=Mathf.Abs(Vector2.Distance(bind[j],bind[parent])-Vector2.Distance(posed[j],posed[parent]));
   boneError=Mathf.Max(boneError,error);
  }
  for(int i=0;i<owner.Length;i++){
   int j=owner[i],start=i*4;
   Vector2 v=corners[start]-corners[start+2];
   edgeError=Mathf.Max(edgeError,Mathf.Abs(v.magnitude-Rotate(v,unit[j]).magnitude));
   testedParts++;
  }
 }
 void RigBody(float x,float y,float h,bool flip){
  SolvePose();
  if(paintingPlayer&&story&&journey.armor&&!path.Climbing&&PlayerPose()!=19){
   float facing=flip?-1:1;
   FitMantle(x,y,h,facing);
   Streamers(mantlePin,facing);
  }
  int slot=focus==1?headSlot:focus==2?palmSlot:otherSlot;
  bool zoom=clip>=0&&focus>0&&slot>=0;
  if(zoom)h=!string.IsNullOrEmpty(rig.design)?(focus==1?2310:2280):(focus==1?1910:3020);
  float sx=flip?-h:h;
  Vector2 centre=zoom?posed[slot]:Vector2.zero;
  if(zoom){x=1060;y=516;}
  Vector2 World(Vector2 pt)=>new Vector2(x+(pt.x-centre.x)*sx,y+(pt.y-centre.y)*h);
  bool spread=separate&&clip>=0&&!zoom;
  for(int i=0;i<owner.Length;i++){
   int j=owner[i];var b=rig.bones[j];Vector2 pivot=posed[j];
   if(spread){
    int parent=j;
    while(parent>=rig.baseCount)parent=rig.bones[parent].parent;
    var middle=(bind[parent]+bind[Mathf.Max(0,rig.bones[parent].parent)])*.5f;
    pivot+=new Vector2(middle.x*.52f,(middle.y+.5f)*.34f);
   }
   for(int k=i*4;k<i*4+4;k++){
    verts[k]=b.kind==23&&!blink?new Vector2(-500,-500):World(pivot+Rotate(corners[k]-bind[j],unit[j]));
   }
  }
  mesh.vertices=verts;
  skin.SetColor("_Color",paintingPlayer?TravelerTint():impact>0&&clip<0?new Color(1,.73f,.5f):new Color(1,1,1,veil>0&&clip<0?.42f:1));
  skin.SetVector("_Window",zoom?new Vector4(640,245,1490,824):new Vector4(-100,-100,2040,1200));
  float scale=Mathf.Min(Screen.width/1920f,Screen.height/1080f),ox=(Screen.width/scale-1920)/2,oy=(Screen.height/scale-1080)/2;
  GL.PushMatrix();GL.LoadPixelMatrix(-ox,1920+ox,1080+oy,-oy);skin.SetPass(0);
  Graphics.DrawMeshNow(mesh,worldView);GL.PopMatrix();
  if(!bonesOn||spread)return;
  for(int j=0;j<posed.Length;j++){
   int pr=rig.bones[j].parent;if(pr<0||(!zoom&&j>=rig.baseCount))continue;
   Vector2 a=World(posed[pr]),b=World(posed[j]);
   if(zoom&&(Mathf.Min(a.x,b.x)<643||Mathf.Max(a.x,b.x)>1487||Mathf.Min(a.y,b.y)<248||Mathf.Max(a.y,b.y)>820))continue;
   Line(a.x,a.y,b.x,b.y,zoom?4:6,ink);Line(a.x,a.y,b.x,b.y,2,jade);Gem(b.x,b.y,zoom?3:5,gold);
  }
 }
 void PartControls(){
  if(Btn(642,853,147,51,T("بدن"),focus==0&&!separate)){focus=0;separate=false;}
  if(headSlot>=0&&Btn(798,853,148,51,T("صورت"),focus==1)){focus=1;separate=false;}
  if(palmSlot>=0&&Btn(954,853,153,51,T("دست اول"),focus==2)){focus=2;separate=false;}
  if(otherSlot>=0&&Btn(1115,853,153,51,T("دست دوم"),focus==3)){focus=3;separate=false;}
  if(Btn(1276,853,207,51,T("جداسازی قطعات"),separate)){focus=0;separate=!separate;}
  if(focus==1)Text("B   "+T("پلک")+"       M   "+T("فک")+"       N   "+T("ابرو"),650,974,820,22,gold);
  if(focus>=2)Text("1   2   3   4   5       "+T("کنترل جداگانهٔ انگشت‌ها"),650,974,820,22,gold);
  Text(actor.number+"     /     "+owner.Length+"   "+T("قطعه")+"       ·       "+rig.bones.Length+"   "+T("گره"),650,927,820,23,jade);
 }
}

