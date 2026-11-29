```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9911)
AMD Ryzen AI 9 HX PRO 370 w/ Radeon 890M 2.00GHz, 1 CPU, 24 logical and 12 physical cores
Memory: 55.65 GB Total, 39.41 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-ROROYX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

IterationCount=15  IterationTime=100ms  LaunchCount=3  
WarmupCount=5  

```
| Method                   | Categories              | Culture | Mean       | Error     | StdDev    | Ratio | Gen0   | Allocated | 
|------------------------- |------------------------ |-------- |-----------:|----------:|----------:|------:|-------:|----------:|
| **Localizer_Cart**           | **Cart (en-GB rewords it)** | **de**      |  **44.494 ns** | **0.2969 ns** | **0.5277 ns** |  **1.00** | **0.0072** |      **64 B** | 
| IdiomaSet_Cart           | Cart (en-GB rewords it) | de      |   3.008 ns | 0.0187 ns | 0.0327 ns |  0.07 |      - |         - | 
| IdiomaInline_Cart        | Cart (en-GB rewords it) | de      |   4.664 ns | 0.0183 ns | 0.0344 ns |  0.10 |      - |         - | 
| IdiomaAttribute_Cart     | Cart (en-GB rewords it) | de      |   6.688 ns | 0.1043 ns | 0.1907 ns |  0.15 |      - |         - | 
|                          |                         |         |            |           |           |       |        |           | 
| **Localizer_Cart**           | **Cart (en-GB rewords it)** | **en**      |  **46.959 ns** | **3.5925 ns** | **6.5691 ns** |  **1.00** | **0.0075** |      **64 B** | 
| IdiomaSet_Cart           | Cart (en-GB rewords it) | en      |   3.014 ns | 0.0101 ns | 0.0180 ns |  0.07 |      - |         - | 
| IdiomaInline_Cart        | Cart (en-GB rewords it) | en      |   4.642 ns | 0.0348 ns | 0.0610 ns |  0.10 |      - |         - | 
| IdiomaAttribute_Cart     | Cart (en-GB rewords it) | en      |   6.710 ns | 0.1188 ns | 0.2231 ns |  0.14 |      - |         - | 
|                          |                         |         |            |           |           |       |        |           | 
| **Localizer_Cart**           | **Cart (en-GB rewords it)** | **en-GB**   |  **44.417 ns** | **0.2313 ns** | **0.4111 ns** |  **1.00** | **0.0086** |      **72 B** | 
| IdiomaSet_Cart           | Cart (en-GB rewords it) | en-GB   |   3.010 ns | 0.0262 ns | 0.0485 ns |  0.07 |      - |         - | 
| IdiomaInline_Cart        | Cart (en-GB rewords it) | en-GB   |   4.611 ns | 0.0258 ns | 0.0472 ns |  0.10 |      - |         - | 
| IdiomaAttribute_Cart     | Cart (en-GB rewords it) | en-GB   |   6.477 ns | 0.0200 ns | 0.0351 ns |  0.15 |      - |         - | 
|                          |                         |         |            |           |           |       |        |           | 
| **Localizer_Cart**           | **Cart (en-GB rewords it)** | **nl**      |  **44.867 ns** | **0.2384 ns** | **0.4238 ns** |  **1.00** | **0.0076** |      **64 B** | 
| IdiomaSet_Cart           | Cart (en-GB rewords it) | nl      |   2.999 ns | 0.0132 ns | 0.0238 ns |  0.07 |      - |         - | 
| IdiomaInline_Cart        | Cart (en-GB rewords it) | nl      |   4.643 ns | 0.0222 ns | 0.0405 ns |  0.10 |      - |         - | 
| IdiomaAttribute_Cart     | Cart (en-GB rewords it) | nl      |   6.549 ns | 0.0271 ns | 0.0490 ns |  0.15 |      - |         - | 
|                          |                         |         |            |           |           |       |        |           | 
| **Localizer_Checkout**       | **Checkout**                | **de**      |  **46.119 ns** | **0.2799 ns** | **0.5048 ns** |  **1.00** | **0.0083** |      **72 B** | 
| IdiomaSet_Checkout       | Checkout                | de      |   2.958 ns | 0.0160 ns | 0.0292 ns |  0.06 |      - |         - | 
| IdiomaInline_Checkout    | Checkout                | de      |   4.652 ns | 0.0378 ns | 0.0673 ns |  0.10 |      - |         - | 
| IdiomaAttribute_Checkout | Checkout                | de      |   6.519 ns | 0.0263 ns | 0.0468 ns |  0.14 |      - |         - | 
|                          |                         |         |            |           |           |       |        |           | 
| **Localizer_Checkout**       | **Checkout**                | **en**      |  **45.475 ns** | **0.3065 ns** | **0.5681 ns** |  **1.00** | **0.0085** |      **72 B** | 
| IdiomaSet_Checkout       | Checkout                | en      |   2.989 ns | 0.0219 ns | 0.0394 ns |  0.07 |      - |         - | 
| IdiomaInline_Checkout    | Checkout                | en      |   4.725 ns | 0.0845 ns | 0.1545 ns |  0.10 |      - |         - | 
| IdiomaAttribute_Checkout | Checkout                | en      |   6.612 ns | 0.0378 ns | 0.0671 ns |  0.15 |      - |         - | 
|                          |                         |         |            |           |           |       |        |           | 
| **Localizer_Checkout**       | **Checkout**                | **en-GB**   | **142.671 ns** | **0.8492 ns** | **1.5528 ns** |  **1.00** | **0.0199** |     **168 B** | 
| IdiomaSet_Checkout       | Checkout                | en-GB   |   2.993 ns | 0.0116 ns | 0.0206 ns |  0.02 |      - |         - | 
| IdiomaInline_Checkout    | Checkout                | en-GB   |   4.661 ns | 0.0183 ns | 0.0330 ns |  0.03 |      - |         - | 
| IdiomaAttribute_Checkout | Checkout                | en-GB   |   6.551 ns | 0.0242 ns | 0.0443 ns |  0.05 |      - |         - | 
|                          |                         |         |            |           |           |       |        |           | 
| **Localizer_Checkout**       | **Checkout**                | **nl**      |  **46.091 ns** | **0.2532 ns** | **0.4630 ns** |  **1.00** | **0.0083** |      **72 B** | 
| IdiomaSet_Checkout       | Checkout                | nl      |   2.969 ns | 0.0142 ns | 0.0263 ns |  0.06 |      - |         - | 
| IdiomaInline_Checkout    | Checkout                | nl      |   4.601 ns | 0.0262 ns | 0.0452 ns |  0.10 |      - |         - | 
| IdiomaAttribute_Checkout | Checkout                | nl      |   6.470 ns | 0.0252 ns | 0.0455 ns |  0.14 |      - |         - | 
|                          |                         |         |            |           |           |       |        |           | 
| **Localizer_Greeting**       | **Greeting(name)**          | **de**      |  **66.548 ns** | **0.2813 ns** | **0.5000 ns** |  **1.00** | **0.0181** |     **152 B** | 
| IdiomaSet_Greeting       | Greeting(name)          | de      |   5.955 ns | 0.0332 ns | 0.0624 ns |  0.09 | 0.0057 |      48 B | 
| IdiomaInline_Greeting    | Greeting(name)          | de      |  16.286 ns | 0.1162 ns | 0.2095 ns |  0.24 | 0.0171 |     144 B | 
|                          |                         |         |            |           |           |       |        |           | 
| **Localizer_Greeting**       | **Greeting(name)**          | **en**      |  **69.896 ns** | **2.2162 ns** | **4.1080 ns** |  **1.00** | **0.0174** |     **152 B** | 
| IdiomaSet_Greeting       | Greeting(name)          | en      |   6.615 ns | 0.4723 ns | 0.8517 ns |  0.09 | 0.0057 |      48 B | 
| IdiomaInline_Greeting    | Greeting(name)          | en      |  16.424 ns | 0.0671 ns | 0.1193 ns |  0.24 | 0.0171 |     144 B | 
|                          |                         |         |            |           |           |       |        |           | 
| **Localizer_Greeting**       | **Greeting(name)**          | **en-GB**   | **163.279 ns** | **0.8194 ns** | **1.4134 ns** |  **1.00** | **0.0293** |     **248 B** | 
| IdiomaSet_Greeting       | Greeting(name)          | en-GB   |   6.030 ns | 0.0389 ns | 0.0722 ns |  0.04 | 0.0057 |      48 B | 
| IdiomaInline_Greeting    | Greeting(name)          | en-GB   |  18.915 ns | 2.0304 ns | 3.8135 ns |  0.12 | 0.0171 |     144 B | 
|                          |                         |         |            |           |           |       |        |           | 
| **Localizer_Greeting**       | **Greeting(name)**          | **nl**      |  **67.517 ns** | **0.5249 ns** | **0.9466 ns** |  **1.00** | **0.0180** |     **152 B** | 
| IdiomaSet_Greeting       | Greeting(name)          | nl      |   5.998 ns | 0.0436 ns | 0.0798 ns |  0.09 | 0.0057 |      48 B | 
| IdiomaInline_Greeting    | Greeting(name)          | nl      |  16.369 ns | 0.1479 ns | 0.2705 ns |  0.24 | 0.0171 |     144 B | 
