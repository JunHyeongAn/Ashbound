using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>숲 지도상의 지점은 마을과 같은 16 PPU 로컬 좌표를 쓴다.</summary>
    public sealed class ForestSettings : ScriptableObject
    {
        [SerializeField, Range(0,180)] private int _minutes = 15;
        [SerializeField] private Vector2 _ranger = new Vector2(-5, 1);
        [SerializeField] private Vector2 _herbalist = new Vector2(5, 1);
        [SerializeField] private Vector2 _exit = new Vector2(0, -3);
        [SerializeField, Range(.5f,1.25f)] private float _size = .9f;

        public int Minutes => Mathf.Clamp(_minutes, 0, 180);
        internal float Size => Mathf.Clamp(_size, .5f, 1.25f);
        internal Vector2 Point(int index) => index == 0 ? _ranger : index == 1 ? _herbalist : _exit;

        /// <summary>이정표가 다른 대상에 가려져 귀환하지 못하는 배치를 막는다.</summary>
        public bool Valid
        {
            get
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector2 point = Point(i);
                    if (!(Mathf.Abs(point.x) <= 7 && Mathf.Abs(point.y) <= 3.5f)) return false;
                    for (int j = 0; j < i; j++)
                        if (Vector2.Distance(point, Point(j)) < 1.5f) return false;
                }
                return true;
            }
        }
    }
}
