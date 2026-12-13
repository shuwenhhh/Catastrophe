Shader "Catastrophe/UI/Cat Cover Motion"
{
    Properties
    {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Blink ("Blink", Range(0,1)) = 0
        _Breath ("Breathing", Float) = 0
        _Ear ("Ear twitch", Float) = 0
        _BlinkInk ("Eyelash ink", Color) = (.016,.011,.008,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off Lighting Off ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float4 worldPosition:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex;
            fixed4 _Color, _TextureSampleAdd, _BlinkInk;
            float4 _ClipRect;
            float _Blink, _Breath, _Ear;
            v2f vert(appdata v)
            {
                v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition=v.vertex;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;
                return o;
            }
            float softRegion(float2 p,float2 center,float2 radii)
            {
                float2 q=(p-center)/radii;float a=saturate(1-dot(q,q));return a*a*a;
            }
            // Inverse deformation of the existing drawing. The outer eyelid
            // stays fixed; the iris closes into a thin, curved ink line. At
            // Blink=0 every pixel takes the exact original texture coordinate.
            float2 blinkEye(float2 p,float2 center,float2 radii,float closure,out float ink)
            {
                ink=0;
                float2 delta=p-center;
                const float c=.879f,s=-.477f;
                float2 q=float2(c*delta.x+s*delta.y,-s*delta.x+c*delta.y);
                if(closure<.0001 || abs(q.x)>=radii.x || abs(q.y)>=radii.y+14) return p;
                float side=saturate(1-q.x*q.x/(radii.x*radii.x));
                float eye=radii.y*sqrt(side);
                float outer=eye+12*side;
                if(abs(q.y)>=outer || outer<.001) return p;
                float arc=-4.5*side*closure;
                float y=q.y-arc;
                float aperture=eye*max(.025,1-closure);
                float sourceY=abs(y)<aperture ? abs(y)*eye/max(aperture,.001) :
                    eye+(abs(y)-aperture)*(outer-eye)/max(outer-aperture,.001);
                // Fade the small smile arc out at the boundary to keep the
                // white/dark coat boundary continuous while the lids close.
                sourceY=min(sourceY,outer);
                float mappedY=(y<0?-sourceY:sourceY);
                float edge=1-smoothstep(outer-3*side,outer,abs(q.y));
                q.y=lerp(q.y,mappedY,edge);
                ink=smoothstep(.84,1,closure)*(1-smoothstep(.65,1.65,abs(y)))*smoothstep(0,.2,side);
                return center+float2(c*q.x-s*q.y,s*q.x+c*q.y);
            }
            fixed4 frag(v2f i):SV_Target
            {
                // Coordinates refer to the original illustration, independent
                // of the device aspect ratio and the Canvas crop.
                float2 p=float2(i.uv.x*1672,(1-i.uv.y)*941);
                float2 originalPixel=p;
                float body=softRegion(p,float2(1280,550),float2(175,155));
                float head=softRegion(p,float2(1132,410),float2(140,130));
                p.y+=_Breath*(body*.95+head*.65);
                float ear=softRegion(p,float2(1163,276),float2(42,65));
                p.x+=_Ear*ear*2.2;p.y+=_Ear*ear*.65;
                float leftInk,rightInk;
                p=blinkEye(p,float2(1100,440),float2(30,28),_Blink,leftInk);
                p=blinkEye(p,float2(1197,387),float2(27,27),_Blink,rightInk);
                float2 displacement=p-originalPixel;
                float2 uv=i.uv+float2(displacement.x/1672,-displacement.y/941);
                fixed4 color=(tex2D(_MainTex,uv)+_TextureSampleAdd)*i.color;
                color.rgb=lerp(color.rgb,_BlinkInk.rgb,max(leftInk,rightInk));
                #ifdef UNITY_UI_CLIP_RECT
                color.a*=UnityGet2DClipping(i.worldPosition.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a-.001);
                #endif
                return color;
            }
            ENDCG
        }
    }
}
