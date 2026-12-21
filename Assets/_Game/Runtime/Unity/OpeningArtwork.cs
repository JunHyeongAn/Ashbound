using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>첫 도착 전 세 장의 원본 픽셀 삽화. 고정 시드와 제한 팔레트로 재생성한다.</summary>
    internal static class OpeningArtwork
    {
        private const int W = 320, H = 180;
        private sealed class Canvas
        {
            private readonly Color32[] _pixels = new Color32[W * H];
            internal readonly System.Random Random;
            internal Canvas(int seed) { Random = new System.Random(seed); }
            internal void Pixel(int x, int y, Color32 c)
            { if (x >= 0 && x < W && y >= 0 && y < H) _pixels[(H - 1 - y) * W + x] = c; }
            internal void Rect(int x, int y, int w, int h, Color32 c)
            { for (int yy = Mathf.Max(0,y); yy < Mathf.Min(H,y+h); yy++) for (int xx = Mathf.Max(0,x); xx < Mathf.Min(W,x+w); xx++) Pixel(xx,yy,c); }
            internal void Sky(Color32 top, Color32 bottom)
            { for (int y=0;y<H;y++) Rect(0,y,W,1,Color32.Lerp(top,bottom,y/(float)(H-1))); }
            internal void Line(int x,int y,int xx,int yy,Color32 c,int width=1)
            {
                int count=Mathf.Max(Mathf.Abs(xx-x),Mathf.Abs(yy-y));
                if(count==0){Pixel(x,y,c);return;}
                for(int i=0;i<=count;i++) Rect(Mathf.RoundToInt(Mathf.Lerp(x,xx,i/(float)count)),Mathf.RoundToInt(Mathf.Lerp(y,yy,i/(float)count)),width,width,c);
            }
            internal void Poly(Color32 c, params Vector2Int[] points)
            {
                int low=H, high=0;
                foreach(var p in points){low=Mathf.Min(low,p.y);high=Mathf.Max(high,p.y);}
                var intersections=new System.Collections.Generic.List<float>();
                for(int y=Mathf.Max(0,low);y<Mathf.Min(H,high);y++)
                {
                    intersections.Clear();
                    for(int i=0;i<points.Length;i++)
                    {
                        var a=points[i];var b=points[(i+1)%points.Length];
                        if((a.y<=y&&b.y>y)||(b.y<=y&&a.y>y))
                            intersections.Add(a.x+(y-a.y)*(b.x-a.x)/(float)(b.y-a.y));
                    }
                    intersections.Sort();
                    for(int i=0;i+1<intersections.Count;i+=2)
                    {int x=Mathf.CeilToInt(intersections[i]);Rect(x,y,Mathf.FloorToInt(intersections[i+1])-x+1,1,c);}
                }
            }
            internal void Oval(int x,int y,int rx,int ry,Color32 c)
            {
                for(int j=-ry;j<=ry;j++)
                {int dx=Mathf.RoundToInt(rx*Mathf.Sqrt(Mathf.Max(0,1-j*j/(float)(ry*ry))));Rect(x-dx,y+j,dx*2+1,1,c);}
            }
            internal Texture2D Finish(string name)
            {
                var t=new Texture2D(W,H,TextureFormat.RGBA32,false){name=name,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                t.SetPixels32(_pixels);t.Apply(false,true);return t;
            }
        }
        private static Color32 C(int r,int g,int b)=>new Color32((byte)r,(byte)g,(byte)b,255);
        private static Vector2Int P(int x,int y)=>new Vector2Int(x,y);
        private static void House(Canvas c,int x,int y,int w,int h,Color32 wall,Color32 roof,bool ruin)
        {
            c.Rect(x,y,w,h,wall);
            c.Poly(roof,P(x-4,y+2),P(x+w/2,y-h/2),P(x+w+4,y+2));
            c.Line(x-4,y+2,x+w/2,y-h/2,C(78,64,61));
            c.Rect(x+w/2-3,y+h-10,6,10,C(13,18,24));
            for(int k=5;k<w-4;k+=12){c.Rect(x+k,y+6,4,6,C(16,20,25));c.Pixel(x+k+1,y+7,C(145,98,60));}
            // 처마 아래의 짙은 띠와 가로대를 같은 소실 방향으로 놓는다.
            c.Rect(x,y+2,w,2,Color32.Lerp(wall,C(16,22,29),.42f));
            for(int k=2;k<w-2;k+=8)
            {
                c.Line(x+k,y+4,x+k,y+h-1,Color32.Lerp(wall,roof,.56f));
                c.Pixel(x+k+1,y+5,Color32.Lerp(wall,C(200,166,115),.46f));
            }
            if(ruin){c.Poly(C(31,31,37),P(x+w-12,y-8),P(x+w+4,y-8),P(x+w+1,y+18));c.Line(x+3,y+4,x+w-4,y+h-4,C(22,24,29),2);}
        }
        private static void Person(Canvas c,int x,int y,int scale,Color32 cloak,Color32 hood,bool ghost)
        {
            c.Oval(x,y,5*scale,2*scale,C(16,23,28));
            c.Rect(x-3*scale,y-6*scale,2*scale,6*scale,C(20,22,26));
            c.Rect(x+scale,y-7*scale,2*scale,7*scale,C(20,22,26));
            c.Poly(cloak,P(x-3*scale,y-17*scale),P(x+3*scale,y-17*scale),P(x+5*scale,y-3*scale),P(x-5*scale,y-3*scale));
            c.Line(x-2*scale,y-15*scale,x-4*scale,y-5*scale,Color32.Lerp(cloak,C(131,138,139),.28f),scale);
            c.Oval(x,y-19*scale,3*scale,4*scale,hood);
            c.Rect(x-scale,y-19*scale,3*scale,2*scale,ghost?C(181,209,192):C(158,116,89));
            c.Line(x-2*scale,y-13*scale,x+2*scale,y-11*scale,Color32.Lerp(cloak,C(152,129,96),.5f),scale);
            c.Pixel(x+scale,y-11*scale,C(173,151,110));
            if(!ghost)c.Line(x+5*scale,y-16*scale,x+5*scale,y, C(77,65,54),scale);
        }
        private static Texture2D Fire()
        {
            var c=new Canvas(871);
            c.Sky(C(17,19,31),C(139,68,47));
            c.Oval(190,92,99,58,C(112,56,44));c.Oval(190,104,64,35,C(156,77,42));
            for(int i=0;i<37;i++)
            {
                int y=c.Random.Next(7,90),x=c.Random.Next(20,300);
                c.Oval(x,y,c.Random.Next(11,44),c.Random.Next(4,12),C(51+y/6,42+y/12,48));
            }
            c.Poly(C(31,29,36),P(0,91),P(42,65),P(76,91),P(117,64),P(162,89),P(208,65),P(267,83),P(319,70),P(320,180),P(0,180));
            for(int x=0;x<W;x+=c.Random.Next(14,25))
            {
                int h=c.Random.Next(18,43);House(c,x,112-h/2,c.Random.Next(17,25),h,C(61,43,44),C(38,29,35),false);
            }
            c.Rect(128,69,25,57,C(42,33,39));c.Poly(C(35,27,32),P(122,70),P(140,43),P(160,70));
            c.Rect(139,49,3,20,C(35,27,32));c.Rect(134,53,13,2,C(35,27,32));
            for(int i=0;i<62;i++)
            {
                int x=c.Random.Next(4,316),y=c.Random.Next(94,138),h=c.Random.Next(6,36);
                c.Poly(C(218,107,47),P(x-4,y),P(x-1,y-h/2),P(x+1,y-h),P(x+4,y-h/3),P(x+6,y));
                c.Poly(C(246,168,75),P(x-1,y),P(x+1,y-h/2),P(x+4,y));
            }
            c.Poly(C(22,24,30),P(0,147),P(55,134),P(104,151),P(156,143),P(237,152),P(320,135),P(320,180),P(0,180));
            c.Poly(C(48,39,40),P(122,180),P(151,145),P(172,145),P(211,180));
            Person(c,63,160,2,C(28,28,33),C(35,32,37),false);
            Person(c,87,155,1,C(46,36,37),C(47,35,37),false);
            for(int i=0;i<160;i++){int x=c.Random.Next(W),y=c.Random.Next(15,150);c.Pixel(x,y,i%4==0?C(232,157,73):C(105,72,63));}
            return c.Finish("Opening - the great fire");
        }
        private static Texture2D Hunger()
        {
            var c=new Canvas(921);c.Sky(C(40,47,54),C(117,104,88));
            c.Oval(236,38,16,16,C(139,131,105));
            c.Poly(C(54,58,61),P(0,94),P(55,59),P(108,85),P(170,66),P(222,95),P(289,61),P(320,85),P(320,180),P(0,180));
            c.Rect(0,105,W,75,C(61,57,53));
            for(int i=0;i<320;i++){int y=c.Random.Next(106,180);c.Rect(c.Random.Next(W),y,c.Random.Next(1,6),1,C(80,70,61));}
            House(c,10,84,58,45,C(83,72,63),C(43,42,44),true);
            House(c,65,95,40,30,C(73,69,62),C(43,42,43),true);
            House(c,240,78,64,48,C(78,70,62),C(39,43,46),true);
            c.Line(14,133,100,140,C(30,34,35),3);
            for(int x=16;x<105;x+=13)c.Rect(x,124,3,17,C(32,36,37));
            c.Poly(C(99,83,68),P(107,180),P(147,114),P(185,114),P(260,180));
            for(int i=0;i<180;i++){int y=c.Random.Next(119,H);int x=c.Random.Next(133,230);c.Rect(x,y,c.Random.Next(1,5),1,C(83,72,63));}
            Person(c,144,141,1,C(75,78,73),C(42,45,48),false);
            Person(c,173,151,2,C(71,62,57),C(40,42,43),false);
            Person(c,188,155,1,C(102,84,69),C(57,49,47),false);
            Person(c,218,166,2,C(47,63,64),C(38,47,49),false);
            c.Oval(44,158,17,5,C(36,39,39));c.Rect(32,146,24,12,C(75,64,53));
            c.Line(33,146,55,146,C(109,89,65),2);c.Rect(41,147,2,10,C(42,40,37));
            return c.Finish("Opening - the hungry road");
        }
        private static Texture2D GhostRoad()
        {
            var c=new Canvas(707);c.Sky(C(15,24,36),C(56,78,83));
            c.Oval(244,34,18,18,C(105,137,137));c.Oval(250,30,17,17,C(28,44,55));
            c.Poly(C(34,52,59),P(0,85),P(46,68),P(110,92),P(176,63),P(233,81),P(320,62),P(320,180),P(0,180));
            c.Rect(0,106,W,74,C(29,52,59));
            c.Poly(C(74,91,89),P(99,180),P(145,108),P(164,92),P(177,92),P(183,113),P(240,180));
            for(int i=0;i<480;i++){int x=c.Random.Next(W),y=c.Random.Next(107,H);c.Rect(x,y,c.Random.Next(2,12),1,C(40+y/18,66+y/17,69+y/20));}
            for(int k=0;k<5;k++)
            {
                int y=107+k*13,x=170+k*2,scale=k>2?2:1;
                Person(c,x,y,scale,C(75+k*8,103+k*7,106+k*7),C(71+k*6,101+k*8,104+k*7),true);
            }
            for(int i=0;i<7;i++)
            {
                int x=i<4?6+i*24:258+(i-4)*25, y=116+c.Random.Next(12,32);
                c.Rect(x,y-48,4,48,C(19,32,39));c.Line(x+2,y-28,x-14,y-51,C(19,32,39),2);
                c.Line(x+2,y-34,x+17,y-55,C(19,32,39),2);
            }
            c.Rect(104,128,8,20,C(39,52,53));c.Poly(C(57,70,68),P(103,128),P(108,121),P(113,128));c.Line(106,133,110,133,C(129,145,129));
            for(int i=0;i<16;i++){int x=c.Random.Next(W),y=c.Random.Next(83,140);c.Rect(x,y,c.Random.Next(13,45),1,C(65,90,92));}
            return c.Finish("Opening - the dead return");
        }
        /// <summary>각 장마다 독립 텍스처를 만들며 호출자가 파괴한다.</summary>
        internal static Texture2D[] Create()=>new[]{Fire(),Hunger(),GhostRoad()};
    }
}
