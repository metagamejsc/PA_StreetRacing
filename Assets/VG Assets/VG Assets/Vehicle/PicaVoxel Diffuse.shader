Shader "PicaVoxel/PicaVoxel Diffuse" {
Properties {
    _Tint("Tint", Color) = (1,1,1,1)
}
SubShader {
    Tags { "RenderType"="Opaque" }
    LOD 150

CGPROGRAM
#pragma surface surf Lambert noforwardadd

sampler2D _MainTex;

struct Input {
    float4 color: COLOR;
};

void surf (Input IN, inout SurfaceOutput o) {
    o.Albedo = IN.color;
}
ENDCG
}

Fallback "Mobile/VertexLit"
}