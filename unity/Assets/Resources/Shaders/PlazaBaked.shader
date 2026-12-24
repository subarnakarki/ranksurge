// The Lantern Plaza home (plans/2026-12-17-lantern-plaza-3d.md): surfaces whose light, lantern glow and
// painterly grade were baked in Blender, so the colour comes straight from the atlas. Plain CG with no
// LightMode tag, like the other Ranksurge shaders. Two extras on top of the bake:
// - _Wet: the cobbles catch the lamps (the Arena point lights) and the moon as small wet highlights,
//   the one part of the render a bake can't hold.
// - _LampGain: the same eight lamps also pool warm light on the stones and walls near them, so the
//   lamp posts glow on the square as they flicker (the bake keeps their light only faintly).
// - _FogAmount: the same distance mist as Ranksurge/Arena; the painted sky ring turns it off.
Shader "Ranksurge/PlazaBaked"
{
    Properties
    {
        _MainTex ("Baked atlas", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Wet ("Wet highlights", Range(0,1)) = 0
        _LampGain ("Lamp pools", Range(0,2)) = 0
        _FogAmount ("Fog amount", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        ZWrite On
        ZTest LEqual
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Wet;
            float _LampGain;
            float _FogAmount;

            // Set by Arena.cs every frame.
            float4 _ArenaSunDir;
            float4 _ArenaSunColor;
            float4 _ArenaFogColor;
            float4 _ArenaFog;
            float4 _ArenaPointPos[8];
            float4 _ArenaPointColor[8];
            float _ArenaPointCount;     // how many of the eight are lit

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 wpos : TEXCOORD1;
                float3 wnrm : TEXCOORD2;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wnrm = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 col = tex2D(_MainTex, i.uv).rgb * _Color.rgb;
                if (_LampGain > 0)
                {
                    float3 pool = 0;
                    for (int q = 0; q < min(8, (int)_ArenaPointCount); q++)
                    {
                        float4 p = _ArenaPointPos[q];
                        if (p.w <= 0) continue;
                        float att = saturate(1 - length(p.xyz - i.wpos) / (p.w * 0.75));
                        pool += _ArenaPointColor[q].rgb * att * att;
                    }
                    // Brighten what is there (the bake's colour) and add a little warmth of its own.
                    col = col * (1 + pool * 0.9 * _LampGain) + pool * 0.035 * _LampGain;
                }
                if (_Wet > 0)
                {
                    float3 n = normalize(i.wnrm);
                    float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                    // Darker stones (the puddles in the bake) shine more than the lit tops.
                    float wet = _Wet * (1.15 - saturate(dot(col, float3(0.299, 0.587, 0.114)) * 2.2));
                    float3 spec = 0;
                    for (int k = 0; k < min(8, (int)_ArenaPointCount); k++)
                    {
                        float4 p = _ArenaPointPos[k];
                        if (p.w <= 0) continue;
                        float3 d = p.xyz - i.wpos;
                        float dist = length(d);
                        float att = saturate(1 - dist / (p.w * 1.6));
                        float3 h = normalize(d / max(dist, 0.001) + V);
                        spec += _ArenaPointColor[k].rgb * att * att * pow(saturate(dot(n, h)), 60);
                    }
                    float3 hs = normalize(-normalize(_ArenaSunDir.xyz) + V);
                    spec += _ArenaSunColor.rgb * pow(saturate(dot(n, hs)), 90) * 0.6;
                    col += spec * wet * 1.8;
                }
                float dist = length(_WorldSpaceCameraPos - i.wpos);
                float fog = saturate((dist - _ArenaFog.x) / max(0.01, _ArenaFog.y - _ArenaFog.x)) * _ArenaFog.z;
                fog = saturate(fog + saturate(1 - i.wpos.y / max(0.01, _ArenaFog.w)) * saturate((dist - _ArenaFog.x) / 30) * 0.25);
                col = lerp(col, _ArenaFogColor.rgb, fog * _FogAmount);
                return half4(col, 1);
            }
            ENDCG
        }
    }
}
