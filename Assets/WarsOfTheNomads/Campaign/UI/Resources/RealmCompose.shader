Shader "Hidden/WarsOfTheNomads/RealmCompose" {
 // Paints realm tints and borders onto the baked ground, per pixel. Every point of land belongs to the region of its
 // nearest town. A thin line runs where the nearest town changes; a heavier line, in the country's own colour on each side,
 // runs where the nearest town of another country is as close as the nearest one. Run again whenever a region changes hands.
 Properties { _MainTex ("Ground", 2D) = "white" {} }
 SubShader { Cull Off ZWrite Off ZTest Always Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Spots[192]; // xy: position in map units, z: realm index, or -1 for unruled land.
 float4 _Tints[64];
 float4 _Edges[64];
 float _Count;
 float4 _World;      // x: map width, y: map depth.
 fixed4 frag(v2f_img i) : SV_Target {
  float4 ground = tex2D(_MainTex, i.uv);
  float2 p = i.uv * _World.xy;
  int count = (int)_Count;
  float near = 1e9; int mine = 0;
  [loop] for (int n = 0; n < count; n++) { float2 d = _Spots[n].xy - p; float s = dot(d, d); if (s < near) { near = s; mine = n; } }
  float owner = _Spots[mine].z, other = 1e9, second = 1e9;
  [loop] for (int m = 0; m < count; m++) {
   if (m == mine) continue;
   float2 d = _Spots[m].xy - p; float s = dot(d, d);
   second = min(second, s);
   if (_Spots[m].z != owner) other = min(other, s);
  }
  float reach = sqrt(near);
  float inland = sqrt(other) - reach; // 0 on a country border.
  float gap = sqrt(second) - reach;   // 0 on any region border.
  float land = smoothstep(.5, 1, ground.a); // Keeps tints and lines off the sea.
  float3 edge = float3(58, 44, 34) / 255;
  float3 c = ground.rgb;
  if (owner >= 0) {
   edge = _Edges[(int)owner].rgb;
   c = lerp(c, _Tints[(int)owner].rgb, lerp(.4, .1, smoothstep(0, 1, inland / .55)) * land);
   c = lerp(c, edge, .5 * (1 - smoothstep(.012, .034, gap)) * land);   // Thin region line.
  }
  c = lerp(c, edge, .9 * (1 - smoothstep(.05, .11, inland)) * land);   // Country border.
  return fixed4(c, 1);
 }
 ENDCG
 } }
}
