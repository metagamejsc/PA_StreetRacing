Shader "Custom/SoftParticle"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
		[Space(10)][Header(SoftParticle)]
		[Toggle] _USESOFTPARTICLES("Use Soft Particles", float) = 0
		_SoftParticleFade("Soft Particles Fade", Range(0.01,3.0)) = 1.0
        _Color ("Color", Color) = (1,1,1,1)
		
    }
    SubShader
    {
	    Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }

		Blend SrcAlpha OneMinusSrcAlpha
		
		Cull Off 
		Lighting Off
		ZWrite Off
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
			#pragma multi_compile_particles	
			#pragma multi_compile _USESOFTPARTICLES_OFF _USESOFTPARTICLES_ON 

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
				fixed4 color : COLOR;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
				fixed4 color : COLOR;

					float4 ScreenPos : TEXCOORD2;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST, _Color;
			half _SoftParticleFade;

			sampler2D_float _CameraDepthTexture;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color;

					o.ScreenPos = ComputeScreenPos(o.vertex);
					COMPUTE_EYEDEPTH(o.ScreenPos.z);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
					float fLinearSceneZ = LinearEyeDepth(tex2Dproj(_CameraDepthTexture, UNITY_PROJ_COORD(i.ScreenPos)));
					float fSoftParticleFadeValue = saturate(_SoftParticleFade * (fLinearSceneZ - i.ScreenPos.z));
					i.color.a *= fSoftParticleFadeValue;
				fixed4 col = tex2D(_MainTex, i.uv);
                return col * i.color * _Color;
            }
            ENDCG
        }
    }
}