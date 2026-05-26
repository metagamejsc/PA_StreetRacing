Shader "Custom/UnlitTextureShadows"
{
    Properties
    {
         _MainTex ("Base (RGB) Trans (A)", 2D) = "white" {}
         _ShadowLevel ("Shadow Level", Float) = 0.5
    }
    SubShader
    {
        Tags { "IgnoreProjector"="True" "RenderType"="Transparent"}
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags {"LightMode"="ForwardBase"}
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #pragma multi_compile_fog

            // compile shader into multiple variants, with and without shadows
            // (we don't care about any lightmaps yet, so skip these variants)
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            // shadow helper functions and macros
            #include "AutoLight.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _ShadowLevel;

            struct v2f
            {
                SHADOW_COORDS(1) // put shadows data into TEXCOORD1
                float4 pos : SV_POSITION;
                float2 texcoord : TEXCOORD0;
                UNITY_FOG_COORDS(2)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                UNITY_TRANSFER_FOG(o,o.pos);
                // compute shadows data
                TRANSFER_SHADOW(o)
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }

            fixed4 col;
            fixed4 frag (v2f i) : SV_Target
            {
                col = tex2D(_MainTex, i.texcoord);
                col.rgb = lerp(col.rgb * _ShadowLevel, col.rgb, SHADOW_ATTENUATION(i).r);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }

        // shadow casting support
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}