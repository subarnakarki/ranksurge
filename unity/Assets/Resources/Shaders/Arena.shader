// Lit, fogged surfaces for the 3D battle arena (ground, walls, props).
// Plain CG with no LightMode tag, like the other Ranksurge shaders, so it draws in URP without
// depending on URP's lighting keywords. Lighting comes from globals set by Arena.cs:
// one key light, a sky/ground ambient, up to 8 point lights (lamps, the rift) and up to 8
// soft character shadows cast on the ground along the key light.
Shader "Ranksurge/Arena"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Emission ("Emission (rgb, a = strength)", Color) = (0,0,0,0)
        _Wet ("Wet sheen", Range(0,1)) = 0
        _Unlit ("Unlit (sky and painted backdrops)", Range(0,1)) = 0
        _EmitMask ("Emission only where texture alpha is low", Range(0,1)) = 0
        _Flash ("Hit flash (rgb colour, a amount)", Color) = (1,1,1,0)
        _Rim ("Rim light (rgb colour, a amount)", Color) = (1,1,1,0)
        _Dissolve ("Dissolve", Range(0,1)) = 0
        _EdgeColor ("Dissolve edge", Color) = (1,0.7,0.2,1)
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
            // Only while a body forms or breaks up (UnitView): a shader that can drop pixels stops the graphics
            // chip from skipping hidden ones, so everything standing still uses the version without it.
            #pragma multi_compile_local_fragment _ RS_DISSOLVE
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _Emission;
            float _Wet;
            float _Unlit;
            float _EmitMask;
            fixed4 _Flash;
            fixed4 _Rim;
            float _Dissolve;
            fixed4 _EdgeColor;

            // Set by Arena.cs every frame.
            float4 _ArenaSunDir;        // xyz: direction the light travels
            float4 _ArenaSunColor;
            float4 _ArenaSkyColor;
            float4 _ArenaGroundColor;
            float4 _ArenaFogColor;
            float4 _ArenaFog;           // x start, y end, z max amount, w height fade
            float4 _ArenaPointPos[8];   // xyz position, w range
            float4 _ArenaPointColor[8];
            float _ArenaPointCount;     // how many of the eight are lit
            float4 _ArenaShadow[8];     // xz feet, z = height of the caster, w = strength
            float _ArenaShadowCount;    // how many of the eight are cast
            float4 _ArenaShadowDir;     // xy: shadow direction on the ground (unit), z length scale

            // No vertex colours: Unity's primitive meshes have none.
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
                // Creatures break apart into glowing blocks when they die (and form from them on arrival).
                float edgeGlow = 0;
                #ifdef RS_DISSOLVE
                if (_Dissolve > 0)
                {
                    float3 cell = floor(i.wpos * 7.0);
                    float hn = frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                    float cut = _Dissolve * 1.1;
                    clip(hn - cut);
                    edgeGlow = saturate(1 - (hn - cut) / 0.12);
                }
                #endif
                half4 raw = tex2D(_MainTex, i.uv);
                half4 tex = raw * _Color;
                float3 n = normalize(i.wnrm);
                float3 L = -normalize(_ArenaSunDir.xyz);
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);

                float sunShadow = CharacterShadows(i.wpos);
                float3 lit = lerp(_ArenaGroundColor.rgb, _ArenaSkyColor.rgb, n.y * 0.5 + 0.5);
                float nl = saturate(dot(n, L));
                lit += _ArenaSunColor.rgb * nl * sunShadow;
                lit *= lerp(0.55, 1, sunShadow);

                float3 spec = 0;
                for (int k = 0; k < min(8, (int)_ArenaPointCount); k++)
                {
                    float4 p = _ArenaPointPos[k];
                    if (p.w <= 0) continue;
                    float3 d = p.xyz - i.wpos;
                    float dist = length(d);
                    float att = saturate(1 - dist / p.w);
                    att *= att;
                    float3 ld = d / max(dist, 0.001);
                    lit += _ArenaPointColor[k].rgb * att * (saturate(dot(n, ld)) * 0.8 + 0.2);
                    if (_Wet > 0)
                    {
                        float3 h = normalize(ld + V);
                        spec += _ArenaPointColor[k].rgb * att * pow(saturate(dot(n, h)), 40) * _Wet * 2.5;
                    }
                }
                if (_Wet > 0)
                {
                    float3 h = normalize(L + V);
                    spec += _ArenaSunColor.rgb * pow(saturate(dot(n, h)), 60) * _Wet * sunShadow;
                }

                float3 col = lerp(tex.rgb * lit + spec, tex.rgb, _Unlit) + _Emission.rgb * _Emission.a * lerp(1, 1 - raw.a, _EmitMask);

                col += _Rim.rgb * pow(1 - saturate(dot(n, V)), 2.5) * _Rim.a * 1.8;
                col = lerp(col, _Flash.rgb * 1.5, _Flash.a);
                col += _EdgeColor.rgb * edgeGlow * 3;

                float dist = length(_WorldSpaceCameraPos - i.wpos);
                float fog = saturate((dist - _ArenaFog.x) / max(0.01, _ArenaFog.y - _ArenaFog.x)) * _ArenaFog.z;
                // Low-lying mist thickens near the ground in the distance.
                fog = saturate(fog + saturate(1 - i.wpos.y / max(0.01, _ArenaFog.w)) * saturate((dist - _ArenaFog.x) / 30) * 0.25);
                col = lerp(col, _ArenaFogColor.rgb, fog * lerp(1, 0.35, _Unlit));
                return half4(col, 1);
            }
            ENDCG
        }
    }
}
