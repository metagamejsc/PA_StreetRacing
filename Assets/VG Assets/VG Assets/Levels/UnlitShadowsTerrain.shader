Shader "Custom/UnlitTerrainShadows"
{
    Properties
    {
        [HideInInspector] _Control ("Control (RGBA)", 2D) = "red" {}
        [HideInInspector] _Splat1 ("Layer 2 (G)", 2D) = "white" {}
        [HideInInspector] _Splat0 ("Layer 1 (R)", 2D) = "white" {}
         _ShadowLevel ("Shadow Level", Float) = 0.5
    }
    SubShader
    {
        Tags { "IgnoreProjector"="True" "RenderType"="Transparent" "TerrainCompatible" = "True"}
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
            uniform sampler2D _Splat0,_Splat1,_Splat2, _Control;
            float4 _Control_ST, _Splat0_ST,_Splat1_ST,_Splat2_ST;

            struct v2f
            {
                SHADOW_COORDS(4) // put shadows data into TEXCOORD1
                float4 pos : SV_POSITION;
                float2 texcoord : TEXCOORD0;
                float2 texcoord1 : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                UNITY_TRANSFER_FOG(o,o.pos);
                // compute shadows data
                TRANSFER_SHADOW(o)
                o.texcoord = TRANSFORM_TEX(v.texcoord, _Control);
                o.texcoord1 = TRANSFORM_TEX(v.texcoord, _Splat0);
                return o;
            }

            fixed4 splat_control;
            fixed3 col;
            fixed4 frag (v2f i) : SV_Target
            {
                splat_control = tex2D(_Control, i.texcoord);
                col  = splat_control.r * tex2D (_Splat0, i.texcoord1).rgb;
                col += splat_control.g * tex2D (_Splat1, i.texcoord1).rgb;
                col.rgb = lerp(col.rgb * _ShadowLevel, col.rgb, SHADOW_ATTENUATION(i).r);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return fixed4(col, 1);
            }
            ENDCG
        }

        // shadow casting support
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}