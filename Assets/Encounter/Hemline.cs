using System;
using UnityEngine;
public sealed partial class Bridge {
 // Recover the lower edge of a tunic from the first persistent opening
 // between the trousers. A knee locator alone cannot locate a woven border.
 // A shin can inherit part of the far boot at the dividing line of
 // the source painting. Its reflected padding then travels into empty
 // space. Keep the connected skin and its own short seam allowance.
 void TrimCuffs(int[,] p,byte[] pixels,int W,int h,int first){
  foreach(int joint in new int[]{11,19,12,20}){
   int k=-1;
   for(int i=first;i<p.GetLength(0);i++)if(p[i,0]==joint)k=i;
   if(k<first)continue;
   int w=p[k,3],rows=p[k,4],u=p[k,5],v=p[k,6];
   int size=rows*w,largest=0,best=0;
   var mark=new int[size];var queue=new int[size];
   for(int s=0;s<size;s++){
    if(mark[s]!=0||pixels[Pixel(u+s%w,v+s/w,W)+3]<48)continue;
    int tail=1;queue[0]=s;mark[s]=s+1;
    for(int q=0;q<tail;q++){
     int idx=queue[q],x=idx%w,y=idx/w;
     for(int yy=Math.Max(0,y-1);yy<=Math.Min(y+1,rows-1);yy++)
      for(int xx=Math.Max(0,x-1);xx<=Math.Min(x+1,w-1);xx++){
       int z=yy*w+xx;
       if(mark[z]!=0||pixels[Pixel(u+xx,v+yy,W)+3]<48)continue;
       mark[z]=s+1;queue[tail++]=z;
      }
    }
    if(tail>largest){largest=tail;best=s+1;}
   }
   if(largest<32)continue;
   int low=rows,high=-1;
   int[] left=new int[rows],right=new int[rows];
   for(int y=0;y<rows;y++){
    int l=w,r=-1;
    for(int x=0;x<w;x++){
     int m=mark[y*w+x];
     if(m==best){l=Math.Min(l,x);r=x;}
     else if(m!=0)pixels[Pixel(u+x,v+y,W)+3]=0;
    }
    if(r>=0){low=Math.Min(low,y);high=y;}
    left[y]=l;right[y]=r;
   }
   int allow=Mathf.RoundToInt(h*.012f);
   for(int i=first;i<k;i++)if(p[i,0]==joint){
    int dx=p[i,1]-p[k,1],dy=p[i,2]-p[k,2];
    for(int y=0;y<p[i,4];y++){
     int r=Mathf.Clamp(y+dy,low,high);
     int l=left[r]-dx-allow,b=right[r]-dx+allow;
     bool far=Math.Abs(r-y-dy)>allow;
     for(int x=0;x<p[i,3];x++){
      if(far||x<l||x>b)pixels[Pixel(p[i,5]+x,p[i,6]+y,W)+3]=0;
     }
    }
   }
  }
 }
 static bool Lower(int j){return j==10||j==11||j==18||j==19;}
 static int SplitLine(byte[] rgba,int[,] pieces,int w,int h,int W,int begin,int[] core){
  int cell=4,columns=(w+cell-1)/cell,rows=(h+cell-1)/cell;
  var filled=new byte[columns*rows];
  for(int j=1;j<=20;j++){
   if(j!=1&&!Lower(j)&&j!=12&&j!=20)continue;
   int k=core[j];if(k<begin)continue;
   int x=pieces[k,1],y=pieces[k,2],a=pieces[k,3],b=pieces[k,4],u=pieces[k,5],v=pieces[k,6];
   for(int sy=Math.Max(0,(int)(.57f*h)-y);sy<b && sy+y<h;sy+=cell){
    int row=(sy+y)/cell*columns;
    for(int sx=Math.Max(0,-x);sx<a && sx+x<w;sx+=cell){
     if(rgba[Pixel(u+sx,v+sy,W)+3]>150)filled[row+(x+sx)/cell]=1;
    }
   }
  }
  int streak=0;
  for(int y=(int)(rows*.58f);y<(int)(rows*.925f);y++){
   int left=-1,right=-1,empty=0;bool opened=false;
   for(int x=0;x<columns;x++)if(filled[y*columns+x]!=0){
    if(left<0)left=x;
    if(empty>=3&&right-left>=7&&right<columns*.72f&&x>columns*.235f){
     int area=0;
     for(int b=x;b<Math.Min(columns,x+22);b++)area+=filled[y*columns+b];
     if(area>6)opened=true;
    }
    right=x;empty=0;
   }else if(left>=0)empty++;
   if(!opened){streak=0;continue;}
   if(++streak>=4)return (y-3)*cell;
  }
  return (int)(h*.92f);
 }
 // Fill the rear of a slit with the actor's own texels. The lining
 // follows the tunic. Legs and boots retain independent hard pivots.
 void BackHem(int[,] pieces,int[] core,byte[] pixels,int w,int h,int width,int v,int hem,int[,] result,int row){
  int from=(int)(.46f*h),to=Math.Min(h-1,hem+(int)(.052f*h));
  result[row,0]=1;result[row,1]=0;result[row,2]=from;
  result[row,3]=w;result[row,4]=to-from;result[row,5]=4;result[row,6]=v;
  for(int j=1;j<=19;j++){
   if(j!=1&&!Lower(j))continue;
   int k=core[j];if(k==0)continue;
   int x=pieces[k,1],y=pieces[k,2],a=pieces[k,3],b=pieces[k,4];
   for(int sy=Math.Max(0,from-y);sy<Math.Min(b,to-y);sy++){
    int src=Pixel(pieces[k,5],pieces[k,6]+sy,width);
    int dst=Pixel(x+4,v+y+sy-from,width);
    int length=Math.Min(a,w-x);
    float shadow=1-.46f*Ease(0,.026f*h,sy+y-hem);
    for(int sx=Math.Max(0,-x);sx<length;sx++){
     int p=src+sx*4,d=dst+sx*4;
     if(pixels[p+3]<32||pixels[p+3]<=pixels[d+3])continue;
     pixels[d]=(byte)(pixels[p]*shadow);pixels[d+1]=(byte)(pixels[p+1]*shadow);
     pixels[d+2]=(byte)(pixels[p+2]*shadow);pixels[d+3]=pixels[p+3];
    }
   }
  }
  // Continue the shadow only where attached to the hem. A boot visible
  // through a slit must never acquire a second stationary copy.
  for(int x=0;x<w;x++){
   int q=Pixel(x+4,v+hem-from-1,width);
   int depth=to-hem;
   for(int y=1;y<=depth;y++){
    int p=q+y*width*4;
    if(pixels[p-width*4+3]<60)pixels[p+3]=0;
    else pixels[p+3]=(byte)(pixels[p+3]*(1-Ease(.5f,1,(float)y/depth)));
   }
  }
 }
 int[,] DrapeBorder(int[,] pieces,byte[] pixels,int w,int h,int width,int begin,int lining){
  int count=pieces.GetLength(0);
  int[] core=new int[21];
  for(int i=begin;i<count;i++){
   int joint=pieces[i,0];
   if(joint<21)core[joint]=i;
  }
  int hem=SplitLine(pixels,pieces,w,h,width,begin,core);
  if(hem<.604f*h)return pieces;
  // A floor-length gown has no original calf pixels above the boots.
  if(core[11]==0&&core[19]==0)return pieces;
  if(rig.design=="041-A")hem=Mathf.RoundToInt(h*.718f);
  if(rig.design=="003-B")hem=Mathf.RoundToInt(h*.747f);
  rig.drape=Mathf.Max(rig.drape,Mathf.Lerp(.29f,.92f,Mathf.InverseLerp(.6f*h,.925f*h,hem)));
  if(rig.contact!=null)foreach(var pt in rig.contact)
   if(Lower(pt.joint)&&(pt.y+1)*h<hem)pt.joint=1;
  int split=0;
  for(int i=begin;i<count;i++)if(Lower(pieces[i,0])&&pieces[i,2]<hem&&pieces[i,2]+pieces[i,4]>hem)split++;
  int extra=w+8<width?1:0;
  var result=new int[count+split+extra,7];
  int row=begin;
  if(extra!=0)BackHem(pieces,core,pixels,w,h,width,lining,hem,result,row++);
  for(int i=begin;i<count;i++){
   int joint=pieces[i,0],y=pieces[i,2],n=pieces[i,4];
   if((joint==1||Lower(joint))&&i<core[joint]){
    // Do not let reflected seam allowance from the ankle or tunic
    // hang outside the garment when the knee advances.
    for(int sy=Math.Max(0,(int)(.55f*h)-y);sy<n;sy++){
     if(joint==1&&sy+y>=hem-7||Lower(joint)&&Mathf.Abs(sy+y-hem)<55)
      for(int sx=0;sx<pieces[i,3];sx++)pixels[Pixel(pieces[i,5]+sx,pieces[i,6]+sy,width)+3]=0;
    }
   }
   for(int q=0;q<7;q++)result[row,q]=pieces[i,q];
   if(Lower(joint)&&y<hem){
    result[row,0]=1;
    if(y+n>hem){
     result[row,4]=hem-y;
     row++;
     for(int q=0;q<7;q++)result[row,q]=pieces[i,q];
     result[row,2]=hem;result[row,4]=n-(hem-y);result[row,6]+=hem-y;
    }
   }
   row++;
  }
  return result;
 }
}
