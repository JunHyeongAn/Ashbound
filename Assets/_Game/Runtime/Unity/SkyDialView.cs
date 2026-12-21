using Ashbound.Domain;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>분이 바뀔 때만 작은 픽셀 원판을 다시 그린다. 밤의 궤도는 자정을 지나 이어진다.</summary>
    internal sealed class SkyDialView
    {
        private const int W = 97, H = 51;
        private readonly Color32[] _pixels = new Color32[W*H];
        private readonly Texture2D _texture = new Texture2D(W,H,TextureFormat.RGBA32,false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        private int _minute = -1, _rise, _set;

        internal void Draw(Rect rect, int minute, int rise, int set)
        {
            if (_minute != minute || _rise != rise || _set != set)
            {
                _minute = minute; _rise = rise; _set = set;
                var dial = new SkyDial(minute,rise,set);
                var sun = new SunPath(minute,rise,set);
                float angle = (float)dial.Progress * Mathf.PI;
                int cx = Mathf.RoundToInt(48-37*Mathf.Cos(angle)), cy = Mathf.RoundToInt(8+34*Mathf.Sin(angle));
                Color horizon = Color.Lerp(new Color32(53,59,91,255),new Color32(190,218,193,255),(float)sun.Light);
                horizon = Color.Lerp(horizon,new Color32(242,159,98,255),(float)sun.Warmth);
                Color zenith = Color.Lerp(new Color32(28,28,52,255),new Color32(68,145,161,255),(float)sun.Light);
                for (int y=0;y<H;y++)
                for (int x=0;x<W;x++)
                {
                    int r=(x-48)*(x-48)+(y-2)*(y-2);
                    Color c = Color.clear;
                    if (r<=48*48 && y>=2)
                    {
                        c = Color.Lerp(horizon,zenith,y/48f);
                        if (!dial.Day && y>10 && (x*67+y*43)%313==0) c=new Color32(215,214,181,255);
                        int dx=x-cx,dy=y-cy;
                        if(dx*dx+dy*dy<=19 && (dial.Day || (dx-2)*(dx-2)+(dy-2)*(dy-2)>12))
                            c=dial.Day ? new Color32(255,224,129,255) : new Color32(230,232,203,255);
                        // 해와 달 앞의 먼 능선, 그 아래 가까운 물가를 두 층으로 나눈다.
                        if(y<7+Mathf.PingPong(x*.29f,7)) c=Color.Lerp(horizon,zenith,.55f);
                        if(y<5+Mathf.PingPong(x*.45f,5)) c=new Color32(47,67,62,255);
                        if(r>46*46 || y==2) c=x<48 ? new Color32(207,176,117,255) : new Color32(142,112,76,255);
                        if(r>42*42 && r<=46*46 && (x==48 || Mathf.Abs(Mathf.Abs(x-48)-(y-2))<=1))
                            c=new Color32(227,199,140,255);
                    }
                    _pixels[y*W+x]=c;
                }
                _texture.SetPixels32(_pixels); _texture.Apply(false);
            }
            GUI.DrawTexture(rect,_texture);
        }

        internal void Release() => Object.Destroy(_texture);
    }
}
