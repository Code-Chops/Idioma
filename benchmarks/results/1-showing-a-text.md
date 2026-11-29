```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M2 Max, 1 CPU, 12 logical and 12 physical cores
Memory: 64 GB Total, 0.64 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-ROROYX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationCount=15  IterationTime=100ms  LaunchCount=3  
WarmupCount=5  

```
| Method                   | Categories              | Culture | Mean       | Error     | StdDev     | Ratio | Gen0   | Allocated | 
|------------------------- |------------------------ |-------- |-----------:|----------:|-----------:|------:|-------:|----------:|
| **Localizer_Cart**           | **Cart (en-GB rewords it)** | **de**      |  **40.769 ns** | **0.1787 ns** |  **0.3313 ns** |  **1.00** | **0.0073** |      **64 B** | 
| IdiomaSet_Cart           | Cart (en-GB rewords it) | de      |   4.103 ns | 0.0124 ns |  0.0234 ns |  0.10 |      - |         - | 
| IdiomaInline_Cart        | Cart (en-GB rewords it) | de      |   7.068 ns | 0.0141 ns |  0.0258 ns |  0.17 |      - |         - | 
| IdiomaAttribute_Cart     | Cart (en-GB rewords it) | de      |   8.772 ns | 0.0640 ns |  0.1218 ns |  0.22 |      - |         - | 
|                          |                         |         |            |           |            |       |        |           | 
| **Localizer_Cart**           | **Cart (en-GB rewords it)** | **en**      |  **39.475 ns** | **0.0862 ns** |  **0.1618 ns** |  **1.00** | **0.0075** |      **64 B** | 
| IdiomaSet_Cart           | Cart (en-GB rewords it) | en      |   4.069 ns | 0.0109 ns |  0.0202 ns |  0.10 |      - |         - | 
| IdiomaInline_Cart        | Cart (en-GB rewords it) | en      |   7.399 ns | 0.2129 ns |  0.3894 ns |  0.19 |      - |         - | 
| IdiomaAttribute_Cart     | Cart (en-GB rewords it) | en      |   8.667 ns | 0.0193 ns |  0.0357 ns |  0.22 |      - |         - | 
|                          |                         |         |            |           |            |       |        |           | 
| **Localizer_Cart**           | **Cart (en-GB rewords it)** | **en-GB**   |  **40.362 ns** | **0.2231 ns** |  **0.4136 ns** |  **1.00** | **0.0084** |      **72 B** | 
| IdiomaSet_Cart           | Cart (en-GB rewords it) | en-GB   |   4.112 ns | 0.0121 ns |  0.0218 ns |  0.10 |      - |         - | 
| IdiomaInline_Cart        | Cart (en-GB rewords it) | en-GB   |   7.087 ns | 0.0230 ns |  0.0409 ns |  0.18 |      - |         - | 
| IdiomaAttribute_Cart     | Cart (en-GB rewords it) | en-GB   |   8.716 ns | 0.0345 ns |  0.0622 ns |  0.22 |      - |         - | 
|                          |                         |         |            |           |            |       |        |           | 
| **Localizer_Cart**           | **Cart (en-GB rewords it)** | **nl**      |  **40.987 ns** | **0.1685 ns** |  **0.3124 ns** |  **1.00** | **0.0073** |      **64 B** | 
| IdiomaSet_Cart           | Cart (en-GB rewords it) | nl      |   4.107 ns | 0.0090 ns |  0.0167 ns |  0.10 |      - |         - | 
| IdiomaInline_Cart        | Cart (en-GB rewords it) | nl      |   6.894 ns | 0.0187 ns |  0.0342 ns |  0.17 |      - |         - | 
| IdiomaAttribute_Cart     | Cart (en-GB rewords it) | nl      |   8.689 ns | 0.0304 ns |  0.0572 ns |  0.21 |      - |         - | 
|                          |                         |         |            |           |            |       |        |           | 
| **Localizer_Checkout**       | **Checkout**                | **de**      |  **44.428 ns** | **0.3592 ns** |  **0.6657 ns** |  **1.00** | **0.0084** |      **72 B** | 
| IdiomaSet_Checkout       | Checkout                | de      |   4.075 ns | 0.0148 ns |  0.0278 ns |  0.09 |      - |         - | 
| IdiomaInline_Checkout    | Checkout                | de      |   6.872 ns | 0.0212 ns |  0.0393 ns |  0.15 |      - |         - | 
| IdiomaAttribute_Checkout | Checkout                | de      |   8.683 ns | 0.0347 ns |  0.0634 ns |  0.20 |      - |         - | 
|                          |                         |         |            |           |            |       |        |           | 
| **Localizer_Checkout**       | **Checkout**                | **en**      |  **46.799 ns** | **7.0881 ns** | **13.1382 ns** |  **1.00** | **0.0084** |      **72 B** | 
| IdiomaSet_Checkout       | Checkout                | en      |   4.081 ns | 0.0127 ns |  0.0228 ns |  0.09 |      - |         - | 
| IdiomaInline_Checkout    | Checkout                | en      |   6.881 ns | 0.0169 ns |  0.0314 ns |  0.15 |      - |         - | 
| IdiomaAttribute_Checkout | Checkout                | en      |   8.670 ns | 0.0199 ns |  0.0364 ns |  0.19 |      - |         - | 
|                          |                         |         |            |           |            |       |        |           | 
| **Localizer_Checkout**       | **Checkout**                | **en-GB**   | **141.282 ns** | **0.5983 ns** |  **1.1384 ns** |  **1.00** | **0.0199** |     **168 B** | 
| IdiomaSet_Checkout       | Checkout                | en-GB   |   4.124 ns | 0.0133 ns |  0.0244 ns |  0.03 |      - |         - | 
| IdiomaInline_Checkout    | Checkout                | en-GB   |   6.890 ns | 0.0228 ns |  0.0418 ns |  0.05 |      - |         - | 
| IdiomaAttribute_Checkout | Checkout                | en-GB   |   8.667 ns | 0.0218 ns |  0.0394 ns |  0.06 |      - |         - | 
|                          |                         |         |            |           |            |       |        |           | 
| **Localizer_Checkout**       | **Checkout**                | **nl**      |  **44.444 ns** | **0.3673 ns** |  **0.6716 ns** |  **1.00** | **0.0083** |      **72 B** | 
| IdiomaSet_Checkout       | Checkout                | nl      |   4.083 ns | 0.0097 ns |  0.0180 ns |  0.09 |      - |         - | 
| IdiomaInline_Checkout    | Checkout                | nl      |   6.885 ns | 0.0166 ns |  0.0312 ns |  0.15 |      - |         - | 
| IdiomaAttribute_Checkout | Checkout                | nl      |   8.654 ns | 0.0238 ns |  0.0441 ns |  0.19 |      - |         - | 
|                          |                         |         |            |           |            |       |        |           | 
| **Localizer_Greeting**       | **Greeting(name)**          | **de**      |  **80.614 ns** | **0.2995 ns** |  **0.5400 ns** |  **1.00** | **0.0179** |     **152 B** | 
| IdiomaSet_Greeting       | Greeting(name)          | de      |   9.490 ns | 0.0315 ns |  0.0593 ns |  0.12 | 0.0057 |      48 B | 
| IdiomaInline_Greeting    | Greeting(name)          | de      |  26.366 ns | 0.1429 ns |  0.2613 ns |  0.33 | 0.0170 |     144 B | 
|                          |                         |         |            |           |            |       |        |           | 
| **Localizer_Greeting**       | **Greeting(name)**          | **en**      |  **80.019 ns** | **0.7815 ns** |  **1.4870 ns** |  **1.00** | **0.0180** |     **152 B** | 
| IdiomaSet_Greeting       | Greeting(name)          | en      |   9.460 ns | 0.0237 ns |  0.0446 ns |  0.12 | 0.0056 |      48 B | 
| IdiomaInline_Greeting    | Greeting(name)          | en      |  26.149 ns | 0.0753 ns |  0.1395 ns |  0.33 | 0.0171 |     144 B | 
|                          |                         |         |            |           |            |       |        |           | 
| **Localizer_Greeting**       | **Greeting(name)**          | **en-GB**   | **182.493 ns** | **0.6421 ns** |  **1.2060 ns** |  **1.00** | **0.0291** |     **248 B** | 
| IdiomaSet_Greeting       | Greeting(name)          | en-GB   |   9.456 ns | 0.0364 ns |  0.0692 ns |  0.05 | 0.0057 |      48 B | 
| IdiomaInline_Greeting    | Greeting(name)          | en-GB   |  26.123 ns | 0.1180 ns |  0.2127 ns |  0.14 | 0.0172 |     144 B | 
|                          |                         |         |            |           |            |       |        |           | 
| **Localizer_Greeting**       | **Greeting(name)**          | **nl**      |  **80.767 ns** | **0.4005 ns** |  **0.7522 ns** |  **1.00** | **0.0175** |     **152 B** | 
| IdiomaSet_Greeting       | Greeting(name)          | nl      |   9.510 ns | 0.0439 ns |  0.0814 ns |  0.12 | 0.0057 |      48 B | 
| IdiomaInline_Greeting    | Greeting(name)          | nl      |  26.033 ns | 0.1468 ns |  0.2720 ns |  0.32 | 0.0171 |     144 B | 
