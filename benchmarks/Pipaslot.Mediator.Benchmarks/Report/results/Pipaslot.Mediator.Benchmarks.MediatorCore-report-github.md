```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method                     | Mean       | Error    | StdDev   | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |-----------:|---------:|---------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Message                    |   114.1 ns |  1.40 ns |  1.17 ns |   114.1 ns |  1.00 |    0.01 | 0.0484 |     608 B |        1.00 |
| Request                    |   155.8 ns |  3.12 ns |  5.05 ns |   155.2 ns |  1.37 |    0.05 | 0.0644 |     808 B |        1.33 |
| MessageWithContextAccessor |   188.3 ns |  3.33 ns |  2.95 ns |   188.2 ns |  1.65 |    0.03 | 0.0789 |     992 B |        1.63 |
| RequestWithContextAccessor |   237.8 ns |  4.76 ns | 10.35 ns |   233.9 ns |  2.08 |    0.09 | 0.0949 |    1192 B |        1.96 |
| RequestWithAuthentication  | 3,421.3 ns | 67.22 ns | 98.53 ns | 3,389.5 ns | 30.00 |    0.90 | 0.4272 |    5481 B |        9.01 |
