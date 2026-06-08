using System;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using E_Library_Card.Services;

namespace E_Library_Card.Benchmarks
{
    [MemoryDiagnoser]
    [RankColumn]
    [Orderer(SummaryOrderPolicy.FastestToSlowest)]
    public class TotpPerformanceTest
    {
        private byte[] _secretKeyBytes;
        private long _currentTimeStep;

        private TotpSha1Service _sha1Service;
        private TotpSha256Service _sha256Service;
        private TotpSha512Service _sha512Service;

        [GlobalSetup]
        public void Setup()
        {
            _secretKeyBytes = new byte[20];
            new Random(42).NextBytes(_secretKeyBytes);
            _currentTimeStep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;

            _sha1Service = new TotpSha1Service();
            _sha256Service = new TotpSha256Service();
            _sha512Service = new TotpSha512Service();
        }

        [Benchmark(Baseline = true)]
        public string Benchmark_HMAC_SHA1()
        {
            return _sha1Service.GenerateTotp(_secretKeyBytes, _currentTimeStep);
        }

        [Benchmark]
        public string Benchmark_HMAC_SHA256()
        {
            return _sha256Service.GenerateTotp(_secretKeyBytes, _currentTimeStep);
        }

        [Benchmark]
        public string Benchmark_HMAC_SHA512()
        {
            return _sha512Service.GenerateTotp(_secretKeyBytes, _currentTimeStep);
        }
    }
}