using BenchmarkDotNet.Running;

namespace E_Library_Card.Benchmarks
{
    public class Program
    {
        public static void Main(string[] args)
        {
            // Lệnh này đóng vai trò như chiếc chìa khóa khởi động động cơ Benchmark
            var summary = BenchmarkRunner.Run<TotpPerformanceTest>();
        }
    }
}