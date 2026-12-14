using System;
using System.IO;
using UnityEngine;
public sealed partial class Bridge {
 // Keep the two meshes resident. Swap only the active drawing context for the traveller's pass.
 sealed class CastBuffer {
  public Skeleton actor;
  public Texture2D texture; public Mesh body;
  public Vector3[] vertices;public Vector2[] rest,current,dir,corner;
  public float[] angle;public int[] indices;
  public int eye,first,second;
  public void Save(Bridge b){
   actor=b.rig;texture=b.cutAtlas;body=b.mesh;vertices=b.verts;rest=b.bind;current=b.posed;dir=b.unit;
   angle=b.angles;corner=b.corners;indices=b.owner;eye=b.headSlot;first=b.palmSlot;second=b.otherSlot;
  }
  public void Activate(Bridge b){
   b.rig=actor;b.cutAtlas=texture;b.mesh=body;b.verts=vertices;b.bind=rest;b.posed=current;b.unit=dir;
   b.angles=angle;b.corners=corner;b.owner=indices;b.headSlot=eye;b.palmSlot=first;b.otherSlot=second;
   b.skin.mainTexture=texture;
  }
 }
 CastBuffer playerBuffer,foeBuffer=new CastBuffer();
 Vector2 heroAttachment;
 bool paintingPlayer,hasPilgrim;
 static string PilgrimTag(string pick){
  return pick.Length==1&&pick[0]>='A'&&pick[0]<='J'?"000-"+pick:"Classic";
 }
 void PreparePilgrim(string fromMenu=null){
  string tag=PilgrimTag(fromMenu??Arg("-pilgrim",""));
  bool classic=tag=="Classic";
  string path=Path.Combine(root,"Masters",tag+".json");
  if(!File.Exists(path)||!File.Exists(Path.ChangeExtension(path,".bytes")))return;
  foeBuffer.Save(this);
  try{
   rig=JsonUtility.FromJson<Skeleton>(File.ReadAllText(path));int count=rig.bones.Length;
   bind=new Vector2[count];posed=new Vector2[count];unit=new Vector2[count];angles=new float[count];
   for(int j=0;j<count;j++){var b=rig.bones[j];bind[j]=new Vector2((b.x-.5f)*rig.ratio,b.y-1);}
   cutAtlas=null;mesh=new Mesh();mesh.MarkDynamic();ReadPieces();
   if(playerBuffer!=null){Destroy(playerBuffer.texture);Destroy(playerBuffer.body);}
   playerBuffer=new CastBuffer();playerBuffer.Save(this);
   this.path.ClassicTraveler=classic;hasPilgrim=true;Debug.Log(classic?"TRAVELER CLASSIC":"TRAVELER MASTER");
  }finally{foeBuffer.Activate(this);}
 }
 bool OpenChoice(string raw){
  string value=raw.Trim().ToUpperInvariant();
  for(int digit=0;digit<10;digit++)value=value.Replace((char)(0x6F0+digit),(char)('0'+digit)).Replace((char)(0x660+digit),(char)('0'+digit));
  string[] parts=value.Split('-');
  if(parts.Length>2||!int.TryParse(parts[0],out int id)||id<0||id>data.actors.Length)return false;
  string letter=parts.Length==2?parts[1]:"A";
  if(letter.Length!=1||letter[0]<'A'||letter[0]>'J')return false;
  string pilgrim=parts.Length==1?"":letter;
  string tag=id==0?PilgrimTag(pilgrim):id.ToString("D3")+"-"+letter;
  if((id==0||parts.Length==2)&&(!File.Exists(Path.Combine(root,"Masters",tag+".json"))||!File.Exists(Path.Combine(root,"Masters",tag+".bytes"))))return false;
  if(id==0){
   PreparePilgrim(pilgrim);demo=true;ResetActor(40);inspectRig=false;clip=-1;
  }else{
   if(!sheets.ContainsKey(data.actors[id-1].sheet))return false;
   ResetActor(id-1);
   if(parts.Length==2){
    int selected=Array.FindIndex(designs,z=>Path.GetFileNameWithoutExtension(z)==tag);
    if(selected<0)return false;
    if(choice!=selected)ApplyDesign(selected);
    clip=0;inspectRig=playlist=true;bonesOn=false;
   }
  }
  tour=walkthrough=false;menu=false;return true;
 }
 void DrawPilgrim(float x,float y,float height){
  int priorClip=clip,savedView=focus;float priorTime=clipClock,priorX=oldBX;
  bool prevSpread=separate;
  foeBuffer.Save(this);playerBuffer.Activate(this);paintingPlayer=true;
  try{
   focus=0;separate=false;
   float speed=Mathf.Clamp(1.14f-rig.ratio*.21f+actor.level*.003f+rig.span*.27f-rig.sink*.18f,.7f,1.35f);
   float poseSeconds=clock;clip=0;
   if(path.Climbing){clip=0;poseSeconds=0;}
   else if(failed){clip=7;poseSeconds=1.28f;}
   else if(hitTime>0){clip=5;poseSeconds=.4f;}
   else if(dodge>0){clip=6;poseSeconds=2.24f*Mathf.Clamp01(1-dodge/.36f);}
   else if(cast>0){clip=burst>0?12:10;poseSeconds=2.16f*Mathf.Clamp01(1-cast/.56f);}
   else if(guard>0){clip=11;poseSeconds=1.1f;}
   else if(py>0){clip=6;poseSeconds=Mathf.Lerp(1.87f,.29f,Mathf.Clamp01(.5f+vy/1300));}
   else if(DoorStep||Mathf.Abs(prevPos-px)>.1f){clip=2;poseSeconds=walk*.32f;}
   clipClock=poseSeconds/speed;RigBody(x,y,height,FacingLeft);
   var hand=Vector2.Lerp(posed[7],posed[8],.77f);
   heroAttachment=new Vector2(x+hand.x*(FacingLeft?-height:height),y+hand.y*height);
  }finally{
   paintingPlayer=false;foeBuffer.Activate(this);clip=priorClip;clipClock=priorTime;
   oldBX=priorX;focus=savedView;separate=prevSpread;
  }
 }
}
