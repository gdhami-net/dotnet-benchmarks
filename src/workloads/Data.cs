namespace DotnetBenchmarks;

public record Order(int Id, string Customer, decimal Total, DateTime Placed, List<string> Tags);

public static class Data
{
    public static List<Order> Orders(int n)
    {
        var rnd = new Random(42);   // fixed seed — same data every run, every release
        var tags = new[] { "priority", "gift", "export", "fragile", "bulk" };
        return Enumerable.Range(1, n).Select(i => new Order(
            i,
            $"customer-{rnd.Next(1, 500):D4}",
            Math.Round((decimal)(rnd.NextDouble() * 900 + 100), 2),
            new DateTime(2026, 1, 1).AddMinutes(rnd.Next(0, 300_000)),
            [tags[rnd.Next(tags.Length)], tags[rnd.Next(tags.Length)]]
        )).ToList();
    }
}
