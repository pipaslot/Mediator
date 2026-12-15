```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method                     | Mean       | Error    | StdDev   | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |-----------:|---------:|---------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Message                    |   148.2 ns | 15.90 ns | 46.89 ns |   116.1 ns |  1.09 |    0.45 | 0.0484 |     608 B |        1.00 |
| Request                    |   160.8 ns |  2.38 ns |  1.99 ns |   160.9 ns |  1.18 |    0.31 | 0.0644 |     808 B |        1.33 |
| MessageWithContextAccessor |   187.7 ns |  1.89 ns |  1.68 ns |   188.0 ns |  1.38 |    0.36 | 0.0789 |     992 B |        1.63 |
| RequestWithContextAccessor |   238.2 ns |  2.83 ns |  2.51 ns |   238.0 ns |  1.75 |    0.46 | 0.0949 |    1192 B |        1.96 |
| RequestWithAuthentication  | 3,394.3 ns | 63.10 ns | 61.98 ns | 3,388.1 ns | 24.94 |    6.53 | 0.4272 |    5481 B |        9.01 |
| MessageHandled             |   132.5 ns |  2.20 ns |  1.95 ns |   132.1 ns |  0.97 |    0.25 | 0.0567 |     712 B |        1.17 |
| RequestHandled             |   153.6 ns |  2.29 ns |  1.79 ns |   152.9 ns |  1.13 |    0.29 | 0.0644 |     808 B |        1.33 |
| RequestHandledThrowing     | 4,751.3 ns | 54.98 ns | 45.91 ns | 4,745.2 ns | 34.91 |    9.12 | 0.1602 |    2048 B |        3.37 |
