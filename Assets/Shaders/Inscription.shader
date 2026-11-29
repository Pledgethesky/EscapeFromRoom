Shader "EscapeRoom/Inscription"
{
    Properties { _MainTex ("Approved inscription", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) _Monochrome ("Monochrome", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color; float _Monochrome;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);return o;}
            fixed4 frag(v2f i):SV_Target
            {
                fixed3 c=tex2D(_MainTex,i.uv).rgb;
                float brightness=dot(c,float3(.299,.587,.114));
                float edge=min(min(i.uv.x,i.uv.y),min(1-i.uv.x,1-i.uv.y));
                float mask=smoothstep(.30,.57,brightness)*smoothstep(.02,.045,edge);
                return fixed4(lerp(c,brightness.xxx,_Monochrome)*1.5*_Color.rgb,mask*_Color.a);
            }
            ENDCG
        }
    }
}
