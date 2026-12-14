using UnityEngine;
using System;
using System.Text;
public sealed partial class Bridge {
 [Flags] enum Acting { None=0, Dialogue=1, Grief=2, Order=4, Care=8, Look=16, Stand=32, Advance=64, Retreat=128,
   Guard=256, Strike=512, Ritual=1024, Wing=2048, Snake=4096, Leap=8192, Surrender=16384, Ride=32768, Joy=65536 }
 static Acting Intention(string label){
  char[] chars=label.ToCharArray();Array.Reverse(chars);
  var title=new string(chars).Normalize(NormalizationForm.FormKC).Replace(" ","").Replace("‌","");
  bool HasWord(params string[] words){foreach(var word in words)if(title.Contains(word))return true;return false;}
  var a=Acting.None;
  if(HasWord("گفت","سخن","درخواست","پند","اندرز","فریاد","گزارش","پیام","بزم","سرود","نواخت"))a|=Acting.Dialogue;
  if(HasWord("سوگ","ماتم","اندوه","گریه","درد","گور","شیون"))a|=Acting.Grief;
  if(HasWord("فرمان","تاج","سخنرانی","پادشاه","دادگاه","نشان","دستور"))a|=Acting.Order;
  if(HasWord("سپردن","درمان","زخم","هدیه","پرورش","نوازش","گز","بردن","تعامل","چیدن","یاری","پذیر"))a|=Acting.Care;
  if(HasWord("نگاه","دیدن","چرخ","دیدار","سنجش","جست","نظاره"))a|=Acting.Look;
  if(HasWord("آماد","انتظار","درنگ","تنفس","آرام","آسوده"))a|=Acting.Stand;
  if(HasWord("گام","حرکت","پیشروی","رفتن","دویدن","جابهجایی","راهپیمایی"))a|=Acting.Advance;
  if(HasWord("عقب","فرار","گریز","خالی","واکنش","برخورد","رهایی"))a|=Acting.Retreat;
  if(HasWord("دفاع","پناه","حفاظ","سپر","مقاومت"))a|=Acting.Guard;
  if(HasWord("حمله","پیکار","ضربه","یورش","هجوم","رزم","کارزار","کنش","شکستن","نبرد","رویارویی"))a|=Acting.Strike;
  if(HasWord("توان","آیین","نیایش","جادو","افسون","آتش","طلسم","دعا","پیمان"))a|=Acting.Ritual;
  if(HasWord("پرواز","بال","فرود","بلندی"))a|=Acting.Wing;
  if(HasWord("مار","اژدها","پیچیدن"))a|=Acting.Snake;
  if(HasWord("پرش","جهش","خیز","جستن"))a|=Acting.Leap;
  if(HasWord("شکست","بند","افتادن","مرگ","پایان","زانو"))a|=Acting.Surrender;
  if(HasWord("سواری","تاخت","اسب","رخش"))a|=Acting.Ride;
  if(HasWord("جشن","شاد","بزم","پیروزی","خنده"))a|=Acting.Joy;
  return a;
 }
 static float Peak(float t,float onset,float climax,float finish){
  return Smooth((t-onset)/(climax-onset))*Smooth((finish-t)/(finish-climax));
 }
 float roll,handLag,answer,headLead,stance,shoulder,neckDrive,wingBeat,snakeDrive;
 void Direct(Gesture cue,float t,string score,int number,ref float cycle,ref float travel,ref float aim,ref float release,
   ref float recoil,ref float bow,ref float turnHead,ref float reach,ref float action,ref float hop){
  if(!cue.described){cue.acting=(int)Intention(cue.title);cue.described=true;}
  var a=(Acting)cue.acting;
  bool Plays(Acting flag)=>(a&flag)!=0;
  // Alternate a short accent and a sustained accent for the neighbouring
  // beats of the actor's performance. Neutral endpoints keep loop cuts continuous.
  int count=score.Length/5;
  float slot=(number+.5f)/rig.clips.Length;
  float leading=Style(score,0,slot),trailing=Style(score,1,slot);
  float apex=.4f+.19f*slot+.022f*leading;
  float prepare=Peak(t,0,.49f*apex,apex);
  float pressure=Peak(t,apex*.29f,apex,.77f+.12f*slot);
  float trail=Peak(t,apex*.64f,apex+.13f,1);
  float releaseBeat=Peak(t,apex,.8f,1);
  float hand=leading>trailing?1:-1;
  float envelope=Sin(t*Mathf.PI);envelope*=envelope;
  float second=Sin(t*12.56637f+slot*Mathf.PI)*envelope;
  roll=(.5f+.18f*Style(score,4,slot))*pressure-prepare*.46f;
  stance=(.36f+slot*.54f)*trail-.5f*prepare;
  shoulder=(3.15f+leading*.73f)*pressure-(1.4f+slot)*prepare;
  handLag=(1.74f+trailing*.54f)*trail+1.23f*second;
  headLead=prepare*Style(score,2,slot)*1.25f;
  neckDrive=(slot-.5f)*3.25f*trail+second;
  if(Plays(Acting.Advance)){
   float gait=.86f+.22f*slot+.035f*leading;
   travel=Mathf.Max(travel,Plays(Acting.Guard)?.37f:.55f)*gait;
   cycle+=.26f*Sin(2*cycle)*slot;bow+=travel*(2.5f+slot*3);
  }
  if(Plays(Acting.Dialogue)){
   answer=Mathf.Clamp01(.48f*pressure+.46f*trail+.21f*second);
   neckDrive+=6*second-2*prepare;shoulder+=hand*(11*pressure-6*releaseBeat);
   handLag+=hand*(12*trail+4*second);reach+=.33f*releaseBeat;
  }
  if(Plays(Acting.Grief)){bow+=21*trail;neckDrive+=22*pressure;action+=.62f*trail;reach-=.45f*pressure;shoulder+=16*prepare;}
  if(Plays(Acting.Order)){shoulder+=hand*29*pressure;handLag+=hand*14*trail;reach+=.61f*pressure;turnHead-=10*trail;}
  if(Plays(Acting.Care)){bow+=9*pressure;reach+=.66f*trail;neckDrive+=8*pressure;action+=.25f*trail;}
  if(Plays(Acting.Look)){turnHead+=hand*(11*prepare-9*trail);headLead+=5*second;}
  if(Plays(Acting.Stand)){stance+=.34f*second;neckDrive-=2*pressure;roll-=.24f*trail;}
  if(Plays(Acting.Retreat)){recoil+=.54f*pressure;bow-=5*trail;stance-=1.46f*pressure;shoulder-=6*releaseBeat;}
  if(Plays(Acting.Guard)){aim+=.44f*trail;reach-=.32f*pressure;roll+=1.36f*pressure;shoulder+=14*hand*pressure;}
  if(Plays(Acting.Strike)){aim+=.43f*prepare;release+=.36f*pressure;handLag-=14*hand*trail;stance+=1.24f*pressure;bow+=4*trail;}
  if(Plays(Acting.Ritual)){reach+=.52f*trail;turnHead-=12*pressure;shoulder+=17*second;handLag-=12*second;}
  if(Plays(Acting.Wing)){wingBeat=Sin(t*12.56637f)*envelope;hop+=40*trail;bow+=5*prepare;}
  if(Plays(Acting.Snake)){snakeDrive=Sin(t*18.84956f)*pressure;turnHead+=6*second;}
  if(Plays(Acting.Leap)){hop+=41*pressure;action+=.43f*(prepare+releaseBeat);}
  if(Plays(Acting.Surrender)){bow+=16*pressure;action+=.76f*trail;turnHead+=11*releaseBeat;}
  if(Plays(Acting.Ride)){hop+=9*second;reach+=.42f*trail;bow+=6*pressure;roll+=.48f*second;}
  if(Plays(Acting.Joy)){turnHead-=8*pressure;answer+=.52f*trail;shoulder+=14*hand*second;}
 }
 // Read the score at the pickup, weight-transfer and release beats.
 // All three segments stay monotone, with matched velocity at the loop.
 float BeatClock(Gesture g,string score,float t){
  float pos=(clip+.5f)/rig.clips.Length;
  bool gait=g.motion==2||g.motion==3;
  float lead=Style(score,gait?4:0,pos);
  float trail=Style(score,gait?3:1,pos+.31f);
  float shape=g.trace!=null&&g.trace.Length>=6?g.trace[2]-g.trace[4]:0;
  float p=Mathf.Clamp(.025f*lead+.04f*shape,-.18f,.18f);
  float q=Mathf.Clamp(.018f*trail,-.10f,.10f);
  float rad=6.283185f*t;
  return t+(p*Sin(rad)+q*Sin(2*rad)*.5f)*.38f;
 }
 void PerformScore(string score,float travel,float effort){
  var g=clip>=0?rig.clips[clip]:null;
  bool walking=travel>.15f;
  bool scene=g!=null && (g.motion==2||g.motion==3);
  float phrasing=g==null?(phaseNo+.5f)/Mathf.Max(1,actor.phases==null?1:actor.phases.Length):(clip+.5f)/rig.clips.Length;
  float now=personalTime+phrasing;
  float strength=scene?.86f:Mathf.Lerp(.29f,.92f,Mathf.Clamp01(effort));
  float lift=Style(score,4,now-.053f),response=Style(score,3,now+.03f);
  float look=Style(score,2,now+.074f);
  float front=Style(score,0,now),back=Style(score,1,now-.044f);
  // Longitudinal counter-rotation and independent arm timing.
  channels[1]+=strength*(.68f*response-.25f*lift);
  channels[2]+=strength*(1.9f*look-.62f*response);
  channels[3]+=strength*(2.25f*front-.68f*response);
  channels[4]+=strength*(2.1f*Style(score,0,now-.074f)-1.4f*front);
  channels[5]+=strength*(Style(score,0,now-.12f)-.86f*front);
  channels[9]+=strength*(2.2f*back+.54f*response);
  channels[10]+=strength*(2.26f*Style(score,1,now-.108f)-1.55f*back);
  channels[11]+=strength*(.95f*Style(score,1,now-.166f)-back);
  if(walking){
   float stride=Mathf.Min(1,travel);
   channels[4]-=stride*Mathf.Max(0,front)*1.72f;
   channels[10]-=stride*Mathf.Max(0,back)*1.82f;
  }
 }
 // Each chain has a distinct mode of propulsion. The wave travels
 // from the tail to the head, or from the base to the crest.
 float CoilMotion(int joint,float seconds,float tick,float travel,float aim,float release){
  float s=(joint-1)/11f;
  bool running=clip>=0&&rig.clips[clip].motion==2;
  float t=clip>=0?tick*6.283185f:seconds*(1.93f+travel);
  float pick=clip<0?phaseNo/(1f+(actor.phases?.Length??0)):(clip+.5f)/rig.clips.Length;
  float pressure=Style(phrases[rig.id],4,pick);
  float ripple=Style(phrases[rig.id],1,pick+.12f*s);
  float step=Sin(t+pick*4.8f)*(.64f+.31f*ripple);
  switch(rig.id){
   case 48:
    float glide=(running?2:1)*t-s*9.15f+.19f*pressure;
    float flee=clip==14?Mathf.Max(0,Sin(t-.21f))*s:0;
    return (3.4f+travel*.92f)*Sin(glide)+1.4f*Sin(glide*2+.6f)+step+flee*4.2f-s*aim;
   case 60:
    // Successive peristaltic bands, followed by a recoil of the mandibles.
    float ring=Sin(t*(running?3:2)-s*15.3f+pick*3.1f);
    float growth=clip==19?Sin(t-.8f)*Sin(t*.5f)*3.9f:0;
    float grasp=clip==20?Mathf.Max(0,Sin(t))*s*s*6:0;
    return (4.2f+travel)*ring*ring*ring+(growth+grasp)*Sin(s*5.2f)+step-s*release*3+pressure*.21f;
   case 510:
    float swirl=t*(running?3:1)+s*6.6f;
    return (3.7f+s*5.4f)*Sin(swirl+.28f*pressure)+.8f*ripple*Sin(swirl*2.0f)+step;
   case 517:
    float fold=t*(running?2:1)-s*(6.8f+.14f*ripple);
    return (7-4*s)*Sin(fold)+2.4f*Sin(2*fold+.43f*pressure)+step+3*s*aim;
   default:return 0;
  }
 }
 void Looks(){
  if(designs.Length<=1)return;
  int width=67,origin=1060-(width*designs.Length)/2;
  for(int j=0;j<designs.Length;j++){
   var name=System.IO.Path.GetFileNameWithoutExtension(designs[j]);
   if(Btn(origin+width*j,1019,width-5,46,name.Substring(4),j==choice)&&j!=choice){
    int was=focus;ApplyDesign(j);focus=was;walkthrough=tour=false;
   }
  }
 }
}