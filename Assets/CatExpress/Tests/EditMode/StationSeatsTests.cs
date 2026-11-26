using System.Linq;
using CatExpress.Game;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class StationSeatsTests
    {
        [Test]
        public void ThreeCatsSitInATriangleWithTheApexOnTheFarSide()
        {
            Assert.That(StationSeats.RowSizes(3), Is.EqualTo(new[] { 1, 2 }));
            var seats = StationSeats.Offsets(3, 1.1f, 1f);
            Assert.That(seats[0].x, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(seats[0].y, Is.GreaterThan(seats[1].y));
            Assert.That(seats[1].y, Is.EqualTo(seats[2].y).Within(0.0001f));
            Assert.That(seats[1].x, Is.EqualTo(-seats[2].x).Within(0.0001f));
        }

        [Test]
        public void EveryCountHasThatManySeatsCentredOnTheMiddle()
        {
            for (var count = 1; count <= 12; count++)
            {
                var rows = StationSeats.RowSizes(count);
                Assert.That(rows.Sum(), Is.EqualTo(count), $"count {count}");
                var seats = StationSeats.Offsets(count, 1.1f, 1f);
                Assert.That(seats.Length, Is.EqualTo(count));
                Assert.That(seats.Average(seat => seat.x), Is.EqualTo(0f).Within(0.0001f), $"count {count}");
                Assert.That(seats.Select(seat => (seat.x, seat.y)).Distinct().Count(), Is.EqualTo(count), $"count {count}");
            }
        }

        [Test]
        public void NoCountsGiveNoSeats()
        {
            Assert.That(StationSeats.RowSizes(0), Is.Empty);
            Assert.That(StationSeats.Offsets(0, 1.1f, 1f), Is.Empty);
        }
    }
}
