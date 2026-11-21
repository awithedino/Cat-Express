using System;

namespace CatExpress.Game
{
    /// <summary>Picks the emblem material for a coat: the coat index is the position in the emblem list.</summary>
    public static class EmblemIndex
    {
        public static int For(int coat, int emblemCount)
        {
            if (coat < 0 || coat >= emblemCount)
                throw new ArgumentOutOfRangeException(nameof(coat), coat, $"Coat must be 0 to {emblemCount - 1}, one emblem per coat.");

            return coat;
        }
    }
}
