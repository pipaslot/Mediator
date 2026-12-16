```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26300.10251)
13th Gen Intel Core i7-13700H 2.40GHz, 1 CPU, 20 logical and 14 physical cores
.NET SDK 11.0.101
  [Host]     : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3
  DefaultJob : .NET 10.0.16 (10.0.16, 10.0.1626.57010), X64 RyuJIT x86-64-v3


```
| Method          | Mean      | Error     | StdDev    | Gen0    | Gen1   | Allocated |
|---------------- |----------:|----------:|----------:|--------:|-------:|----------:|
| Reduce          |  2.871 μs | 0.0564 μs | 0.1153 μs |  0.8469 | 0.0076 |  10.39 KB |
| ReduceAndFormat | 54.831 μs | 1.0855 μs | 2.4501 μs | 19.5313 | 0.3052 |    240 KB |
