// Character sprites: alpha blend plus a hit flash, a coloured rim and a dissolve for deaths.
// Unlit CG with no LightMode tag, so it works in URP and the built-in pipeline.
Shader "Ranksurge/SpriteFx"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _NoiseTex ("Noise", 2D) = "gray" {}
        _Flash ("Flash (rgb colour, a amount)", Color) = (1,1,1,0)
        _Rim ("Rim (rgb colour, a amount)", Color) = (1,0.8,0.3,0)
        _Dissolve ("Dissolve", Range(0,1)) = 0
        _EdgeColor ("Dissolve edge", Color) = (1,0.7,0.2,1)
        _Intensity ("Edge intensity", Float) = 3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D _NoiseTex;
            fixed4 _Flash;
            fixed4 _Rim;
            float _Dissolve;
            fixed4 _EdgeColor;
            float _Intensity;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 c = tex2D(_MainTex, i.uv) * i.color;
                // Rim: alpha falls off within a few texels of the silhouette edge.
                float2 d = _MainTex_TexelSize.xy * 6;
                float around = tex2D(_MainTex, i.uv + float2(d.x, 0)).a * tex2D(_MainTex, i.uv - float2(d.x, 0)).a
                             * tex2D(_MainTex, i.uv + float2(0, d.y)).a * tex2D(_MainTex, i.uv - float2(0, d.y)).a;
                float rim = saturate(c.a - around) * _Rim.a;
                c.rgb = lerp(c.rgb, _Rim.rgb * 1.6, rim);
                c.rgb = lerp(c.rgb, _Flash.rgb, _Flash.a);
                if (_Dissolve > 0)
                {
                    float n = tex2D(_NoiseTex, i.uv * 2.0).r;
                    float cut = _Dissolve * 1.15;
                    float edge = saturate(1 - (n - cut) / 0.08);
                    c.rgb = lerp(c.rgb, _EdgeColor.rgb * _Intensity, edge * step(cut, n));
                    c.a *= step(cut, n);
                }
                return c;
            }
            ENDCG
        }
    }
}
