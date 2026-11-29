```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M2 Max, 1 CPU, 12 logical and 12 physical cores
Memory: 64 GB Total, 0.64 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-ROROYX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationCount=15  IterationTime=100ms  LaunchCount=3  
WarmupCount=5  Alloc Ratio=NA  

```
| Method                           | Mean       | Error     | StdDev     | Ratio | Gen0   | Allocated | 
|--------------------------------- |-----------:|----------:|-----------:|------:|-------:|----------:|
| Display_AttributeKept            |  28.309 ns | 0.0889 ns |  0.1626 ns |  1.00 |      - |         - | 
| Display_ReadFromProperty         | 797.182 ns | 7.7222 ns | 14.3136 ns | 28.16 | 0.0859 |     760 B | 
| Localized_PropertyByTypeAndName  |   8.657 ns | 0.0329 ns |  0.0619 ns |  0.31 |      - |         - | 
| Localized_PropertyByPropertyInfo |  11.970 ns | 0.0283 ns |  0.0531 ns |  0.42 |      - |         - | 
| Localized_Type                   |   7.574 ns | 0.0221 ns |  0.0410 ns |  0.27 |      - |         - | 
| Localized_EnumValue              |   7.449 ns | 0.0179 ns |  0.0336 ns |  0.26 |      - |         - | 
| SetOfEnum_EnumValue              |   4.261 ns | 0.0103 ns |  0.0195 ns |  0.15 |      - |         - | 
