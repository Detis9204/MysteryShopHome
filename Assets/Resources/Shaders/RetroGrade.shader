// 옛 게임 색감(docs/08-ui.md 5-0-1): 그림 한 장에 색감을 입혀 사본을 만든다(RetroLook이 Graphics.Blit으로 부름).
// 순서: 채도 → 따뜻한 색 곱하기 → 검정 들어올림 → 대비 → 가장자리 어둡게 → 종이 결(멈춘 결). 값은 balance.json ui.grade.
// 프로젝트 색 공간이 감마라서 그림 값 그대로 계산한다. 투명도는 바꾸지 않는다.
Shader "Hidden/MysteryShop/RetroGrade"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Saturation, _Warm, _LiftLow, _LiftHigh, _Contrast, _Vignette, _Grain;
            float4 _WarmColor, _VignetteColor;

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            float3 Overlay(float3 a, float b)
            {
                float3 low = 2 * a * b;
                float3 high = 1 - 2 * (1 - a) * (1 - b);
                return lerp(low, high, step(0.5, a));
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                float3 rgb = c.rgb;
                float gray = dot(rgb, float3(0.299, 0.587, 0.114));
                rgb = lerp(gray.xxx, rgb, _Saturation);
                rgb = lerp(rgb, rgb * _WarmColor.rgb, _Warm);
                rgb = _LiftLow + rgb * (_LiftHigh - _LiftLow);
                rgb = lerp(0.5.xxx, rgb, _Contrast);
                // 가장자리: 그림에 꼭 맞는 타원 안은 그대로, 그 1.5배 타원에서 가장 어둡게
                float r = length((i.uv - 0.5) * 2);
                rgb = lerp(rgb, _VignetteColor.rgb, _Vignette * smoothstep(1.0, 1.5, r));
                // 종이 결: 두 화소 크기의 멈춘 무늬(움직이지 않음)
                float n = 0.5 + (Hash(floor(i.uv * _MainTex_TexelSize.zw * 0.5)) - 0.5) * 0.55;
                rgb = lerp(rgb, Overlay(saturate(rgb), n), _Grain);
                return float4(saturate(rgb), c.a);
            }
            ENDCG
        }
    }
}
