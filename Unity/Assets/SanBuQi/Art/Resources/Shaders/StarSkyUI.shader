Shader "SanBuQi/StarSkyUI"
{
    Properties
    {
        _Stars ("Stars", 2D) = "black" {}
        _MainTex ("Sprite", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend One Zero

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Stars;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 low = float3(0.012, 0.016, 0.038);
                float3 high = float3(0.045, 0.062, 0.105);
                float3 sky = lerp(low, high, saturate(i.uv.y));
                float band = exp(-pow((i.uv.y - 0.58) / 0.16, 2.0));
                sky += float3(0.07, 0.08, 0.11) * band * 0.22;

                float2 driftNear = float2(_Time.y * 0.012, _Time.y * 0.0016);
                float2 driftFar = float2(_Time.y * -0.005, _Time.y * 0.0011);
                float nearStar = tex2D(_Stars, i.uv * 1.6 + driftNear).r;
                float farStar = tex2D(_Stars, i.uv * 2.8 + driftFar).r;
                sky += nearStar * float3(0.85, 0.9, 1.0);
                sky += farStar * 0.45;
                return fixed4(saturate(sky), 1);
            }
            ENDCG
        }
    }
}
