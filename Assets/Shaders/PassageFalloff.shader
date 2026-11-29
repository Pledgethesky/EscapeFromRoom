Shader "EscapeRoom/PassageFalloff"
{
    Properties { _MainTex("Texture",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) _FadeStart("Darkness begins",Float)=3.6 _FadeEnd("Darkness ends",Float)=6 }
    SubShader
    {
        Tags {"RenderType"="Opaque"}
        CGPROGRAM
        #pragma surface surf Lambert
        sampler2D _MainTex; fixed4 _Color; float _FadeStart,_FadeEnd;
        struct Input { float2 uv_MainTex; float3 worldPos; };
        void surf(Input i,inout SurfaceOutput o) {fixed3 c=tex2D(_MainTex,i.uv_MainTex).rgb*_Color.rgb;float darkness=smoothstep(_FadeStart,_FadeEnd,i.worldPos.z);o.Albedo=c*(1-darkness);o.Alpha=1;}
        ENDCG
    }
    Fallback "Diffuse"
}
