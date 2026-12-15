```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method      | Mean      | Error     | StdDev    | Gen0   | Gen1   | Allocated |
|------------ |----------:|----------:|----------:|-------:|-------:|----------:|
| PostMessage |  9.264 μs | 0.1760 μs | 0.1728 μs | 1.2207 | 0.0610 |  15.04 KB |
| PostRequest | 16.282 μs | 0.1599 μs | 0.1418 μs | 1.7090 | 0.1221 |  22.13 KB |
| GetMessage  |  9.400 μs | 0.1878 μs | 0.3836 μs | 0.9155 | 0.0610 |  11.73 KB |
| GetRequest  | 16.339 μs | 0.2204 μs | 0.2061 μs | 1.4648 |      - |  18.84 KB |
