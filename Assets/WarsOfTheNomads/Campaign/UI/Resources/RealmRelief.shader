Shader "WarsOfTheNomads/RealmRelief" {
 // The regional map's land: an unlit albedo with shading already baked in, so only the texture is sampled.
 Properties { _MainTex ("Albedo", 2D) = "white" {} }
 SubShader { Tags { "RenderType"="Opaque" } Pass { Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
 struct Output { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
 Output vert(Input v) { Output o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
 fixed4 frag(Output i) : SV_Target { return fixed4(tex2D(_MainTex, i.uv).rgb, 1); }
 ENDCG
 } }
}
