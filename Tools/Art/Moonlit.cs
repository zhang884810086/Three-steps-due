// Offline artist tool. Run from the project root with System.Drawing on Windows.
// All paths, textures and brush strokes are generated locally from the seed below.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using static System.Math;

class Moonlit
{
    const string Out="Unity/Assets/StreamingAssets/Scenery/";
    static readonly Random rand=new Random(12317);
    static Graphics g;
    static float R(float max=1) => (float)rand.NextDouble()*max;
    static Color C(int rgb,int a=255) => Color.FromArgb(a,rgb>>16,(rgb>>8)&255,rgb&255);
    static int Cap(double v)=>Max(0,Min(255,(int)v));
    static PointF P(float x,float y)=>new PointF(x,y);
    static void Poly(Color c, params PointF[] p) {using var b=new SolidBrush(c);g.FillPolygon(b,p);}
    static void Ell(Color c,float x,float y,float w,float h) {using var b=new SolidBrush(c);g.FillEllipse(b,x-w,y-h,w*2,h*2);}
    static void Line(Color c,float w,params PointF[] p){using var pen=new Pen(c,w);g.DrawLines(pen,p);}
    static void Rect(Color c,float x,float y,float w,float h){using var b=new SolidBrush(c);g.FillRectangle(b,x,y,w,h);}
    static void Grad(int a,int b,float y,float h) {
        using var brush=new LinearGradientBrush(P(0,y),P(0,y+h),C(a),C(b));
        g.FillRectangle(brush,0,y,1600,h);
    }
    static void Aura(int c,int a,float x,float y,float w,float h) {
        using var path=new GraphicsPath();
        path.AddEllipse(x-w,y-h,w*2,h*2);
        using var brush=new PathGradientBrush(path);
        brush.CenterColor=C(c,a);brush.SurroundColors=new[]{C(c,0)};
        brush.Blend=new Blend{Factors=new[]{0f,.07f,.29f,1}, Positions=new[]{0f,.32f,.63f,1}};
        g.FillPath(brush,path);
    }
    static Graphics Begin(Bitmap b,int scale) {
        var graph=Graphics.FromImage(b);
        graph.SmoothingMode=SmoothingMode.AntiAlias;
        graph.ScaleTransform(scale,scale);return graph;
    }
    static void Main() {Sky();Board();Title();Symbols();Jade();Frame();Orbit();}
    static void Sky() {
        using var image=new Bitmap(3200,1800);
        using(g=Begin(image,2)){
            Grad(0x061326,0x155367,0,355);
            Grad(0x155367,0x9bc6b2,355,235);
            Aura(0x41bfb9,138,1080,374,720,495);
            for(int i=0;i<1150;i++){
                float x=R(1600),y=R(435),r=.21f+R(.75f);
                if(i%27==0){Aura(0xffdf97,125,x,y,9,9);r=1.4f;}
                Ell(C(i%9==0?0xffd38b:0xd7f2ff,50+(int)R(170)),x,y,r,r);
            }
            const int mx=1040,my=248,mr=133;
            Aura(0xfbefbb,176,mx,my,427,421);
            Aura(0xfbf5b6,185,mx,my,191,191);
            using(var pen=new Pen(C(0xffdb8f,118),.8f)){
                foreach(int r in new[]{159,165,213}) g.DrawEllipse(pen,mx-r,my-r,r*2,r*2);
                for(int i=0;i<112;i++){
                    double t=PI*i/56;
                    float x=(float)Cos(t),y=(float)Sin(t),r=i%7==0?176:168;
                    g.DrawLine(pen,mx+165*x,my+165*y,mx+r*x,my+r*y);
                    if(i%14==0)Ell(C(0xffdd9f),mx+213*x,my+213*y,2.5f,2.5f);
                }
            }
            using(var moon=new LinearGradientBrush(P(mx,my-mr-1),P(mx,my+mr+1),C(0xfff9cf),C(0xf1ca82)))
                g.FillEllipse(moon,mx-mr,my-mr,2*mr,2*mr);
            using(var p=new GraphicsPath()){
                p.AddEllipse(mx-mr,my-mr,2*mr,2*mr);g.SetClip(p);
                for(int i=0;i<115;i++){
                    float x=mx-135+R(270),y=my-135+R(270),r=R(35);
                    for(int j=0;j<13;j++)Ell(C(0xd37949,4),x+R(r),y+R(r),R(r),R(r)*.55f);
                }
                g.ResetClip();
            }
            for(int i=0;i<52;i++){
                float x=R(1600),y=148+R(295),w=R(270)+35;
                for(int j=0;j<10;j++)Ell(C(0xffe6b2,4+(int)R(7)),x+R(w),y+R(23),R(w),R(3));
            }
            Ridge(430,118,0x579392,0xa9cab0,0,false);
            Ridge(478,170,0x347278,0x91b7a2,1,false);
            Ridge(516,224,0x175063,0x5c9c98,2,false);
            Ridge(543,252,0x10364b,0x39777a,3,true);
            for(int i=0;i<9;i++){
                float x=803+R(182),y=215+R(94),w=3+R(6);
                Line(C(0x0f303a,205),1.4f,P(x-w,y-3),P(x-w*.45f,y-2),P(x,y+1),P(x+w*.4f,y-3),P(x+w,y-5));
            }
            Grad(0x4a8887,0x061628,590,310);
            Aura(0xffde86,90,1020,614,356,205);
            for(int i=0;i<2700;i++){
                float y=R(306),x=R(1600);
                bool lit=Abs(x-1040)<R(160)+y*.35f;
                Ell(C(lit?0xffdb98:0xa3e7d8,(int)R(lit?119:52)),x,592+y,1+R(42),.25f+R(.7f));
            }
            NearBank(0,670,1); NearBank(1600,417,-1);
            Aura(0x031323,249,268,470,820,990);
            using(var haze=new LinearGradientBrush(P(-1,0),P(900,0),C(0x051322,248),C(0x051322,0))){
                haze.Blend=new Blend{Factors=new[]{0f,.09f,.25f,1}, Positions=new[]{0f,.44f,.62f,1}};
                g.FillRectangle(haze,0,0,900,900);
            }
            using(var edge=new LinearGradientBrush(P(0,735),P(0,901),C(0x041120,0),C(0x041120,221)))
                g.FillRectangle(edge,0,735,1600,165);
            Pine(1558,926,462,C(0x051621),-1);
            Pine(1620,947,600,C(0x061722),-1);
            for(int i=0;i<94;i++){
                float x=R(1600),y=R(900);
                if(x>160 && x<640)continue;
                float r=.42f+R(1.46f);
                Aura(0xffbd54,131,x,y,r*8,r*8); Ell(C(0xffda86,200),x,y,r,r);
            }
        }
        Grain(image,4);
        image.Save(Out+"Night.jpg",ImageFormat.Jpeg);
    }
    static void Ridge(int level,int amplitude,int tint,int mist,int seed,bool trees) {
        var path=new PointF[1603];float noise=0;
        for(int i=0;i<=1600;i++){
            noise=noise*.93f+R(7)-3.5f;
            float h=(float)(.45+.21*Cos(i*.019+seed*3.2)+.19*Sin(i*.038+seed)+.075*Sin(i*.092+seed*1.3)+.034*Cos(i*.24));
            float edge=Min(1,Abs(i-1040)/290f);
            float y=level-amplitude*(h*.71f+edge*.36f)+noise;
            path[i]=P(i,y);
        }
        path[1601]=P(1600,591);path[1602]=P(0,591);
        using var brush=new LinearGradientBrush(P(0,100),P(0,592),C(tint),C(mist));
        brush.Blend=new Blend{Factors=new[]{0f,.025f,.2f,1},Positions=new[]{0f,.4f,.73f,1}};
        g.FillPolygon(brush,path);
        for(int i=0;i<1600;i++){
            float y=path[i].Y;
            if(i%3==0){
                float dx=R(76)-38;
                Poly(C(0x082435,8),P(i,y),P(i+dx,y+R(102)),P(i+R(12),y+17));
            }
            if(trees && R()<.32){
                float h=3+R(18);
                Poly(C(tint,181),P(i-2,y+4),P(i,y-h),P(i+3,y+4));
            }
        }
        if(trees){
            int n=1295;for(int j=1296;j<1388;j++)if(path[j].Y<path[n].Y)n=j;
            Pagoda(n,path[n].Y+8);
        }
        for(int i=0;i<38;i++)Aura(0xc7e6c5,22,R(1600),level-24+R(64),R(422),R(27));
    }
    static void Pagoda(float x,float y){
        Color c=C(0x102e3c);
        for(int j=0;j<5;j++){
            float w=42-j*5; float h=y-j*19;
            Rect(c,x-w*.51f,h-19,w*1.02f,j==0?43:21);
            for(int k=-2;k<=2;k++)Rect(C(0xffc970,200),x+k*w*.17f-1,h-12,2,6);
            Poly(c,P(x-w,h-23),P(x-w*.68f,h-19),P(x-w*.35f,h-24),P(x,h-34),P(x+w*.35f,h-24),P(x+w*.68f,h-19),P(x+w,h-23),P(x+w*.76f,h-14),P(x-w*.76f,h-14));
        }
        Ell(c,x,y+22,50,18);
        for(int i=-68;i<=68;i++){
            float h=y+5+Abs(i)*.49f;
            Poly(c,P(x+i-4,h+4),P(x+i,h-R(20)),P(x+i+5,h+5));
        }
        Aura(0x467878,130,x,y+37,143,44);
        Line(c,1.7f,P(x,y-100),P(x,y-125)); Ell(c,x,y-115,3,3);
    }
    static void NearBank(float x,int n,int dir){
        for(int i=0;i<n;i++){
            float t=i/(float)n;
            float y=378+t*218+35*(float)Sin(t*15)+R(8);
            y=Min(y,574+R(12));if(t>.86f)y=590+(y-590)*(1-t)*7.14f;
            float pos=x+i*dir;
            Line(C(0x091f2b),2,P(pos,y),P(pos,690-t*100));
            if(i%9==0 && i<n-38)Pine(pos,y+8,8+R(96)*(1-t),C(0x091f2b),dir);
        }
    }
    static void Pine(float x,float y,float h,Color c,int dir){
        Poly(c,P(x-h*.029f,y),P(x+h*.029f,y),P(x+dir*h*.135f,y-h));
        for(int i=0;i<40;i++){
            float t=R(.86f)+.12f,bx=x+dir*h*t*.135f,by=y-t*h;
            float w=h*(1.1f-t)*(.09f+R(.38f))*(R()<.59?dir:-dir);
            var end=P(bx+w,by-h*.066f);
            Line(c,h*.008f,P(bx,by),P(bx+w*.62f,by-h*.012f),end);
            for(int j=0;j<26;j++)Ell(c,end.X-R(Abs(w)*.55f)*Sign(w),end.Y+R(h*.05f),h*.014f+R(h*.045f),h*.005f+R(h*.012f));
        }
    }
    static void Grain(Bitmap image,int amount){
        var bits=image.LockBits(new Rectangle(0,0,image.Width,image.Height),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
        byte[] p=new byte[bits.Stride*bits.Height];Marshal.Copy(bits.Scan0,p,0,p.Length);
        for(int i=0;i<p.Length;i+=4){
            int n=rand.Next(-amount,amount+1);
            for(int k=0;k<3;k++)p[i+k]=(byte)Cap(p[i+k]+n);
        }
        Marshal.Copy(p,0,bits.Scan0,p.Length);image.UnlockBits(bits);
    }
    static PointF At(float i,float j,float z=0) => P(400+(i-j)*49,236+(i+j-6)*26+z);
    static void Slab(float radius,float z,float depth,int top,int left,int right){
        float a=3-radius,b=3+radius;
        Poly(C(left),At(a,b,z),At(b,b,z),At(b,b,z+depth),At(a,b,z+depth));
        Poly(C(right),At(b,b,z),At(b,a,z),At(b,a,z+depth),At(b,b,z+depth));
        Poly(C(top),At(a,a,z),At(a,b,z),At(b,b,z),At(b,a,z));
    }
    static void Board(){
        using var img=new Bitmap(1600,1080);
        using(g=Begin(img,2)){
            Aura(0x031422,230,400,381,400,147);
            Slab(3.7f,39,9,0x28565a,0x0b2a35,0x071622);
            Slab(3.78f,36,4,0xffebae,0xd8a664,0x846543);
            Slab(3.76f,11,25,0x1f5963,0x15414f,0x0e2938);
            for(int k=0;k<7;k++){
                foreach(int sign in new[]{-1,1}){
                    float x=400+sign*(k+.5f)*52,y=456-(k+.5f)*52*26/49;
                    Line(C(0xbc995e,190),1,P(x-sign*21,y+10),P(x-sign*9,y+4),P(x,y+6),P(x+sign*9,y-6),P(x+sign*21,y-12));
                    Ell(C(0xffcf7c),x,y,2,2);
                }
            }
            Slab(3.8f,8,5,0xffdf96,0xeac785,0xb98142);
            Slab(3.84f,1,8,0x70a79c,0x25505b,0x183441);
            Slab(3.82f,0,1,0x173944,0x387372,0x0d2738);
            Slab(3.73f,-1,1,0xf7db91,0x907246,0x7a542c);
            Slab(3.70f,-1,1,0x214c51,0xb38853,0x896843);
            Slab(3.56f,-1,1,0xc59d6b,0xb38853,0x896843);
            Slab(3.54f,-1,1,0x091f2d,0x091f2d,0x091f2d);
            for(int i=0;i<7;i++)for(int j=0;j<7;j++){
                float z=-6;
                var a=At(i-.48f,j-.48f,z);var b=At(i-.48f,j+.48f,z);
                var c=At(i+.48f,j+.48f,z);var d=At(i+.48f,j-.48f,z);
                bool bright=(i+j)%2==0;
                Poly(C(bright?0x34656a:0x152f40),b,c,P(c.X,c.Y+5),P(b.X,b.Y+5));
                Poly(C(0x122b36),d,c,P(c.X,c.Y+5),P(d.X,d.Y+5));
                using var grad=new LinearGradientBrush(a,c,bright?C(0x58908a):C(0x30545e),bright?C(0x376468):C(0x1e3947));
                g.FillPolygon(grad,new[]{a,b,c,d});
                Line(C(0xaeffdb,106),1,b,a,d);
                Line(C(0x9cdbc4,76),1,b,c,d);
                for(int k=0;k<24;k++){
                    float u=i+R(.86f)-.43f,v=j+R(.86f)-.43f;
                    Line(C(0xe5ffe9,26),.55f,At(u,v,z),At(u+.02f,v+.062f,z));
                }
            }
            foreach(var q in new[]{P(4,2),P(1,3),P(5,5)}){
                float x=q.X,y=q.Y;
                Line(C(0x9bfce0,190),2,At(x-.34f,y-.34f,-6),At(x+.34f,y-.34f,-6),At(x+.34f,y+.34f,-6),At(x-.34f,y+.34f,-6),At(x-.34f,y-.34f,-6));
            }
            Aura(0x85e9c5,70,384,112,280,125);
            Grain(img,3);
        }
        img.Save(Out+"Board.png",ImageFormat.Png);
    }
    // Pressure and dry edges vary along each stroke of the title.
    static void Stroke(float weight,params float[] xy){
        int count=xy.Length/2;
        var pts=new PointF[count];
        for(int i=0;i<count;i++)pts[i]=P(xy[i*2],xy[i*2+1]);
        for(int j=0;j<120;j++){
            float f=R(2)-1;
            var ink=new PointF[count];
            for(int i=0;i<count;i++){
                var a=pts[Max(i-1,0)];var b=pts[Min(i+1,count-1)];
                float angle=(float)Atan2(b.Y-a.Y,b.X-a.X);
                float s=i==count-1?.20f:i==count-2?.83f:i==0?.30f:1;
                float jitter=f*weight*s*.5f;
                ink[i]=P(pts[i].X-(float)Sin(angle)*jitter+R(1.5f),pts[i].Y+(float)Cos(angle)*jitter+R(1.5f));
            }
            using var pen=new Pen(C(0xffedc2,Abs(f)>.8?35:115),R(1.2f)+.3f);
            g.DrawCurve(pen,ink,.38f);
        }
    }
    static void Title(){
        using var img=new Bitmap(1494,525);
        using(g=Begin(img,3)){
            g.TranslateTransform(7,6);
            Stroke(15,25,54,44,52,89,40,112,41,101,47);
            Stroke(13,30,92,48,90,78,83,96,84,80,90);
            Stroke(17,3,143,22,145,83,132,132,131,151,138,136,139);
            g.TranslateTransform(152,0);
            Stroke(12,76,11,84,22,79,48,76,70,74,77);
            Stroke(12,80,46,92,45,114,37,123,41,105,47);
            Stroke(12,36,50,41,60,42,79,44,87);
            Stroke(14,10,86,24,87,76,74,134,63,148,68,135,70);
            Stroke(12,42,101,38,111,26,125,10,136);
            Stroke(13,73,79,77,91,75,110,69,119,54,112);
            Stroke(11,101,83,112,86,128,97,133,108,121,104);
            Stroke(15,111,103,103,117,72,141,40,154,10,159);
            g.TranslateTransform(157,0);
            Stroke(11,4,66,17,66,47,56,60,57,48,62);
            Stroke(14,32,19,39,31,33,83,29,137,26,155);
            Stroke(10,33,75,21,95,4,115,-5,121);
            Stroke(9,32,78,44,83,55,95,47,93);
            Stroke(11,55,53,67,54,134,39,150,41,134,45);
            Stroke(12,69,23,75,34,75,75,74,111,72,115);
            Stroke(13,112,13,120,24,115,60,110,106,109,113);
            Stroke(8,75,72,85,72,107,66,114,67);
            Stroke(8,75,91,86,90,105,85,111,86);
            Stroke(12,48,119,62,119,122,105,149,104,161,109,146,110);
            Stroke(13,85,124,79,135,58,151,42,157);
            Stroke(14,112,120,129,126,148,142,151,151,142,146);
        }
        img.Save(Out+"Title.png",ImageFormat.Png);
    }
    static void Symbols(){
        using var img=new Bitmap(12*96,96);
        using(g=Begin(img,4)){
            var c=Color.White;
            void L(params float[] coords){
                var pts=new PointF[coords.Length/2];
                for(int i=0;i<pts.Length;i++)pts[i]=P(coords[i*2],coords[i*2+1]);
                using var p=new Pen(c,1.55f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
                g.DrawLines(p,pts);
            }
            void Ring(float x,float y,float r){using var p=new Pen(c,1.5f);g.DrawEllipse(p,x-r,y-r,2*r,2*r);}
            void Next()=>g.TranslateTransform(24,0);
            // play, book, cup, crystal, sliders, help, exit, rewind, next, save, pause, health
            Poly(c,P(6,3),P(21,12),P(6,21));Next();
            L(12,7,8,5,2,5,2,18,8,18,12,20,16,18,22,18,22,5,16,5,12,7,12,20);Next();
            L(6,4,18,4,17,12,15,15,12,16,9,15,7,12,6,4);L(6,6,2,6,3,10,7,12);L(18,6,22,6,21,10,17,12);L(12,16,12,20);L(8,21,16,21);Next();
            L(2,10,7,4,17,4,22,10,12,21,2,10,22,10);L(12,4,8,10,12,21,16,10,12,4);Next();
            L(3,7,7,7);Ring(10,7,2.5f);L(13,7,21,7);L(3,17,11,17);Ring(14,17,2.5f);L(17,17,21,17);Next();
            Ring(12,12,9);L(9,9,10,7,13,7,15,9,15,11,12,13,12,14);Ell(c,12,17,1,1);Next();
            L(11,3,4,3,4,21,11,21);L(10,12,22,12);L(17,7,22,12,17,17);Next();
            L(3,10,6,5,13,3,19,6,21,12,18,19,12,21,6,19);L(3,4,3,10,9,10);L(12,7,12,12,16,14);Next();
            L(9,5,16,12,9,19);Next();
            L(4,4,16,4,20,8,20,20,4,20,4,4);L(8,20,8,13,16,13,16,20);L(8,4,8,9,15,9,15,4);Next();
            Rect(c,6,4,4,16);Rect(c,14,4,4,16);Next();
            using var heart=new GraphicsPath();
            heart.AddBezier(12,21,-8,6,8,0,12,7);heart.AddBezier(12,7,16,0,32,6,12,21);
            g.FillPath(Brushes.White,heart);
        }
        img.Save(Out+"Symbols.png",ImageFormat.Png);
    }
    static void Jade(){
        using var img=new Bitmap(512,512);
        using(g=Begin(img,2)){
            Ell(C(0x065052),128,129,122,123);
            using var path=new GraphicsPath();
            path.AddEllipse(8,6,240,236);
            using var brush=new PathGradientBrush(path);
            brush.CenterPoint=P(113,79);
            brush.CenterColor=C(0x257a72);brush.SurroundColors=new[]{C(0x96f9c6)};
            brush.InterpolationColors=new ColorBlend{
                Colors=new[]{C(0x3a9786),C(0xbbf8ce),C(0x66dab3),C(0x2cb89f),C(0x11716b),C(0x2a9788)},
                Positions=new[]{0,.04f,.13f,.39f,.75f,1}};
            g.FillPath(brush,path);
            g.SetClip(path);
            Aura(0xcbffe3,190,144,185,104,69);
            for(int i=0;i<1000;i++){
                float x=R(256),y=R(256);
                Ell(C(0xd7ffd4,(int)R(15)),x,y,R(13),R(13));
            }
            using var gloss=new LinearGradientBrush(P(128,7),P(128,140),C(0xf1fffa,225),C(0xffffff,0));
            g.FillEllipse(gloss,21,9,205,123);
            Ell(C(0xffffff,185),75,43,16,6);
            Ell(C(0xffffff,218),53,58,5,5);
            using var rim=new Pen(C(0xe8fff3,225),3);
            g.DrawEllipse(rim,9,7,238,234);
        }
        img.Save(Out+"Jade.png",ImageFormat.Png);
    }
    // One board cell is 60 px. Frame opening is 21 cells; the rim is 1.78 cells.
    static void Frame(){
        using var img=new Bitmap(1474,1474);
        using(g=Begin(img,1)){
            void Rim(int x,int radius,int color){
                int r=radius*2,far=1474-x-r;
                using var p=new GraphicsPath();
                p.AddArc(x,x,r,r,180,90);p.AddArc(far,x,r,r,270,90);
                p.AddArc(far,far,r,r,0,90);p.AddArc(x,far,r,r,90,90);
                p.CloseFigure();
                using var brush=new SolidBrush(C(color));g.FillPath(brush,p);
            }
            Rim(4,40,0x0b1924); Rim(7,38,0xbc995c); Rim(10,36,0x244552);
            Rim(14,33,0x112b39); Rim(22,26,0x537578); Rim(24,24,0x091c2b);
            Rim(28,22,0xf7dc9f); Rim(31,20,0x102e3a);
            Rim(74,8,0x9a824f); Rim(77,7,0x2f6265); Rim(80,6,0x163642);
            Rim(90,4,0x071b26); Rim(95,3,0xc7a168); Rim(99,2,0xfde2a2); Rim(101,2,0x483627);
            for(int side=0;side<4;side++){
                g.ResetTransform();g.TranslateTransform(737,737);g.RotateTransform(side*90);g.TranslateTransform(-737,-737);
                Color gold=C(0xe8c487);Color bronze=C(0x9d8456);
                for(int i=0;i<2;i++){
                    Line(bronze,2,P(144,52),P(612,52),P(640,40),P(666,52),P(597,52));
                    Line(gold,2,P(636,61),P(690,61),P(708,49),P(677,49));
                    Line(gold,3,P(44,152),P(44,54),P(55,44),P(152,44),P(137,57),P(89,57),P(89,88),P(56,88),P(56,107));
                    Line(gold,3,P(56,72),P(72,72),P(72,56),P(56,56),P(56,125),P(44,144));
                    Ell(gold,162,52,4,4);Ell(gold,602,52,4,4);
                    g.TranslateTransform(1474,0);g.ScaleTransform(-1,1);
                }
                Poly(gold,P(737,33),P(767,52),P(737,71),P(707,52));
                Poly(C(0x225458),P(737,37),P(761,52),P(737,67),P(713,52));
                Poly(C(0x8ff2cd),P(737,41),P(755,52),P(737,63),P(719,52));
                Line(C(0x84a894,108),2,P(180,41),P(594,41));
                Line(C(0x84a894,108),2,P(880,41),P(1294,41));
            }
            g.ResetTransform();
            g.CompositingMode=CompositingMode.SourceCopy;
            Rect(Color.Transparent,107,107,1260,1260);
        }
        img.Save(Out+"Rim.png",ImageFormat.Png);
    }
    static void Orbit(){
        using var img=new Bitmap(720,720);
        using(g=Begin(img,2)){
            using var pen=new Pen(C(0xffdeaa,130),.8f);
            foreach(int radius in new[]{139,158,163}) g.DrawEllipse(pen,180-radius,180-radius,2*radius,2*radius);
            for(int i=0;i<120;i++){
                double t=PI*i/60;
                float x=(float)Sin(t),y=(float)Cos(t),r=i%10==0?153:149;
                g.DrawLine(pen,180+145*x,180+145*y,180+r*x,180+r*y);
                if(i%15==0){
                    Ell(C(0xffdf8d),180+163*x,180+163*y,2.5f,2.5f);
                    Aura(0xffd780,161,180+163*x,180+163*y,10,10);
                }
            }
        }
        img.Save(Out+"Orbit.png",ImageFormat.Png);
    }
}
