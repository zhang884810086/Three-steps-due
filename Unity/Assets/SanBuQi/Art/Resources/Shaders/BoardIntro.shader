Shader "SanBuQi/BoardIntro"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Cells ("Cells", 2D) = "black" {}
        _Progress ("Progress", Range(0, 1)) = 1
        _Mode ("Mode", Float) = 0
        _MapSize ("Map Size", Vector) = (21, 21, 0, 0)
        _Units ("Units", Vector) = (24.56, 24.56, 0, 0)
        _Center ("Center", Vector) = (11, 11, 0, 0)
        _Floor ("Floor", Color) = (0.34, 0.50, 0.54, 1)
        _FloorDeep ("Floor Deep", Color) = (0.30, 0.45, 0.49, 1)
        _Wall ("Wall", Color) = (0.11, 0.16, 0.18, 1)
        _Lip ("Lip", Float) = 0.78
        _HintDir ("Hint Dir", Float) = 0
        _HintShow ("Hint Show", Float) = 0
        _HintAlpha ("Hint Alpha", Float) = 0
        _Opacity ("Opacity", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "IgnoreProjector"="True"
            "CanUseSpriteAtlas"="True"
            "PreviewType"="Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            sampler2D _Cells;
            float _Progress;
            float _Mode;
            float4 _MapSize;
            float4 _Units;
            float4 _Center;
            float4 _Floor;
            float4 _FloorDeep;
            float4 _Wall;
            float _Lip;
            float _HintDir;
            float _HintShow;
            float _HintAlpha;
            float _Opacity;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color;
                return o;
            }

            float Hash(int x, int y)
            {
                uint n = (uint)(x * 374761393 + y * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                return (n & 255u) / 255.0;
            }

            float Rounded(float x, float y, float halfX, float halfY, float radius)
            {
                float qx = abs(x) - (halfX - radius);
                float qy = abs(y) - (halfY - radius);
                float outside = sqrt(max(qx, 0.0) * max(qx, 0.0) + max(qy, 0.0) * max(qy, 0.0));
                return outside + min(max(qx, qy), 0.0) - radius;
            }

            float Inset(float x, float y, float left, float right, float bottom, float top)
            {
                return min(min(x - left, right - x), min(y - bottom, top - y));
            }

            // 0 墙，1 空地，2 滑格，3 真提示，4 假提示。地图外算墙。真假只影响箭头方向，框和箭头的颜色相同。
            float CellKind(float cx, float cy)
            {
                float column = cx - 1.0;
                float row = _MapSize.y - cy;
                if (column < 0.0 || row < 0.0 || column >= _MapSize.x || row >= _MapSize.y) return 0.0;
                float2 uv = float2((column + 0.5) / _MapSize.x, (row + 0.5) / _MapSize.y);
                return tex2Dlod(_Cells, float4(uv, 0.0, 0.0)).r * 255.0;
            }

            float3 Wood(float wx, float wy, float table)
            {
                float grain = 0.94 + 0.06 * sin(wy * 16.0 + sin(wx * 2.2));
                float3 wood = float3(0.12, 0.072, 0.048) * grain;
                float rim = saturate(1.0 - abs(table) * 7.0);
                return lerp(wood, float3(0.40, 0.24, 0.13), rim * 0.9);
            }

            float3 Frame(float wx, float wy, float outer)
            {
                float across = saturate(outer);
                float metal = lerp(0.38, 1.08, across);
                if (across > 0.28 && across < 0.48) metal *= 0.72;
                if (wy > _MapSize.y * 0.5) metal += 0.06;
                float3 color = float3(0.24, 0.18, 0.13) * metal;
                if (across > 0.78)
                {
                    float band = saturate((across - 0.78) / 0.22);
                    float3 gold = float3(0.92, 0.66, 0.32) * lerp(0.7, 1.15, band);
                    color = lerp(color, gold, 0.92);
                }
                float corner = min(min(wx + 0.5, _MapSize.x + 1.5 - wx), min(wy + 0.5, _MapSize.y + 1.5 - wy));
                if (corner < 1.15) color = lerp(color, float3(0.98, 0.78, 0.42), saturate(1.15 - corner) * 0.35);
                return color;
            }

            float Ambient(int cx, int cy, float lx, float ly)
            {
                float shade = 1.0;
                if (CellKind(cx, cy + 1) < 0.5 && ly > 0.22) shade *= lerp(1.0, 0.86, (ly - 0.22) / 0.28);
                if (CellKind(cx, cy - 1) < 0.5 && ly < -0.22) shade *= lerp(1.0, 0.90, (-ly - 0.22) / 0.28);
                if (CellKind(cx - 1, cy) < 0.5 && lx < -0.22) shade *= lerp(1.0, 0.88, (-lx - 0.22) / 0.28);
                if (CellKind(cx + 1, cy) < 0.5 && lx > 0.22) shade *= lerp(1.0, 0.88, (lx - 0.22) / 0.28);
                return shade;
            }

            float SdBox(float2 p, float2 halfSize)
            {
                float2 d = abs(p) - halfSize;
                return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0);
            }

            float SdTriangle(float2 p, float2 a, float2 b, float2 c)
            {
                float2 e0 = b - a, e1 = c - b, e2 = a - c;
                float2 v0 = p - a, v1 = p - b, v2 = p - c;
                float2 pq0 = v0 - e0 * saturate(dot(v0, e0) / dot(e0, e0));
                float2 pq1 = v1 - e1 * saturate(dot(v1, e1) / dot(e1, e1));
                float2 pq2 = v2 - e2 * saturate(dot(v2, e2) / dot(e2, e2));
                float s = sign(e0.x * e2.y - e0.y * e2.x);
                float2 d = min(min(
                    float2(dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                    float2(dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                    float2(dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
                return -sqrt(d.x) * sign(d.y);
            }

            // 与 GameEngine.ShownHint 同一公式。格子坐标是地图坐标，不是世界坐标。
            float3 HintMark(float3 stone, float lx, float ly, int cx, int cy, float kind)
            {
                float diamond = abs(lx) + abs(ly);
                float ring = abs(diamond - 0.37) - 0.032;
                float edge = max(fwidth(diamond), 0.0008);
                float ink = saturate(0.5 - (ring - 0.012) / edge);
                float goldLine = saturate(0.5 - ring / edge);
                stone = lerp(stone, float3(0.22, 0.12, 0.05), ink);
                stone = lerp(stone, float3(1.0, 0.78, 0.34), goldLine);
                if (_HintShow < 0.5 || _HintAlpha < 0.01) return stone;

                int real = (int)floor(_HintDir + 0.5);
                int cellY = (int)_MapSize.y + 1 - cy;
                int sum = cx + cellY;
                int parity = sum - (sum / 2) * 2;
                int shown = real;
                if (kind > 3.5) shown = (real + 1 + parity) % 4;
                float ax = lx;
                float ay = ly;
                if (shown == 1) { ax = -lx; ay = -ly; }
                else if (shown == 2) { ax = ly; ay = -lx; }
                else if (shown == 3) { ax = -ly; ay = lx; }
                float2 p = float2(ax, ay) / 0.60;
                float head = SdTriangle(p, float2(0.0, 0.42), float2(-0.36, 0.02), float2(0.36, 0.02));
                float shaft = SdBox(p - float2(0.0, -0.20), float2(0.13, 0.22));
                float sd = min(head, shaft);
                float aa = max(fwidth(sd), 0.0008);
                float rim = saturate(0.5 - (sd - 0.055) / aa);
                float fill = saturate(0.5 - (sd + 0.028) / aa);
                float3 marked = lerp(float3(0.12, 0.08, 0.05), float3(1.0, 0.70, 0.30), fill);
                stone = lerp(stone, marked, max(rim, fill) * _HintAlpha);
                return stone;
            }

            float3 Court(float wx, float wy)
            {
                int cx = (int)floor(wx + 0.5);
                int cy = (int)floor(wy + 0.5);
                float lx = wx - cx;
                float ly = wy - cy;
                float kind = CellKind(cx, cy);
                float vein = 0.5 + 0.5 * sin(wx * 0.7 + sin(wy * 0.45));
                float span = max(abs(lx), abs(ly)) * 2.0;
                float3 stone = lerp(_Floor.rgb, _FloorDeep.rgb, span * span);
                stone *= 0.98 + vein * 0.05 + (Hash(cx, cy) - 0.5) * 0.035;
                float joint = 0.5 - max(abs(lx), abs(ly));
                if (joint < 0.03) stone *= lerp(0.7, 1.0, joint / 0.03);
                stone *= Ambient(cx, cy, lx, ly);
                if (kind > 0.5)
                {
                    if (kind > 1.5 && kind < 2.5)
                    {
                        float streak = 0.5 + 0.5 * sin((lx + ly) * 20.0);
                        stone = lerp(stone, float3(0.58, 0.90, 0.86), 0.52);
                        stone = lerp(stone, float3(0.86, 1.0, 0.97), streak * 0.16);
                    }
                    else if (kind > 2.5)
                        stone = HintMark(stone, lx, ly, cx, cy, kind);
                    return stone;
                }

                float side = Rounded(lx - 0.07, ly + 0.08, 0.4, 0.4, 0.1);
                float top = Rounded(lx + 0.02, ly - 0.05, 0.34, 0.34, 0.1);
                if (side > 0.0 && top > 0.0) return stone * 0.72;
                float3 block = lerp(_Wall.rgb, _Floor.rgb, 0.1);
                if (top <= 0.0)
                {
                    float face = saturate(-top * 10.0);
                    float hilite = saturate(0.45 + (-lx + ly) * 1.3);
                    float shade = lerp(lerp(0.55, 1.35, hilite), 1.0, face);
                    return block * shade * (1.05 + Hash(cx * 3, cy * 5) * 0.12);
                }
                return block * 0.38;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float wx = _Center.x + (i.texcoord.x - 0.5) * _Units.x;
                float wy = _Center.y + (i.texcoord.y - 0.5) * _Units.y;
                float dx = wx - _Center.x;
                float dy = wy - _Center.y;
                float halfX = (_MapSize.x + 2.0) * 0.5 + _Lip * 0.86;
                float halfY = (_MapSize.y + 2.0) * 0.5 + _Lip * 0.86;
                float table = Rounded(dx, dy, halfX, halfY, 0.62);
                float3 color = 0.0;
                float alpha = 0.0;
                if (table <= 0.03)
                {
                    float outer = Inset(wx, wy, -0.5, _MapSize.x + 1.5, -0.5, _MapSize.y + 1.5);
                    float inner = Inset(wx, wy, 0.5, _MapSize.x + 0.5, 0.5, _MapSize.y + 0.5);
                    if (outer <= 0.0)
                    {
                        color = Wood(wx, wy, table);
                        float shadow = saturate(1.0 + outer * 2.8);
                        color *= 1.0 - shadow * 0.5;
                    }
                    else if (inner <= 0.0)
                        color = Frame(wx, wy, outer);
                    else
                    {
                        color = Court(wx, wy);
                        if (inner < 0.16) color *= lerp(0.62, 1.0, inner / 0.16);
                    }

                    float lamp = exp(-((wx - _MapSize.x * 0.32) * (wx - _MapSize.x * 0.32) + (wy - _MapSize.y * 0.78) * (wy - _MapSize.y * 0.78)) / 90.0);
                    color *= 0.94 + lamp * 0.1;
                    color.r = min(color.r + lamp * 0.03, 1.0);
                    color.g = min(color.g + lamp * 0.02, 1.0);
                    alpha = saturate(0.55 - table * 10.0);
                }

                float4 c = float4(saturate(color), alpha) * i.color;
                float revealFront = lerp(-0.08, 1.08, _Progress);
                float reveal = smoothstep(i.texcoord.x, i.texcoord.x + 0.07, revealFront);
                float revealRim = saturate(1.0 - abs(i.texcoord.x - revealFront) / 0.045);
                float rows = 16.0;
                float y = (1.0 - i.texcoord.y) * rows;
                float wave = sin(y * 1.5707963);
                float staggerFront = _Progress * (rows + 3.4);
                float staggerLead = staggerFront - y - wave * 0.9;
                float stagger = saturate(staggerLead / 1.85);
                stagger = stagger * stagger * (3.0 - 2.0 * stagger);
                float staggerRim = saturate(1.0 - abs(staggerLead) / 0.75);
                float shown = lerp(reveal, stagger, _Mode);
                float rim = lerp(revealRim, staggerRim, _Mode) * (1.0 - shown);
                c.rgb += rim * float3(1.0, 0.8, 0.42) * c.a;
                c.a *= shown;
                c.rgb *= c.a;
                c.rgb *= _Opacity;
                c.a *= _Opacity;
                return c;
            }
            ENDCG
        }
    }
}
