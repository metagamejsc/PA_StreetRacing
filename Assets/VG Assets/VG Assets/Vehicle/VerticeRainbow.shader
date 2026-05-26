Shader "ngagames/VerticeRainbow"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}

        _Tint ("Tint", Color) = (1,1,1,1)
        _RainbowSpeed("Rainbow Speed", Range(0,100)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100
        Blend  SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile __ NORMAL_MAP_ON
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 col : COLOR;
                float3 pos : TEXCOORD3;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
                float3 pos : TEXCOORD3;
                fixed4 col : COLOR;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST, _Tint;

            float _StartPoint, _RainbowSpeed;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.pos = mul(unity_ObjectToWorld, v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.col = v.col;
                return o;
            }

            fixed3 texCol;
            fixed4 frag (v2f i) : SV_Target
            {   
                texCol = tex2D(_MainTex, fixed2(i.pos.y * 1 + _Time.x * _RainbowSpeed, 0));
                return fixed4(i.col.x / texCol.x, i.col.y / texCol.y, i.col.z / texCol.z, _Tint.a);
            }
            ENDCG
        }
    }
}