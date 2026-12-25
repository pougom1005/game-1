// 그림의 투명도만 읽어 렌더러 색으로 빛을 더한다. 빛무리, 불티, 몸의 번쩍임이 함께 쓴다.
Shader "DarkFantasy/EnemyGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Boost ("Brightness", Range(0,4)) = 1.25
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        Blend One One, Zero One
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Frag
            #pragma target 2.0
            #pragma multi_compile_instancing
            #include "UnitySprites.cginc"
            half _Boost;
            half4 Frag(v2f i) : SV_Target
            {
                half a=tex2D(_MainTex,i.texcoord).a*i.color.a;
                return half4(i.color.rgb*a*_Boost,1);
            }
            ENDCG
        }
    }
}
