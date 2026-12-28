namespace Winfy.Taskbar.Domain
{
    /// <summary>
    /// Valor que desliza até o destino com a mesma curva e duração dos botões da barra de tarefas (333 ms, medido na tela).
    /// </summary>
    struct Slide
    {
        const int Length = 333;
        double from,
            to;
        int start;

        public Slide(double value)
        {
            from = to = value;
            start = 0;
        }

        public double Target
        {
            get { return to; }
        }

        public void Go(double target, int now, int delay)
        {
            if (target == to)
                return;
            from = At(now);
            to = target;
            start = now + delay;
        }

        public bool Moving(int now)
        {
            return from != to && now - start < Length;
        }

        public double At(int now)
        {
            double x = (now - start) / (double)Length;
            if (from == to || x >= 1)
                return to;
            return x <= 0 ? from : from + (to - from) * Ease(x);
        }

        // cubic-bezier(.55, .55, 0, 1): acha o ponto da curva naquele tempo por aproximação.
        static double Ease(double x)
        {
            double low = 0,
                high = 1;
            for (int i = 0; i < 18; i++)
            {
                double s = (low + high) / 2,
                    u = 1 - s;
                if (3 * u * u * s * .55 + s * s * s < x)
                    low = s;
                else
                    high = s;
            }
            double p = (low + high) / 2,
                q = 1 - p;
            return 3 * q * q * p * .55 + 3 * q * p * p + p * p * p;
        }
    }
}
