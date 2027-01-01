using System;

namespace Chess.Rules
{
    /// <summary>A chess clock. Each side has its own time and gets a few seconds back for every move.</summary>
    public sealed class Clock
    {
        private double white, black;

        public Clock(double seconds, double bonus = 0)
        {
            white = black = seconds;
            Bonus = bonus;
            Unlimited = seconds <= 0;
        }

        public double Bonus { get; }

        public bool Unlimited { get; }

        public double Left(bool whiteSide) => whiteSide ? white : black;

        /// <summary>Takes time from one side. Returns true when that side has none left.</summary>
        public bool Run(bool whiteSide, double seconds)
        {
            if (Unlimited) return false;
            if (whiteSide) white = Math.Max(0, white - seconds);
            else black = Math.Max(0, black - seconds);
            return Left(whiteSide) <= 0;
        }

        public void Moved(bool whiteSide)
        {
            if (Unlimited) return;
            if (whiteSide) white += Bonus;
            else black += Bonus;
        }

        /// <summary>Minutes and seconds, with tenths in the last ten seconds.</summary>
        public string Show(bool whiteSide)
        {
            if (Unlimited) return "";
            double left = Left(whiteSide);
            if (left < 10) return (Math.Floor(left * 10) / 10).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            int seconds = (int)Math.Ceiling(left);
            return $"{seconds / 60}:{seconds % 60:00}";
        }
    }
}
