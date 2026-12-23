// Invisible floor for battles staged in front of a painted backdrop (2026-12-14 maps plan):
// draws nothing but the soft character shadows from Arena.cs, so the fighters sit in the painting.
// Same globals and shadow shape as Ranksurge/Arena.
Shader "Ranksurge/ArenaShadow"
{
    Properties
    {
        _Strength ("Shadow strength", Range(0,1)) = 0.7
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        ZTest LEqual
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Strength;
            float4 _ArenaShadow[8];     // xz feet, z = height of the caster, w = strength
            float _ArenaShadowCount;    // how many of the eight are cast
            float4 _ArenaShadowDir;     // xy: shadow direction on the ground (unit), z length scale

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float CharacterShadows(float3 wp)
            {
                // Only the ground (and low surfaces) receive the soft character shadows.
                float onGround = saturate(1 - wp.y * 2.5);
                if (onGround <= 0) return 1;
                float2 sd = _ArenaShadowDir.xy;
                float2 perp = float2(-sd.y, sd.x);
                float shade = 0;
                for (int i = 0; i < min(8, (int)_ArenaShadowCount); i++)
                {
                    float4 s = _ArenaShadow[i];
                    if (s.w <= 0) continue;
                    float2 d = wp.xz - s.xy;
                    float len = s.z * _ArenaShadowDir.z;
                    float along = dot(d, sd);
                    float side = dot(d, perp);
                    // Contact blob under the feet plus a long soft shadow cast away from the light.
                    float blob = saturate(1 - length(d) / (s.z * 0.28));
                    float a = (along - len * 0.45) / (len * 0.55);
                    float width = s.z * 0.2 * (1 - saturate(along / len) * 0.35);
                    float cast = saturate(1 - (a * a + (side * side) / (width * width)));
                    shade = max(shade, max(blob * 0.9, cast * 0.75) * s.w);
                }
                return 1 - shade * onGround;
            }

            half4 frag (v2f i) : SV_Target
            {
                float shade = 1 - CharacterShadows(i.wpos);
                return half4(0, 0, 0, shade * _Strength);
            }
            ENDCG
        }
    }
}
