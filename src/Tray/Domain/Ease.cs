namespace Winfy.Tray.Domain
{
    /// <summary>Curvas de tempo, iguais às do protótipo.</summary>
    sealed class Ease
    {
        public static readonly Ease Out = new Ease(.2, .8, .2, 1),
            Spring = new Ease(.3, 1.5, .5, 1),
            Grow = new Ease(.25, 1.28, .45, 1),
            In = new Ease(.5, 0, .9, .4);
        readonly double x1,
            y1,
            x2,
            y2;

        public Ease(double x1, double y1, double x2, double y2)
        {
            this.x1 = x1;
            this.y1 = y1;
            this.x2 = x2;
            this.y2 = y2;
        }

        public double At(double x)
        {
            if (x <= 0)
                return 0;
            if (x >= 1)
                return 1;
            double low = 0,
                high = 1;
            for (int i = 0; i < 18; i++)
            {
                double s = (low + high) / 2;
                if (Curve(s, x1, x2) < x)
                    low = s;
                else
                    high = s;
            }
            return Curve((low + high) / 2, y1, y2);
        }

        static double Curve(double s, double a, double b)
        {
            double u = 1 - s;
            return 3 * u * u * s * a + 3 * u * s * s * b + s * s * s;
        }
    }

    /// <summary>Valor que anda até o destino. Uma mudança no meio do caminho parte de onde está.</summary>
    struct Glide
    {
        double from,
            to;
        int start,
            length;
        Ease ease;

        public Glide(double value)
        {
            from = to = value;
            start = length = 0;
            ease = null;
        }

        public double Target
        {
            get { return to; }
        }

        public void Go(double target, int now, int ms, Ease curve)
        {
            if (target == to)
                return;
            from = At(now);
            to = target;
            start = now;
            length = ms;
            ease = curve;
        }

        public bool Moving(int now)
        {
            return from != to && now - start < length;
        }

        public double At(int now)
        {
            return from == to || now - start >= length ? to : from + (to - from) * ease.At((now - start) / (double)length);
        }
    }
}
