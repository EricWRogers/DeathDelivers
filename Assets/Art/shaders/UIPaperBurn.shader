Shader "UI/PaperBurn"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        
        [Header(Burn Settings)]
        _NoiseScale ("Burn Jaggedness Scale", Range(1.0, 30.0)) = 8.0
        _BurnAmount ("Burn Amount", Range(0.0, 1.0)) = 0.0
        _BurnSize ("Burn Edge Width", Range(0.0, 0.2)) = 0.05
        _BurnColor ("Ember Glow Color", Color) = (1, 0.4, 0.05, 1)
        _CharColor ("Charred Edge Color", Color) = (0.15, 0.08, 0.05, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _NoiseScale;
            float _BurnAmount;
            float _BurnSize;
            fixed4 _BurnColor;
            fixed4 _CharColor;

            // Built-in procedural noise generator (replaces external noise texture)
            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);

                return lerp(
                    lerp(hash(i + float2(0.0, 0.0)), hash(i + float2(1.0, 0.0)), u.x),
                    lerp(hash(i + float2(0.0, 1.0)), hash(i + float2(1.0, 1.0)), u.x),
                    u.y
                );
            }

            float fbmNoise(float2 uv)
            {
                float total = 0.0;
                float amplitude = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    total += valueNoise(uv) * amplitude;
                    uv *= 2.0;
                    amplitude *= 0.5;
                }
                return total;
            }

            v2f vert(appdata_t v)
            {
                v2f OUT;
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color = tex2D(_MainTex, IN.texcoord) * IN.color;
                
                // Generate organic cloud/burn noise automatically from UV coordinates
                float noise = fbmNoise(IN.texcoord * _NoiseScale);

                float threshold = _BurnAmount * (1.0 + _BurnSize * 2.0) - _BurnSize;
                float diff = noise - threshold;

                clip(diff);

                if (diff < _BurnSize)
                {
                    float edgeFactor = diff / _BurnSize;
                    fixed4 burnEdge = lerp(_BurnColor, _CharColor, edgeFactor);
                    color.rgb = lerp(burnEdge.rgb, color.rgb, edgeFactor * edgeFactor);
                }

                return color;
            }
            ENDCG
        }
    }
}
