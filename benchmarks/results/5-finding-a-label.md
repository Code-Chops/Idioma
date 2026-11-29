```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9911)
AMD Ryzen AI 9 HX PRO 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 55.65 GB Total, 39.41 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-ROROYX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  IterationTime=100ms  LaunchCount=3  
WarmupCount=5  Alloc Ratio=NA  

```
| Method                           | Mean       | Error     | StdDev     | Ratio | Gen0   | Allocated | 
|--------------------------------- |-----------:|----------:|-----------:|------:|-------:|----------:|
| Display_AttributeKept            |  35.143 ns | 0.2282 ns |  0.4057 ns |  1.00 |      - |         - | 
| Display_ReadFromProperty         | 793.498 ns | 6.4399 ns | 11.6125 ns | 22.58 | 0.0873 |     760 B | 
| Localized_PropertyByTypeAndName  |   6.539 ns | 0.1137 ns |  0.2051 ns |  0.19 |      - |         - | 
| Localized_PropertyByPropertyInfo |   9.793 ns | 0.0625 ns |  0.1094 ns |  0.28 |      - |         - | 
| Localized_Type                   |   5.223 ns | 0.0197 ns |  0.0345 ns |  0.15 |      - |         - | 
| Localized_EnumValue              |   4.863 ns | 0.0204 ns |  0.0373 ns |  0.14 |      - |         - | 
| SetOfEnum_EnumValue              |   3.113 ns | 0.0168 ns |  0.0306 ns |  0.09 |      - |         - | 
