// 공격의 궤적. 판정 범위와 같은 크기의 사각형 안에 휩쓰는 검광, 뻗는 섬광, 퍼지는 충격파를 그린다.
Shader "DarkFantasy/EnemySlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        // x 모양(0 검광, 1 섬광, 2 원형 충격파, 3 사각 충격파), y 검광의 반각(라디안), z 휘두르는 방향, w 진행률
        _Slash ("Slash", Vector) = (0,1,1,0)
        // xy 픽셀 수, z 갈퀴 자국 수, w 흩어 놓는 값
        _Grid ("Grid", Vector) = (64,64,1,0)
        // 1이면 가운데 섬광과 하얀 심지를 줄여 번쩍이지 않게 한다
        _Calm ("Calm", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha, Zero One
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnitySprites.cginc"
            float4 _Slash,_Grid;
            float _Calm;

            float Hash(float2 p) { return frac(sin(dot(p,float2(12.9898,78.233)))*43758.547); }
            float Noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }

            // x 색이 있는 빛, y 하얗게 달아오른 심지
            float2 Arc(float2 d,float t)
            {
                float r=length(d),side=atan2(d.y,d.x)*_Slash.z/_Slash.y;
                if (r>1 || abs(side)>1) return 0;
                bool full=_Slash.y>3.1;
                // 뒤에서 앞으로 빠르게 휩쓸고, 지나간 자리는 꼬리부터 흩어진다.
                float along=(1-side)*.5,head=saturate(t/.38)*1.08,behind=head-along;
                if (behind<0) return 0;
                float gone=saturate((t-.3)/.7);
                float tail=saturate(1-behind*(.55+gone*1.6))*(1-gone*gone);
                float thick=(_Grid.z>1?.8:.52)*(full?.85:sqrt(saturate(1-side*side)))*lerp(.45,1,tail);
                float x=saturate((r-(1-thick))/max(thick,.001));
                if (x<=0) return 0;
                if (_Grid.z>1)
                {
                    // 갈퀴는 나란한 여러 줄로 찢는다.
                    float lane=abs(frac(x*_Grid.z)-.5)*2;
                    x=saturate(1.25-lane*1.35)*(.75+.25*x);
                }
                float streak=Noise(float2(r*26,along*3+_Grid.w));
                float glow=x*x*tail*lerp(1,streak*1.6,.55);
                float core=smoothstep(.7,.92,x)*smoothstep(.25,.8,tail);
                float tip=saturate(1-behind*9)*smoothstep(.2,.7,x)*(1-gone);
                return float2(glow*1.25+tip,saturate(core+tip*.8));
            }

            float2 Beam(float2 uv,float t)
            {
                float y=abs(uv.y-.5)*2,head=saturate(t/.22);
                if (uv.x>head) return 0;
                float gone=saturate((t-.2)/.8);
                float wide=sqrt(saturate(uv.x*5))*saturate((head-uv.x)*4+gone*.3)*(1-gone);
                float x=saturate(1-y/max(wide,.001));
                float streak=Noise(float2(uv.x*7-t*14,uv.y*18+_Grid.w));
                return float2(x*lerp(1,streak*1.7,.5)*1.3,smoothstep(.55,.8,x)*(1-gone*.7));
            }

            float2 Shock(float2 d,float t,bool box)
            {
                float r=box?max(abs(d.x),abs(d.y)):length(d);
                if (r>1) return 0;
                float out1=1-(1-t)*(1-t)*(1-t),fade=1-t*t;
                float ring=saturate(1-abs(r-out1*.94)/(.05+.22*(1-t)));
                // 가운데에서 터진 빛과 사방으로 뻗는 줄기
                float a=atan2(d.y,d.x);
                float ray=Noise(float2(a*6+_Grid.w,_Grid.w));
                ray=smoothstep(.52,.85,ray)*saturate(1-r/max(out1,.01))*saturate(r*4)*(1-.68*_Calm);
                float blast=saturate(1-r/(.75*(1-t)+.01))*saturate(1-t*2.2)*(1-_Calm);
                float floor1=saturate(1-r/max(out1,.01))*.22;
                return float2((ring*ring*1.2+ray*1.1+blast*1.3+floor1)*fade,saturate(smoothstep(.6,.95,ring)*(1-t)+smoothstep(.35,.8,blast)));
            }

            float4 Frag(v2f i) : SV_Target
            {
                // 화면의 도트 크기에 맞춰 끊는다.
                float2 uv=(floor(i.texcoord*_Grid.xy)+.5)/_Grid.xy,d=uv*2-1;
                float t=saturate(_Slash.w);
                float2 lit=_Slash.x<.5?Arc(d,t):_Slash.x<1.5?Beam(uv,t):Shock(d,t,_Slash.x>2.5);
                lit.y*=1-.7*_Calm;
                lit=floor(saturate(lit)*7+.5)/7;
                float3 color=i.color.rgb*lit.x*1.15+lit.y*(.55+.45*i.color.rgb);
                // 조금은 바닥을 가려 밝은 지형에서도 모양이 보인다.
                return float4(color,saturate(lit.x*.35+lit.y*.5))*i.color.a;
            }
            ENDCG
        }
    }
}
