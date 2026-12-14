using UnityEngine;
public sealed partial class Bridge {
 float lockX,sourceX,entryX;
 int lastPulse=-1;
 float frost,echo,drift;
 void SignatureStart(){
  int rank=phaseNo+1;PersonalArt();
  switch(actor.number){
   case 8:echo=rank*.42f;break;
   case 10:foeWard=1;drift=-rank*.16f;break;
   case 30:echo=phase.active;lockX=Mathf.Lerp(lockX,1920-lockX,.12f*phaseNo);break;
   case 41:frost=rank*.73f;break;
   case 42:if(posture==1&&guard<=0)posture=0;break;
   case 43:if(py<=0&&guard<=0&&dodge<=0)vy=220+rank*88;break;
   case 54:echo=phase.wind;break;
   case 60:drift=.25f*rank;break;
   case 79:if(py<1&&Mathf.Abs(px-bx)<225)stepCooldown=Mathf.Max(stepCooldown,.11f*rank);break;
   case 80:drift=rank*.17f;break;
   case 82:echo=.75f;break;
   case 89:frost=.74f;drift=-.15f*rank;break;
   case 92:foeWard=1;break;
   case 300:if(phaseNo>0)echo=.68f*phaseNo;break;
  }
 }
 void SignatureTick(float dt,ref float dir){
  if(echo>0)echo-=dt;veil-=dt;
  if(frost>0){
   frost-=dt;
   if(py<=0&&Mathf.Abs(px-lockX)<260)dir*=.58f;
  }
  if(Mathf.Abs(drift)>0){
   if(py<=0&&guard<=0&&dodge<=0)px=Mathf.Clamp(px+Mathf.Sign(bx-px)*drift*dt*365,90,1830);
   drift=Mathf.MoveTowards(drift,0,dt);
  }
 }
 void SignatureField(){
  if(frost>0){
   var ice=new Color(.61f,.93f,1,.62f);Box(lockX-260,floor-7,520,8,ice);
   for(int i=0;i<13;i++)Gem(lockX-240+i*40,floor-14-6*Sin(clock*6+i),9,ice);
  }
  if(echo>0){
   float ghost=actor.number==8?bx+Mathf.Sign(px-bx)*147:Mathf.Clamp(2*lockX-sourceX,160,1760);
   Sprite(actor.sheet,rig.cell,ghost,floor,Mathf.Min(285,443/rig.ratio),ghost>px,new Color(.49f,.87f,1,.38f));
  }
  if(drift!=0)for(int j=0;j<13;j++){
   float x=Mathf.Lerp(px,bx,Mathf.Repeat(clock*Mathf.Sign(drift)+j/13f,1));
   Gem(x,floor-80+31*Sin(clock*5+j),8,jade);
  }
 }
 float PulseTime(int i,float t){
  float duration=.74f/phase.active;
  t=t-delay*t*(1-t)*2.8f;
  return (t-(1-duration)*i/(phase.sequence.Length-1))/duration;
 }
 Vector2 PathPoint(char code,float t,int i){
  float side=Mathf.Sign(lockX-sourceX),to=lockX,from=sourceX;
  float u=t*Mathf.PI,w=Sin(u),v=Sin(u*2),dir=i%2==0?1:-1;
  float x=Mathf.Lerp(from,to+side*142,t),y=80;
  switch(code){
   case 'a':y=42+20*Sin(4*u);break;
   case 'b':x=to+dir*148*(1-t);y=550-505*t*t;break;
   case 'c':x=to+dir*(340-440*t);y=62;break;
   case 'd':x=Mathf.Lerp(to+side*285,from,1-t);y=78+126*w;break;
   case 'e':x=to+dir*270*Mathf.Cos(2*u)*(1-t);y=137+93*v;break;
   case 'f':x=to+dir*180*v;y=44+160*w;break;
   case 'g':x=to;y=20+297*w;break;
   case 'h':x=to+dir*225*(1-2*t);y=265-230*w;break;
   case 'i':y=52+293*w;break;
   case 'j':x=Mathf.Lerp(from,to+side*220,Smooth(t));y=113;break;
   case 'k':x=to+dir*195*Mathf.Cos(2*u);y=170+120*v;break;
   case 'l':x=to+dir*(266-532*t);y=dir>0?340-310*t:30+310*t;break;
   case 'm':x=to+dir*47*Sin(4*u);y=25+380*t*t;break;
   case 'n':x=Mathf.Lerp(from,to+side*134,t*t);y=76+50*Sin(u*5);break;
   case 'o':x+=dir*96*Sin(4*u);y=116+78*v;break;
   case 'p':x=to+dir*(t-.33f)*390;y=30+72*Mathf.Abs(Sin(3*u));break;
   case 'q':x=to+dir*382*(1-t)*(1-t);y=410-353*Smooth(t);break;
   case 'r':y=175-146*w;break;
   case 's':x+=dir*65*v;y=128+93*dir*Sin(u*3);break;
   case 't':x=to+dir*87*v;y=493-455*t;break;
   case 'u':x=Mathf.Lerp(from,to+side*110,w);y=142+102*v;break;
   case 'v':x=to+dir*150*t;y=64+264*w;break;
   case 'w':y=245-199*t;break;
   case 'x':y=48+204*Mathf.Abs(Sin(2*u));break;
   case 'y':x=Mathf.Lerp(2*to-from,to-side*160,t);y=156;break;
   case 'z':x=to+dir*375*(1-t)*Mathf.Cos(3*u);y=104+78*Sin(3*u);break;
  }
  // Sample the attacker's actual authored reach curve in both telegraph, contact and rendering.
  // Phase two reverses lead, and the final phase follows the follow-through into the next pulse.
  string score=phrases[actor.number];
  if(score!=null){
   int beats=score.Length/5;
   int hand=(i+phaseNo)%2;
   float f=(beats-1)*(phaseNo==1?1-t:t);
   int a=Mathf.Clamp((int)f,0,beats-2);
   float ease=Smooth(f-a);
   float ReadBeat(int channel){
    int slot=a*5+channel;
    return Mathf.Lerp(score[slot]-'5',score[slot+5]-'5',ease);
   }
   float stretch=ReadBeat(hand),rise=ReadBeat(3)-ReadBeat(4);
   float weight=w*(1+.18f*phaseNo);
   x+=side*weight*(stretch*8+ReadBeat(1-hand)*3);
   y+=weight*(rise*3+ReadBeat(2)*2.5f);
  }
  return new Vector2(x,floor-Mathf.Max(22,y+arcBias*w));
 }
 float PulseRadius(char c)=>"jpmvg".Contains(c.ToString())?51:33;
 bool InPulse(int i,float t){
  float u=PulseTime(i,t);if(u<0||u>1)return false;
  char c=phase.sequence[i];var point=PathPoint(c,u,i);
  float r=PulseRadius(c);
  return Mathf.Abs(px-point.x)<r+38&&point.y>=floor-py-206-r&&point.y<=floor-py+r;
 }
 void PulseImpact(int i){
  char code=phase.sequence[i];
  float side=Mathf.Sign(bx-px);
  if(i==phase.sequence.Length-1){
   switch(actor.number){
    case 8:state.foe=Mathf.Min(actor.hp,state.foe+3*(1+phaseNo));break;
    case 10:if(py<=0)vy=356;break;
    case 30:state.energy=state.energy*84/100;break;
    case 41:bindTime=1.2f+.25f*phaseNo;break;
    case 42:guardLock=.72f;break;
    case 43:vy=590;break;
    case 54:state.ward=Mathf.Max(0,state.ward-10);break;
    case 60:scorchTime=2;break;
    case 79:px=Mathf.Clamp(px-side*160,90,1830);break;
    case 80:bindTime=.74f;drift=.65f;break;
    case 82:bx=Mathf.Clamp(2*px-bx,190,1730);break;
    case 89:state.energy=Mathf.Max(0,state.energy-15);break;
    case 92:foeWard=1;break;
    case 300:stepCooldown=.95f;break;
   }
  }
  if("ezus".IndexOf(code)>=0)px=Mathf.Clamp(px+side*(45+phaseNo*17),90,1830);
  if("jap".IndexOf(code)>=0)px=Mathf.Clamp(px-side*66,90,1830);
  if("gbt".IndexOf(code)>=0)bindTime=Mathf.Max(bindTime,.54f);
  if("niw".IndexOf(code)>=0)scorchTime=Mathf.Max(scorchTime,1.05f);
  if("xyr".IndexOf(code)>=0)state.energy=Mathf.Max(0,state.energy-7);
  if("klv".IndexOf(code)>=0)foeWard=1;
  if("odf".IndexOf(code)>=0)stepCooldown=Mathf.Max(.44f,stepCooldown);
  if("chmq".IndexOf(code)>=0&&py<5)vy=352;
 }
 void PaintSequence(){
  float t=(enemyTime-phase.wind)/phase.active;
  float prep=Mathf.Clamp01(enemyTime/phase.wind);
  Color fire=phaseNo==0?rust:phaseNo==1?new Color(.47f,.84f,1):new Color(1,.48f,.78f);
  if(actor.number==41)fire=Color.Lerp(Color.cyan,Color.white,phaseNo*.35f);
  if(actor.number==8)fire=Color.Lerp(new Color(.35f,1,.48f),gold,phaseNo*.4f);
  if(t<0){
   Seal(bx+Mathf.Sign(px-bx)*105,floor-225,22+41*prep,fire,phase.sequence[0]-'a');
   Box(lockX-76,floor-6,152,6,fire);
  }
  for(int i=0;i<phase.sequence.Length;i++){
   char c=phase.sequence[i];float u=PulseTime(i,t);
   if(u<0){
    if(i>0&&u<-.52f)continue;
    for(int k=0;k<=20;k++){
     var dot=PathPoint(c,k/20f,i);Gem(dot.x,dot.y,3+prep*2,new Color(fire.r,fire.g,fire.b,.65f));
    }
    continue;
   }
   if(u>1)continue;
   var pos=PathPoint(c,u,i);
   for(int k=1;k<=10;k++){
    var prior=PathPoint(c,Mathf.Max(0,u-k*.021f),i);
    Line(pos.x,pos.y,prior.x,prior.y,19-k*1.6f,new Color(fire.r,fire.g,fire.b,1-k*.09f));pos=prior;
   }
   pos=PathPoint(c,u,i);Seal(pos.x,pos.y,PulseRadius(c),fire,c-'a');
  }
 }
}

