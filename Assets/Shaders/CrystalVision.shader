Shader "EscapeRoom/CrystalVision"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float edge = smoothstep(0.32, 0.7, length((uv - 0.5) * float2(1.1, 1.0)));
                float2 d = _MainTex_TexelSize.xy * 3.5;
                fixed4 sharp = tex2D(_MainTex, uv);
                fixed4 blurred = sharp * 0.2;
                blurred += tex2D(_MainTex, uv + float2(d.x,0)) * 0.1;
                blurred += tex2D(_MainTex, uv - float2(d.x,0)) * 0.1;
                blurred += tex2D(_MainTex, uv + float2(0,d.y)) * 0.1;
                blurred += tex2D(_MainTex, uv - float2(0,d.y)) * 0.1;
                blurred += tex2D(_MainTex, uv + d) * 0.1;
                blurred += tex2D(_MainTex, uv - d) * 0.1;
                blurred += tex2D(_MainTex, uv + float2(d.x,-d.y)) * 0.1;
                blurred += tex2D(_MainTex, uv + float2(-d.x,d.y)) * 0.1;
                fixed4 result = lerp(sharp, blurred, edge * 0.85);
                result.rgb = lerp(result.rgb, float3(0.6,0.56,0.76), edge * 0.2);
                return fixed4(result.rgb,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
