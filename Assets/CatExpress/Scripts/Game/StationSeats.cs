using UnityEngine;

namespace CatExpress.Game
{
    /// <summary>Seat positions of the cats on a platform: a triangle for three, rows of growing width otherwise.</summary>
    public static class StationSeats
    {
        private static readonly int[][] Rows =
        {
            new[] { 1 },
            new[] { 2 },
            new[] { 1, 2 },
            new[] { 2, 2 },
            new[] { 2, 3 },
            new[] { 1, 2, 3 },
            new[] { 3, 4 },
        };

        private const int MaxRowWidth = 4;

        /// <summary>The cats in each row, from the far apex row to the near row.</summary>
        public static int[] RowSizes(int count)
        {
            if (count <= 0)
                return new int[0];

            if (count <= Rows.Length)
                return Rows[count - 1];

            var rows = (count + MaxRowWidth - 1) / MaxRowWidth;
            var sizes = new int[rows];
            for (var i = 0; i < rows; i++)
                sizes[i] = count / rows + (i < count % rows ? 1 : 0);

            return sizes;
        }

        /// <summary>Seat centres in units of one cat: x across, y along the platform (positive is the far side), centred on zero.</summary>
        public static Vector2[] Offsets(int count, float columnPitch, float rowPitch)
        {
            var sizes = RowSizes(count);
            var seats = new Vector2[count];
            var index = 0;
            for (var row = 0; row < sizes.Length; row++)
            {
                var z = ((sizes.Length - 1) * 0.5f - row) * rowPitch;
                for (var column = 0; column < sizes[row]; column++)
                    seats[index++] = new Vector2((column - (sizes[row] - 1) * 0.5f) * columnPitch, z);
            }

            return seats;
        }
    }
}
