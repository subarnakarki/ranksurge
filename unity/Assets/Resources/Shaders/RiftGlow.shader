// The breach tear in the arena sky: glow only, added over the sky. The rift texture keeps the
// tear in its alpha (low alpha = bright), as the Arena shader read it for emission; this shader
// draws just that glow, so the quad around the tear is invisible instead of a white slab
// (UI fixes plan 1.0, fix 3). Depth-tested so buildings still hide it; writes no depth.
// _Emission (rgb, a = strength) matches the Arena shader's, so the rift lamp's pulse still drives it.
Shader "Ranksurge/RiftGlow"
{
    Properties
    {
        _MainTex ("Rift (alpha low = glow)", 2D) = "white" {}
        _Emission ("Glow (rgb, a = strength)", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        ZTest LEqual
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Emission;
            float4 _ArenaFog;           // x start, y end, z max amount (set by the arena)

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float dist : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.dist = length(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, v.vertex).xyz);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half glow = 1 - tex2D(_MainTex, i.uv).a;
                // A hot white core inside the coloured halo.
                half3 col = _Emission.rgb * _Emission.a * glow + glow * glow * glow * glow * 0.8;
                // Far away the sky's own fog dims the glow a little, as it did on the Arena shader.
                half fog = saturate((i.dist - _ArenaFog.x) / max(0.01, _ArenaFog.y - _ArenaFog.x)) * _ArenaFog.z * 0.35;
                return half4(col * (1 - fog), 1);
            }
            ENDCG
        }
    }
}
