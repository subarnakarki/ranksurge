// Hunters: true outfit colours under a neutral light, plus spring sway for hair, cloth and chest.
// Replaces the arena shader on hunter bodies, which tinted them with the warm arena sun, lamp
// and rift colours and a strong rim (the "gold wash", 2026-12-13). Here the key light is white
// and fixed relative to the camera, the ambient is neutral grey, arena point lights add only a
// little desaturated colour, and the rim is capped. The body never emits; only weapons glow (_Glow).
// Keeps the arena shader's _Flash, _Rim and _Dissolve so UnitView's hit flash, rim and death
// dissolve work unchanged. Plain CG with no LightMode tag, like the other Ranksurge shaders.
//
// Sway: the import painted a vertex-colour mask (r chest, g hair, b skirt/cloth). HunterSway sets
// one world-space offset per region from damped springs; each masked vertex moves by its share.
Shader "Ranksurge/Hunter"
{
    Properties
    {
        _MainTex ("Base colour", 2D) = "white" {}
        _BumpMap ("Normal map", 2D) = "bump" {}
        _MSMap ("Metallic (r) smoothness (a)", 2D) = "black" {}
        _UseMaps ("Use normal and metal maps", Range(0,1)) = 0
        _FaceMap ("Painted face (second UV set, a = where)", 2D) = "black" {}
        _UseFace ("Use the painted face", Range(0,1)) = 0
        _Color ("Tint", Color) = (1,1,1,1)
        _Flash ("Hit flash (rgb colour, a amount)", Color) = (1,1,1,0)
        _Rim ("Rim light (rgb colour, a amount)", Color) = (1,1,1,0)
        _Dissolve ("Dissolve", Range(0,1)) = 0
        _EdgeColor ("Dissolve edge", Color) = (1,0.7,0.2,1)
        _Glow ("Weapon glow: the base colour shines by this much (black for bodies)", Color) = (0,0,0,1)
        _Gloss ("Highlight for weapons without a metal map", Range(0,1)) = 0
        _Sway ("Sway amount (0 for models without a mask)", Range(0,1)) = 0
        _SwayChest ("Chest offset", Vector) = (0,0,0,0)
        _SwayHair ("Hair offset", Vector) = (0,0,0,0)
        _SwayCloth ("Cloth offset", Vector) = (0,0,0,0)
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
            sampler2D _BumpMap;
            sampler2D _MSMap;
            float _UseMaps;
            sampler2D _FaceMap;
            float _UseFace;
            fixed4 _Color;
            fixed4 _Flash;
            fixed4 _Rim;
            float _Dissolve;
            fixed4 _EdgeColor;
            half4 _Glow;
            float _Gloss;
            float _Sway;
            float4 _SwayChest, _SwayHair, _SwayCloth;

            float4 _ArenaFogColor;
            float4 _ArenaFog;
            float4 _ArenaPointPos[8];
            float4 _ArenaPointColor[8];
            float _ArenaPointCount;     // how many of the eight are lit

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
                float4 color : COLOR;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 wpos : TEXCOORD1;
                float3 wnrm : TEXCOORD2;
                float3 wtan : TEXCOORD3;
                float3 wbit : TEXCOORD4;
                float2 uvFace : TEXCOORD5;
            };

            v2f vert (appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 m = saturate(v.color.rgb) * _Sway;
                wp += _SwayChest.xyz * m.r + _SwayHair.xyz * m.g + _SwayCloth.xyz * m.b;
                o.wpos = wp;
                o.pos = UnityWorldToClipPos(wp);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.uvFace = v.uv2;
                o.wnrm = UnityObjectToWorldNormal(v.normal);
                o.wtan = UnityObjectToWorldDir(v.tangent.xyz);
                o.wbit = cross(o.wnrm, o.wtan) * v.tangent.w * unity_WorldTransformParams.w;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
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
                // The face is painted at its own, higher resolution; off the face its alpha is 0.
                half3 tex = tex2D(_MainTex, i.uv).rgb;
                half faceA = 0;
                if (_UseFace > 0)
                {
                    half4 face = tex2D(_FaceMap, i.uvFace);
                    faceA = face.a * _UseFace;
                    tex = lerp(tex, face.rgb, faceA);
                }
                tex *= _Color.rgb;
                float3 n = normalize(i.wnrm);
                if (_UseMaps > 0)
                {
                    float3 tn = UnpackNormal(tex2D(_BumpMap, i.uv));
                    float3 nm = normalize(tn.x * normalize(i.wtan) + tn.y * normalize(i.wbit) + tn.z * n);
                    n = normalize(lerp(n, nm, (0.7 - 0.5 * faceA) * _UseMaps));
                }
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                // White key light from above the camera, a little to the right: the model reads the
                // same in every arena and on every screen.
                float3 camRight = normalize(cross(float3(0, 1, 0), V));
                float3 L = normalize(V + float3(0, 0.9, 0) - camRight * 0.35);
                half wrap = saturate(dot(n, L) * 0.6 + 0.4);
                half3 lit = 0.42 + 0.68 * wrap;
                // Soft sky/ground fill, neutral.
                lit += (n.y * 0.08);

                // Arena lamps and the rift add a hint of their colour, desaturated and capped.
                half3 pts = 0;
                for (int k = 0; k < min(8, (int)_ArenaPointCount); k++)
                {
                    float4 p = _ArenaPointPos[k];
                    if (p.w <= 0) continue;
                    float3 d = p.xyz - i.wpos;
                    float dist = length(d);
                    float att = saturate(1 - dist / p.w);
                    att *= att;
                    half3 c = _ArenaPointColor[k].rgb;
                    half lum = dot(c, float3(0.299, 0.587, 0.114));
                    pts += lerp(lum.xxx, c, 0.35) * att * saturate(dot(n, d / max(dist, 0.001)) * 0.7 + 0.3);
                }
                lit += min(pts, 0.25);

                half3 col = tex * lit;
                if (_UseMaps > 0)
                {
                    half4 ms = tex2D(_MSMap, i.uv);
                    float3 h = normalize(L + V);
                    half gloss = ms.a;
                    col += pow(saturate(dot(n, h)), 8 + gloss * 56) * gloss * 0.22 * lerp(1, tex, ms.r);
                }

                else if (_Gloss > 0)
                {
                    float3 h = normalize(L + V);
                    col += pow(saturate(dot(n, h)), 24) * _Gloss * lerp(0.5, tex, 0.5);
                }
                // Only the bright texels shine: Kai's gold runes glow and the dark steel stays dark.
                col += tex * _Glow.rgb;

                half rimAmt = min(_Rim.a, 0.35);
                col += _Rim.rgb * pow(1 - saturate(dot(n, V)), 3.0) * rimAmt * 0.9;
                col = lerp(col, _Flash.rgb * 1.5, _Flash.a);
                col += _EdgeColor.rgb * edgeGlow * 3;

                float dist = length(_WorldSpaceCameraPos - i.wpos);
                float fog = saturate((dist - _ArenaFog.x) / max(0.01, _ArenaFog.y - _ArenaFog.x)) * _ArenaFog.z;
                col = lerp(col, _ArenaFogColor.rgb, fog * 0.6);
                return half4(col, 1);
            }
            ENDCG
        }
    }
}
