using UnityEngine;

public sealed partial class Bridge {
 // Grip coordinates measured in the visible bounds of each traveler animation cel.
 static readonly Vector2[] Grips = {
  new Vector2(.88f,.38f),new Vector2(.73f,.48f),new Vector2(.95f,.33f),new Vector2(.82f,.28f),new Vector2(.67f,.46f),
  new Vector2(.42f,.56f),new Vector2(.91f,.31f),new Vector2(.94f,.25f),new Vector2(.97f,.15f),new Vector2(.90f,.33f),
  new Vector2(.54f,.56f),new Vector2(.7f,.68f),new Vector2(.90f,.36f),new Vector2(.92f,.33f),new Vector2(.88f,.76f),
  new Vector2(.90f,.39f),new Vector2(.91f,.49f),new Vector2(.76f,.76f),new Vector2(.92f,.87f),new Vector2(.79f,.84f)
 };
 static readonly float[] Reach={264,240,395,267,660};
 static readonly int[] Damage={17,25,16,22,12};
 static readonly float[] Recovery={.52f,.82f,.58f,.72f,.45f};
 bool armory;
 int Family => Mathf.Max(equip,0)/10;
 Texture2D WeaponTexture()=>Load("arm"+(equip+1).ToString("D2"));
 void HeldWeapon(int pose,float x,float y,float h){
  Texture2D tex=WeaponTexture();if(tex==null)return;
  var c=sheets["traveler"].cells[pose]; float bodyW=h*c.w/c.h, dir=bx<px?-1:1;
  Vector2 pivot=hasPilgrim?heroAttachment:new Vector2(x+dir*(Grips[pose].x-.5f)*bodyW,y-h*(1-Grips[pose].y));
  float length=Family==2?224:Family==4?132:149,width=length*tex.width/tex.height;
  float angle=guard>0?-23:cast>0?Mathf.Lerp(-48,108,Mathf.Clamp01(1-cast/.48f)):17+Mathf.Sin(walk)*5;
  if(cast>0&&mode==0){
   float t=Mathf.Clamp01(1-cast/.48f);
   switch(Family){
    case 1: angle=Mathf.Lerp(-70,118,t*t);break;
    case 2: angle=Mathf.Lerp(48,88,Mathf.Sin(t*Mathf.PI));break;
    case 3: angle=Mathf.Lerp(-85,138,Mathf.SmoothStep(0,1,t));break;
    case 4: angle=16+48*Mathf.Sin(t*Mathf.PI);break;
   }
  }
  var mat=GUI.matrix;GUI.matrix=mat*Matrix4x4.TRS(new Vector3(pivot.x,pivot.y,0),Quaternion.Euler(0,0,angle*dir),Vector3.one);
  GUI.DrawTexture(new Rect(-width*.5f,-length*.82f,width,length),tex);GUI.matrix=mat;
 }
 void GearIcon(float x,float y,float h){
  if(!armory){Sprite("relic"+(equip/25),equip%25,x,y,h,false,Color.white);return;}
  GUI.DrawTexture(new Rect(x-h/2,y-h,h,h),WeaponTexture(),ScaleMode.ScaleToFit,true);
 }
}


