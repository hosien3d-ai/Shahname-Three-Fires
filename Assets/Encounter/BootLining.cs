using System;
using UnityEngine;

public sealed partial class Bridge {
 // Art is authored in bind-pose texels. A long robe often covers every
 // pixel of the shin. Build its reverse layer once, never scaling it in play.
 static int Pixel(int x,int y,int width){return 4*(x+y*width);}
 Vector2 Texel(int joint,int w,int h){
  return new Vector2(rig.bones[joint].x*w,rig.bones[joint].y*h);
 }
 static float Ease(float a,float b,float v){return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,v));}
 void FitLining(byte[] rgba,int[,] parts,int w,int h,int W,int H,int reserved,int lining){
  for(int leg=0;leg<2;leg++){
   int hip=9+8*leg,knee=hip+1,ankle=hip+2,foot=hip+3;
   Vector2 hipPoint=Texel(hip,w,h),kneePoint=Texel(knee,w,h),anklePoint=Texel(ankle,w,h);
   float shin=Vector2.Distance(kneePoint,anklePoint);
   float limit=(Vector2.Distance(hipPoint,kneePoint)+shin)*.108f;
   float radius=Mathf.Clamp(limit,h*.029f,h*.052f);
   float best=float.MaxValue;int sample=-1,top=h;
   Vector2 heel=anklePoint;
   // Find an interior texel of this particular boot, not a bounding-box
   // centre, which can fall in the air between shoes or inside a skirt.
   for(int i=parts.GetLength(0)-1;i>=reserved;i--){
    int ownerIndex=parts[i,0];
    if(ownerIndex!=foot && ownerIndex!=ankle)continue;
    int x=parts[i,1],y=parts[i,2],a=parts[i,3],b=parts[i,4],u=parts[i,5],v=parts[i,6];
    for(int sy=4;sy<b-4;sy+=5)for(int sx=4;sx<a-4;sx+=5){
     int q=Pixel(u+sx,v+sy,W);
     if(rgba[q+3]<216)continue;
     top=Math.Min(top,y+sy);
     if(ownerIndex!=foot||rgba[q-16+3]<170||rgba[q+16+3]<170||rgba[q+4*W*4+3]<170)continue;
     var here=new Vector2(x+sx,y+sy);
     var d=here-anklePoint;
     float cost=d.x*d.x+Mathf.Pow(d.y-.027f*h,2);
     if(cost>=best)continue;
     best=cost;sample=q;heel=here;
    }
   }
   float covered=Ease(.14f,.72f,(top-kneePoint.y)/Mathf.Max(1,shin));
   if(covered>.8f && rig.drape==0){
    // Reflected edge padding on a long skirt copied the area occupied by
    // both boots. Leave the actual hem untouched and clear its ghost shoes.
    bool outer=false;
    for(int j=parts.GetLength(0)-1;j>=reserved;j--){
     if(parts[j,0]!=1 || parts[j,2]+parts[j,4]<h*.86f)continue;
     if(!outer){outer=true;continue;}
     int from=Math.Max(0,(int)(h*.852f)-parts[j,2]);
     for(int yy=from;yy<parts[j,4];yy++)
      for(int xx=0;xx<parts[j,3];xx++)rgba[Pixel(parts[j,5]+xx,parts[j,6]+yy,W)+3]=0;
    }
   }
   rig.drape=Mathf.Max(rig.drape,covered);
   // Stable joints: each segment has its own native rigid rectangle.
   // Their opaque end caps meet at the joint centre at every rotation.
   int tile=W/6;
   for(int piece=0;piece<3;piece++){
    int slot=3*leg+piece;
    Vector2 start=piece==0?hipPoint:piece==1?kneePoint:anklePoint;
    Vector2 end=piece==0?kneePoint:piece==1?anklePoint:heel;
    // Keep an unbroken inner seam right through the knee.
    float width=radius*(piece==0?Mathf.Lerp(.79f,.46f,rig.drape):piece==1?.58f:.44f);
    if(piece==1)width*=1-.32f*covered;
    if(piece==2 && sample<0)width=0;
    int px=Mathf.FloorToInt(Mathf.Min(start.x,end.x)-width-3),py=Mathf.FloorToInt(Mathf.Min(start.y,end.y)-width-3);
    int cw=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(start.x,end.x)+width+3)-px,1,tile-10);
    int ch=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(start.y,end.y)+width+3)-py,1,lining-H-10);
    int u=slot*tile+4,v=H+4;
    parts[slot,0]=knee+piece;parts[slot,1]=px;parts[slot,2]=py;parts[slot,3]=cw;parts[slot,4]=ch;parts[slot,5]=u;parts[slot,6]=v;
    if(width<=0)continue;
    Vector2 axis=end-start;
    float inv=1/Mathf.Max(axis.sqrMagnitude,1);
    // Use this boot's own leather colour, with a folded lining and piping
    // under the visible lip. Keep the brightest reflected edge on one side.
    float R=sample<0?76:rgba[sample],G=sample<0?49:rgba[sample+1],B=sample<0?37:rgba[sample+2];
    for(int j=0;j<ch;j++){
     float dy=py+j-start.y;
     for(int k=0;k<cw;k++){
      float dx=px+k-start.x,t=Mathf.Clamp01((dx*axis.x+dy*axis.y)*inv);
      float side=dx-t*axis.x,down=dy-t*axis.y;
      float radiusHere=width*(piece==1?(.72f+.21f*(1-t)+.13f*Mathf.Sin(5*t)):1-.17f*t);
      float d2=side*side+down*down;
      if(d2>(radiusHere+1)*(radiusHere+1))continue;
      float lateral=side/radiusHere;
      float seam=piece==1?Mathf.Exp(-Mathf.Pow((t-.815f)*119,2))+.6f*Mathf.Exp(-Mathf.Pow((t-.844f)*150,2)):0;
      float glow=.54f+.18f*lateral-.19f*lateral*lateral+.061f*Mathf.Sin(j*.113f+side*.031f)+seam*.44f;
      int q=Pixel(u+k,v+j,W);
      rgba[q]=(byte)Mathf.Min(255,(R*.78f+24)*glow);
      rgba[q+1]=(byte)Mathf.Min(255,(G*.75f+16)*glow);
      rgba[q+2]=(byte)Mathf.Min(255,(B*.72f+13)*glow);
      rgba[q+3]=(byte)(255*Mathf.Clamp01(.5f+(radiusHere-Mathf.Sqrt(d2))*.67f));
     }
    }
   }
  }
 }
}
