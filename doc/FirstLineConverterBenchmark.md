# Benchmark : Première ligne d'une string (ReplaceLineEndings vs SearchValues)

## 🎯 Objectif

Comparer deux implémentations d'un `IValueConverter` qui renvoie uniquement la première ligne d'une string :
- `ReplaceLineEndings` + `IndexOf('\n')` : normalise toutes les fins de ligne en `\n`, copie donc toute la chaîne, puis cherche le premier `\n`.
- `SearchValues<char>` + `AsSpan().IndexOfAny(...)` : cherche directement le premier caractère de fin de ligne (`\r`, `\n`, `\u0085`, ` `, ` `), sans copie intermédiaire.

Le benchmark mesure le temps et la mémoire allouée pour trois longueurs de texte avant la première fin de ligne.

## 🧱 Code testé

```csharp
[MemoryDiagnoser]
public class FirstLineConverterBenchmark
{
    private static readonly SearchValues<char> LineEndings = SearchValues.Create(['\r', '\n', '\u0085', (char)0x2028, (char)0x2029]);

    [Params(16, 1_000, 100_000)]
    public int PrefixLength;

    private string _text = string.Empty;
    private object? _result;

    [GlobalSetup]
    public void Setup()
    {
        var prefix = new string('a', PrefixLength);
        var tail = string.Concat(Enumerable.Repeat("ligne\r\n", 100));
        _text = prefix + "\r\n" + tail;
    }

    [Benchmark(Baseline = true)]
    public void ReplaceLineEndingsThenIndexOf()
    {
        _result = ConvertOriginal(_text, typeof(string), null, CultureInfo.InvariantCulture);
    }

    [Benchmark]
    public void SearchValuesIndexOfAny()
    {
        _result = ConvertOptimized(_text, typeof(string), null, CultureInfo.InvariantCulture);
    }

    public static object? ConvertOriginal(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string text)
        {
            return value;
        }

        var normalizedText = text.ReplaceLineEndings("\n");
        var firstNewLineIndex = normalizedText.IndexOf('\n');

        return firstNewLineIndex >= 0
            ? normalizedText[..firstNewLineIndex]
            : normalizedText;
    }

    public static object? ConvertOptimized(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string text)
        {
            return value;
        }

        var firstNewLineIndex = text.AsSpan().IndexOfAny(LineEndings);

        return firstNewLineIndex >= 0
            ? text[..firstNewLineIndex]
            : text;
    }
}
```

## 📊 Résultats observés

Machine : Intel Core i7-9700K 3.60 GHz, Windows 11, .NET 10.0.15 (X64 RyuJIT), BenchmarkDotNet v0.15.8.

| Method                        | PrefixLength | Mean         | Error      | StdDev     | Ratio | Allocated | Alloc Ratio |
|------------------------------ |------------- |-------------:|-----------:|-----------:|------:|----------:|------------:|
| ReplaceLineEndingsThenIndexOf | 16           |  1,006.50 ns |  19.450 ns |  18.193 ns |  1.00 |    1312 B |        1.00 |
| SearchValuesIndexOfAny        | 16           |     15.56 ns |   0.336 ns |   0.969 ns |  0.02 |      56 B |        0.04 |
| ReplaceLineEndingsThenIndexOf | 1000         |  1,304.66 ns |  25.267 ns |  27.036 ns |  1.00 |    5248 B |        1.00 |
| SearchValuesIndexOfAny        | 1000         |    204.48 ns |   9.376 ns |  26.750 ns |  0.16 |    2024 B |        0.39 |
| ReplaceLineEndingsThenIndexOf | 100000       | 48,607.35 ns | 485.633 ns | 379.150 ns |  1.00 |  401484 B |        1.00 |
| SearchValuesIndexOfAny        | 100000       | 27,697.76 ns | 546.451 ns | 999.217 ns |  0.57 |  200045 B |        0.50 |

## 🔍 Conclusion

- La version `SearchValues` est plus rapide à toutes les tailles : 0.02× à 16 caractères, 0.16× à 1 000, 0.57× à 100 000.
- Elle alloue moins de mémoire. L'ancienne version copie toute la chaîne normalisée avant de la couper : pour 100 000 caractères, elle alloue deux copies (~400 Ko) contre une seule (~200 Ko) pour la nouvelle.
- Le résultat renvoyé est identique dans les deux cas : le préfixe avant la première fin de ligne. La normalisation ne modifie pas les caractères situés avant le premier séparateur.
- À 16 caractères, le surcoût de `ReplaceLineEndings` domine (~1 µs contre ~16 ns).

### Recommandation :

- Préfère `SearchValues<char>` (créé une seule fois, en `static readonly`) avec `IndexOfAny` pour chercher une fin de ligne.
- Ne normalise pas une chaîne entière juste pour lire sa première ligne.
