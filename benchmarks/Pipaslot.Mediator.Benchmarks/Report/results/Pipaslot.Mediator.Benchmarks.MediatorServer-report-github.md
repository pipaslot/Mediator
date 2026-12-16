```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method      | Mean     | Error     | StdDev    | Median   | Gen0   | Allocated |
|------------ |---------:|----------:|----------:|---------:|-------:|----------:|
| PostMessage | 2.862 μs | 0.0547 μs | 0.0608 μs | 2.832 μs | 0.3815 |    4.8 KB |
| PostRequest | 3.772 μs | 0.0754 μs | 0.1453 μs | 3.714 μs | 0.4578 |   5.89 KB |
| GetMessage  | 2.964 μs | 0.0457 μs | 0.0382 μs | 2.962 μs | 0.4272 |    5.3 KB |
| GetRequest  | 4.002 μs | 0.0751 μs | 0.0702 μs | 3.971 μs | 0.5188 |   6.51 KB |
