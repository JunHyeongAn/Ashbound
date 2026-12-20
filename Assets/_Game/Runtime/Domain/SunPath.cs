using System;

namespace Ashbound.Domain
{
    /// <summary>그래픽 엔진과 무관한 일조량과 높이 1당 그림자 변위다.</summary>
    public readonly struct SunPath
    {
        /// <summary>박명을 포함한 밝기. 밤 0, 한낮 1.</summary>
        public readonly double Light;
        /// <summary>해가 지평선에 가까울 때의 노을 가중치다.</summary>
        public readonly double Warmth;
        /// <summary>일출과 일몰에 부드럽게 사라지는 직사광 가중치다.</summary>
        public readonly double Direct;
        /// <summary>오전에는 오른쪽, 오후에는 왼쪽으로 투영한다.</summary>
        public readonly double X;
        /// <summary>탑다운 시점에서 태양 반대편인 아래쪽으로 투영한다.</summary>
        public readonly double Y;

        /// <summary>하루 안의 분과 일출·일몰 시각(시)을 받아 연속적인 태양 궤적을 구한다.</summary>
        public SunPath(double minute, int sunrise, int sunset)
        {
            if (sunrise < 2 || sunset > 22 || sunset <= sunrise)
                throw new ArgumentOutOfRangeException(nameof(sunrise));
            double hour = minute / 60;
            double edge = Math.Min(hour - sunrise, sunset - hour);
            Light = Smooth((edge + 1) / 2);
            Warmth = Smooth(1 - Math.Abs(edge) / 1.5);
            Direct = Smooth(edge / 1.25);
            double angle = Math.PI * Math.Max(0, Math.Min(1, (hour - sunrise) / (sunset - sunrise)));
            double elevation = Math.Sin(angle);
            X = 1.25 * Math.Cos(angle) / (.65 + elevation);
            Y = -.22 - .45 * (1 - elevation);
        }

        private static double Smooth(double t)
        {
            t = Math.Min(1, Math.Max(0, t));
            return t * t * (3 - 2 * t);
        }
    }
}
