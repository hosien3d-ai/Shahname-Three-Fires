using UnityEngine;

public sealed partial class Bridge {
 // Root at the shoulder clasp. Six pinned links simulate the two cloth streamers.
 const int Links=6;
 const float SegmentLength=14f;
 readonly Vector2[,] stream=new Vector2[2,Links+1];
 readonly Vector2[,] previous=new Vector2[2,Links+1];
 Vector2 clasp;
 float fabricTime=-1;
 Vector2 mantlePin,mantleCenter;
 float mantleAngle,mantleFacing;
 void FitMantle(float x,float y,float h,float facing){
  // Capture the active traveller's anchors before swapping back to the host.
  Vector2 map=new Vector2(facing*h,h);
  var torso=posed[2]-posed[0];
  mantleAngle=facing*Vector2.SignedAngle(new Vector2(0,-1),torso);
  mantlePin=new Vector2(x,y)+Vector2.Scale(posed[13]+new Vector2(-.009f,.033f),map);
  mantleCenter=new Vector2(x,y)+Vector2.Scale(Vector2.Lerp(posed[0],posed[2],.51f),map);
 }
 void UpdateMantle(Vector2 rootPoint,float facing){
  if(fabricTime==clock&&mantleFacing==facing&&Vector2.Distance(rootPoint,clasp)<.01f)return;
  bool reset=mantleFacing!=facing||fabricTime<0||clock<fabricTime||clock-fabricTime>.1f||Vector2.Distance(rootPoint,clasp)>90;
  float dt=Mathf.Clamp(clock-fabricTime,.001f,.05f);
  fabricTime=clock;clasp=rootPoint;mantleFacing=facing;
  for(int row=0;row<2;row++){
   Vector2 pin=rootPoint+new Vector2(0,row*9);
   stream[row,0]=pin;
   for(int i=1;i<=Links;i++){
    if(reset){
     previous[row,i]=stream[row,i]=pin+new Vector2(-facing*6,12)*i;
     continue;
    }
    var now=stream[row,i];
    var velocity=(now-previous[row,i])*.91f;
    float wind=-facing*(265+120*Mathf.Sin(3.2f*clock+.7f*i+row));
    stream[row,i]=now+velocity+new Vector2(wind,650)*dt*dt;
    previous[row,i]=now;
   }
   for(int pass=0;pass<6;pass++){
    for(int i=1;i<=Links;i++){
     var edge=stream[row,i]-stream[row,i-1];
     var correction=edge.normalized*(edge.magnitude-SegmentLength);
     if(i>1)stream[row,i-1]+=correction*.5f;
     stream[row,i]-=correction*(i>1?.5f:1f);
     stream[row,i].y=Mathf.Min(floor-4,stream[row,i].y);
    }
   }
  }
 }
 void Streamers(Vector2 shoulder,float facing){
  UpdateMantle(shoulder,facing);
  for(int row=0;row<2;row++){
   for(int i=1;i<=Links;i++){
    var start=stream[row,i-1];var end=stream[row,i];
    Line(start.x,start.y,end.x,end.y,12-i*.8f,row==0?new Color32(113,28,21,255):new Color32(31,83,91,255));
    Line(start.x,start.y,end.x,end.y,1.3f,gold);
   }
   var tip=stream[row,Links];Gem(tip.x,tip.y,5,gold);
  }
 }
 void Mantle(float x,float y,float h,int pose){
  float facing=FacingLeft?-1:1;
  float tilt=hasPilgrim?mantleAngle*facing:pose<5?12:pose==8?16:pose==15?-17:0;
  if(!hasPilgrim)Streamers(new Vector2(x-facing*24,y-h*.78f),facing);
  var mat=GUI.matrix;
  Vector2 center=hasPilgrim?mantleCenter:new Vector2(x,y-h*.65f);
  GUI.matrix=mat*Matrix4x4.TRS(center,Quaternion.Euler(0,0,facing*tilt),new Vector3(facing,1,1));
  GUI.DrawTexture(hasPilgrim?new Rect(-38,-41,76,82):new Rect(-47,-51,94,102),Load("coat"),ScaleMode.ScaleToFit,true);
  GUI.matrix=mat;
 }
}
