using UnityEngine;

public sealed partial class Bridge {
 string CheckpointKey => autoMode==""?"shn.route.v1":"shn.route.qa";
 void SaveCheckpoint(){
  PlayerPrefs.SetString(CheckpointKey,actor.number+","+equip);
  PlayerPrefs.Save();
  message="مسیر و سلاح ذخیره شد";
  notice=2;
 }
 void LoadCheckpoint(){
  var pair=PlayerPrefs.GetString(CheckpointKey,"").Split(',');
  if(pair.Length==2&&int.TryParse(pair[0],out int number)&&int.TryParse(pair[1],out int weapon)
    &&number>=1&&number<=data.actors.Length&&weapon>=-1&&weapon<data.relics.Length){
   ResetActor(number-1);
   equip=weapon;
   message="بازگشت به آغاز رویارویی";
  }else message="ذخیره‌ای پیدا نشد";
  notice=2;
 }
 void Talk(){
  dialogue=!dialogue&&Mathf.Abs(px-bx)<510;
  greeting=0;
  if(dialogue){
   if(actor.number==77)Sound("rudabeh",true);
   if(actor.number==81)Sound("tahmineh",true);
   if(actor.number==88)Sound("manizheh",true);
  }
  if(dialogue&&equip<0)equip=index%50;
 }
 string DialogueLine(){
  bool reply=greeting>2.25f;
  switch(actor.number){
   case 77:return T(reply?"اگر زال را دیدی، بگو هنوز چراغ برج روشن است.":"از آن سوی دیوار، صدای بال سیمرغ را شنیدی؟");
   case 81:return T(reply?"این نشان را خوب به خاطر بسپار.":"سهراب با پرسشی از سمنگان رفت.");
   case 88:return T(reply?"به رستم بگو بیژن هنوز زنده است.":"آهسته‌تر، نگهبانان نزدیک چاه‌اند.");
   default:return actor.role;
  }
 }
}
