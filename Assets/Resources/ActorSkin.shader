Shader "Shahname/ActorSkin" {
 Properties { _MainTex ("Atlas",2D)="white"{} _Color ("Color",Color)=(1,1,1,1) }
 SubShader { Pass {
 Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; fixed4 _Color;float4 _Window;
 struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float2 xy:TEXCOORD1;};
 v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;o.xy=v.vertex.xy;return o;}
 fixed4 frag(v2f i):SV_Target{clip(float4(i.xy-_Window.xy,_Window.zw-i.xy));return tex2D(_MainTex,i.uv)*_Color;}
 ENDCG
 } }
}
