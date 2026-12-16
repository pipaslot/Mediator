```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method                     | Mean       | Error    | StdDev   | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |-----------:|---------:|---------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Message                    |   116.9 ns |  2.08 ns |  1.74 ns |   116.7 ns |  1.00 |    0.02 | 0.0484 |     608 B |        1.00 |
| Request                    |   158.2 ns |  3.04 ns |  3.12 ns |   157.6 ns |  1.35 |    0.03 | 0.0644 |     808 B |        1.33 |
| MessageWithContextAccessor |   195.6 ns |  3.91 ns |  8.81 ns |   191.3 ns |  1.67 |    0.08 | 0.0789 |     992 B |        1.63 |
| RequestWithContextAccessor |   240.7 ns |  4.62 ns |  4.10 ns |   239.3 ns |  2.06 |    0.05 | 0.0949 |    1192 B |        1.96 |
| RequestWithAuthentication  | 3,303.8 ns | 44.54 ns | 37.19 ns | 3,308.6 ns | 28.27 |    0.51 | 0.4272 |    5481 B |        9.01 |
| MessageHandled             |   130.5 ns |  1.93 ns |  1.71 ns |   129.8 ns |  1.12 |    0.02 | 0.0567 |     712 B |        1.17 |
| RequestHandled             |   155.4 ns |  1.75 ns |  1.55 ns |   155.1 ns |  1.33 |    0.02 | 0.0644 |     808 B |        1.33 |
| RequestHandledThrowing     | 4,644.9 ns | 20.80 ns | 17.37 ns | 4,643.6 ns | 39.75 |    0.59 | 0.1602 |    2048 B |        3.37 |
